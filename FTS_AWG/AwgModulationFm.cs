using OpenTap;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.ComponentModel;

namespace FTS_AWG
{
    [Display("AWG Modulation FM", Groups: new[] { "FTS_AWG", "Advanced" },
        Description: "Configures Frequency Modulation (FM). The carrier frequency is shifted by the modulating signal.")]
    public class AwgModulationFm : BaseAwgTestStep
    {
        #region Hardware & Cache

        private GenericAwg _awg;

        [Display("AWG", "Select the target Arbitrary Waveform Generator.", Group: "Hardware", Order: 1)]
        public GenericAwg Awg
        {
            get => _awg;
            set
            {
                _awg = value;
                _cc = null;
                OnPropertyChanged(nameof(IsFmSourceSupported));
                OnPropertyChanged(nameof(IsFmDeviationSupported));
                OnPropertyChanged(nameof(IsFmIntFreqSupported));
                OnPropertyChanged(nameof(IsFmIntFuncSupported));
                OnPropertyChanged(nameof(AvailableFmFunctions));
                OnPropertyChanged(nameof(AvailableModSources));
            }
        }

        private AwgCommonCommands _cc;
        private AwgCommonCommands CC => _cc ??= AwgScpiRepository.GetDefinition(Awg?.Model)?.CommonCommands;

        #endregion

        #region Visibility Helpers

        [Browsable(false)] public bool IsFmSourceSupported => !string.IsNullOrEmpty(CC?.FmSourceCommand);
        [Browsable(false)] public bool IsFmDeviationSupported => !string.IsNullOrEmpty(CC?.FmDeviationCommand);
        [Browsable(false)] public bool IsFmIntFreqSupported => !string.IsNullOrEmpty(CC?.FmIntFreqCommand);
        [Browsable(false)] public bool IsFmIntFuncSupported => !string.IsNullOrEmpty(CC?.FmIntFuncCommand);

        [Browsable(false)]
        public bool IsInternalSelected => SourceName?.Equals("Internal", StringComparison.OrdinalIgnoreCase) ?? true;

        #endregion

        #region Properties

        [Display("Enable FM", "Toggle Frequency Modulation state ON or OFF.", Group: "Setup", Order: 2)]
        public bool Enable { get; set; } = true;

        [Display("Modulation Source", "Choose 'Internal' for the built-in oscillator or 'External' for the BNC input.", Group: "FM Parameters", Order: 3)]
        [EnabledIf(nameof(IsFmSourceSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableModSources))]
        public string SourceName { get; set; }

        [Display("Modulation Shape", "The waveform shape of the internal modulating signal (e.g., Sine, Square).", Group: "FM Parameters", Order: 4)]
        [EnabledIf(nameof(IsFmIntFuncSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsInternalSelected), true, HideIfDisabled = false)]
        [AvailableValues(nameof(AvailableFmFunctions))]
        public string InternalFunctionName { get; set; }

        [Display("Frequency Deviation", "The maximum peak frequency shift from the carrier frequency.", Group: "FM Parameters", Order: 5)]
        [Unit("Hz")]
        [EnabledIf(nameof(IsFmDeviationSupported), true, HideIfDisabled = true)]
        public double Deviation { get; set; } = 100.0;

        [Display("Internal Frequency", "The frequency of the internal modulating signal.", Group: "FM Parameters", Order: 6)]
        [Unit("Hz")]
        [EnabledIf(nameof(IsFmIntFreqSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsInternalSelected), true, HideIfDisabled = false)]
        public double InternalFrequency { get; set; } = 1000.0;

        [Browsable(false)]
        public List<string> AvailableFmFunctions =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.FmInternalFunctions.Select(f => f.Name).ToList()
            ?? new List<string>();

        [Browsable(false)]
        public List<string> AvailableModSources =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.FmModulationSources.Select(s => s.Name).ToList()
            ?? new List<string>();

        #endregion

        #region Run

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            var def = AwgScpiRepository.GetDefinition(Awg.Model) ?? throw new Exception("Definition not found.");

            // 1. Safety: Disable FM first 
            Awg.ScpiCommandValidated(CC.FmStatOffCommand, CC.FmStatQuery, CC.FmStatOff ?? "0");

            if (!Enable)
            {
                Log.Info("FM modulation disabled.");
                return;
            }

            // 2. Configure Source from XML
            if (IsFmSourceSupported && !string.IsNullOrEmpty(SourceName))
            {
                var src = def.FmModulationSources.FirstOrDefault(s => s.Name == SourceName);
                if (src != null)
                {
                    Awg.ScpiCommandValidated(CC.FmSourceCommand.Replace("{Value}", src.ScpiValue), CC.FmSourceQuery, src.ScpiValue);
                }
            }

            // 3. Deviation
            if (IsFmDeviationSupported)
            {
                string devStr = Deviation.ToString("F3", CultureInfo.InvariantCulture);
                Awg.ScpiCommandValidated(CC.FmDeviationCommand.Replace("{Value}", devStr), CC.FmDeviationQuery, devStr);
            }

            // 4. Internal Modulation Settings
            if (IsInternalSelected)
            {
                // Shape
                if (IsFmIntFuncSupported && !string.IsNullOrEmpty(InternalFunctionName))
                {
                    var func = def.FmInternalFunctions.FirstOrDefault(f => f.Name == InternalFunctionName);
                    if (func != null)
                        Awg.ScpiCommandValidated(CC.FmIntFuncCommand.Replace("{Value}", func.ScpiValue), CC.FmIntFuncQuery, func.ScpiValue);
                }

                // Internal Frequency
                if (IsFmIntFreqSupported)
                {
                    string freqStr = InternalFrequency.ToString("F3", CultureInfo.InvariantCulture);
                    Awg.ScpiCommandValidated(CC.FmIntFreqCommand.Replace("{Value}", freqStr), CC.FmIntFreqQuery, freqStr);
                }
            }

            // 5. Final Enable
            Awg.ScpiCommandValidated(CC.FmStatOnCommand, CC.FmStatQuery, CC.FmStatOn ?? "1");
            Log.Info($"FM Modulation enabled: {Deviation} Hz deviation via {SourceName}.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}