using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace FTS_AWG
{
    [Display("AWG Function", Groups: new[] { "FTS_AWG", "Basic" },
        Description: "Configures the AWG waveform function, frequency, amplitude, and DC offset.")]
    public class AwgFunction : BaseAwgTestStep
    {
        #region AWG Property + Cache

        private GenericAwg _awg;

        private AwgDefinition GetDef() => AwgScpiRepository.GetDefinition(Awg?.Model);

        [Display("AWG", Group: "Hardware", Order: 1,
            Description: "Reference to the Basic AWG instrument to configure.")]
        public override GenericAwg Awg
        {
            get => _awg;
            set
            {
                _awg = value;
                OnPropertyChanged(nameof(IsMultiChannel));
                _cc = null; // Reset cache

                // Notifier l'UI de rafraîchir toutes les listes et visibilités
                OnPropertyChanged(nameof(AvailableWaveforms));
                OnPropertyChanged(nameof(IsCustomArb));
                OnPropertyChanged(nameof(IsFrequencySupported));
                OnPropertyChanged(nameof(IsAmplitudeSupported));
                OnPropertyChanged(nameof(IsOffsetSupported));
            }
        }

        private AwgCommonCommands _cc;
        private AwgCommonCommands CC
        {
            get
            {
                if (_cc != null) return _cc;
                if (_awg == null) return null;
                _cc = AwgScpiRepository.GetDefinition(_awg.Model)?.CommonCommands;
                return _cc;
            }
        }

        #endregion

        #region Visibility Helpers (Hidden)

        [Browsable(false)]
        public bool IsFrequencySupported => !string.IsNullOrEmpty(CC?.FrequencyCommand);

        [Browsable(false)]
        public bool IsAmplitudeSupported => !string.IsNullOrEmpty(CC?.AmplitudeCommand);

        [Browsable(false)]
        public bool IsOffsetSupported => !string.IsNullOrEmpty(CC?.OffsetCommand);

        [Browsable(false)]
        public IEnumerable<string> AvailableWaveforms =>
            AwgScpiRepository.GetWaveforms(Awg?.Model).Select(w => w.Name).Distinct();

        [Browsable(false)]
        public bool IsCustomArb
        {
            get
            {
                var wave = AwgScpiRepository.FindWaveform(GetDef(), WaveformAlias);
                // Custom ARB si IsArb est vrai ET que la valeur SCPI est vide/nulle
                return wave?.IsArb == true && string.IsNullOrWhiteSpace(wave.ScpiValue);
            }
        }

        #endregion

        #region Properties

        // Stored in the TapPlan: DMM/AWG-independent alias (hidden)
        private string _waveformAlias = "";
        [Browsable(false)]
        public string WaveformAlias
        {
            get => _waveformAlias;
            set
            {
                _waveformAlias = value;
                OnPropertyChanged(nameof(IsCustomArb));
            }
        }

        // Shown in the editor: the waveform name of the selected AWG (not saved in the TapPlan)
        [Display("Waveform", Group: "Setup", Order: 2)]
        [AvailableValues(nameof(AvailableWaveforms))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string Waveform
        {
            get => AwgScpiRepository.FindWaveform(GetDef(), WaveformAlias)?.Name ?? WaveformAlias;
            set => WaveformAlias = AwgScpiRepository.ToAlias(GetDef()?.Waveforms, w => w.Name, w => w.Alias, value);
        }

        [Display("ARB Waveform Name", Group: "Setup", Order: 2.1)]
        [EnabledIf(nameof(IsCustomArb), true, HideIfDisabled = true)]
        public string ArbWaveformName { get; set; } = "";

        // Frequency
        [Display("Set Frequency", Group: "Frequency", Order: 3)]
        [EnabledIf(nameof(IsFrequencySupported), true, HideIfDisabled = true)]
        public bool SetFrequency { get; set; } = true;

        [Display("Frequency (Hz)", Group: "Frequency", Order: 3.1)]
        [Unit("Hz")]
        [EnabledIf(nameof(SetFrequency), true, HideIfDisabled = false)]
        public double Frequency { get; set; } = 1000.0;

        // Amplitude
        [Display("Set Amplitude", Group: "Amplitude", Order: 4)]
        [EnabledIf(nameof(IsAmplitudeSupported), true, HideIfDisabled = true)]
        public bool SetAmplitude { get; set; } = true;

        [Display("Amplitude (Vpp)", Group: "Amplitude", Order: 4.1)]
        [Unit("V")]
        [EnabledIf(nameof(SetAmplitude), true, HideIfDisabled = false)]
        public double Amplitude { get; set; } = 1.0;

        // Offset
        [Display("Set Offset", Group: "DC Offset", Order: 5)]
        [EnabledIf(nameof(IsOffsetSupported), true, HideIfDisabled = true)]
        public bool SetOffset { get; set; } = false;

        [Display("DC Offset (V)", Group: "DC Offset", Order: 5.1)]
        [Unit("V")]
        [EnabledIf(nameof(SetOffset), true, HideIfDisabled = false)]
        public double Offset { get; set; } = 0.0;

        #endregion

        #region Run

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;
            if (CC == null) throw new Exception($"No definition found for model '{Awg.Model}'.");

            var culture = System.Globalization.CultureInfo.InvariantCulture;
            var def = AwgScpiRepository.GetDefinition(Awg.Model);

            // 1. Waveform Configuration
            if (!string.IsNullOrWhiteSpace(WaveformAlias))
            {
                var waveDef = AwgScpiRepository.FindWaveform(def, WaveformAlias);
                if (waveDef == null)
                {
                    Log.Error($"Waveform '{WaveformAlias}' is not available on {Awg.Model}.");
                    UpgradeVerdict(Verdict.Fail);
                    return;
                }
                string scpiVal = waveDef.ScpiValue ?? waveDef.Name;

                if (waveDef.IsArb)
                {
                    // Cas ARB (Custom ou Prédéfini)
                    string arbName = string.IsNullOrWhiteSpace(scpiVal) ? ArbWaveformName : scpiVal;

                    if (string.IsNullOrWhiteSpace(arbName))
                    {
                        Log.Error("ARB Waveform Name is empty.");
                        UpgradeVerdict(Verdict.Fail);
                        return;
                    }

                    // Sélection de l'ARB
                    if (!string.IsNullOrEmpty(CC.ArbSelectCommand))
                        Validated(CC.ArbSelectCommand.Replace("{ScpiValue}", arbName), null, null);

                    // Activation du mode ARB
                    if (!string.IsNullOrEmpty(CC.ArbActivateCommand))
                    {
                        if (!Validated(CC.ArbActivateCommand, CC.ArbQuery, arbName))
                        {
                            Log.Error($"ARB activation failed for '{arbName}'.");
                            UpgradeVerdict(Verdict.Fail);
                            return;
                        }
                    }
                    Awg.ActiveWaveform = arbName;
                }
                else
                {
                    // Waveform Standard
                    if (!string.IsNullOrEmpty(CC.FunctionCommand))
                    {
                        if (!Validated(CC.FunctionCommand.Replace("{Waveform}", scpiVal), CC.FunctionQuery, scpiVal))
                        {
                            UpgradeVerdict(Verdict.Fail);
                            return;
                        }
                        Awg.ActiveWaveform = waveDef.Name;
                    }
                }
            }

            // 2. Frequency
            if (SetFrequency && IsFrequencySupported)
            {
                string fStr = Frequency.ToString("G", culture);
                if (Validated(CC.FrequencyCommand.Replace("{Value}", fStr), CC.FrequencyQuery, fStr))
                    Awg.ActiveFrequency = Frequency;
            }

            // 3. Amplitude
            if (SetAmplitude && IsAmplitudeSupported)
            {
                string aStr = Amplitude.ToString("G", culture);
                if (Validated(CC.AmplitudeCommand.Replace("{Value}", aStr), CC.AmplitudeQuery, aStr))
                    Awg.ActiveAmplitude = Amplitude;
            }

            // 4. Offset
            if (SetOffset && IsOffsetSupported)
            {
                string oStr = Offset.ToString("G", culture);
                if (Validated(CC.OffsetCommand.Replace("{Value}", oStr), CC.OffsetQuery, oStr))
                    Awg.ActiveOffset = Offset;
            }

            Awg.WaitForIdle();
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}