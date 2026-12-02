using OpenTap;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Serialization;
using System.ComponentModel;

namespace FTS_AWG
{
    [Display("AWG Modulation FM", Groups: new[] { "FTS_AWG", "Advanced" },
        Description: "Configures Frequency Modulation (FM). The carrier frequency is shifted by the modulating signal.")]
    public class AwgModulationFm : BaseAwgTestStep
    {
        #region Hardware & Cache

        private GenericAwg _awg;

        private AwgDefinition GetDef() => AwgScpiRepository.GetDefinition(Awg?.Model);

        [Display("AWG", "Select the target Arbitrary Waveform Generator.", Group: "Hardware", Order: 1)]
        public override GenericAwg Awg
        {
            get => _awg;
            set
            {
                _awg = value;
                OnPropertyChanged(nameof(IsMultiChannel));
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
        public bool IsInternalSelected => string.IsNullOrEmpty(SourceAlias) || SourceAlias.Equals("Internal", StringComparison.OrdinalIgnoreCase);

        #endregion

        #region Properties

        [Display("Enable FM", "Toggle Frequency Modulation state ON or OFF.", Group: "Setup", Order: 2)]
        public bool Enable { get; set; } = true;

        [Browsable(false)] public string SourceAlias { get; set; } = "";

        [Display("Modulation Source", "Choose 'Internal' for the built-in oscillator or 'External' for the BNC input.", Group: "FM Parameters", Order: 3)]
        [EnabledIf(nameof(IsFmSourceSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableModSources))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string SourceName
        {
            get => AwgScpiRepository.FindItem(GetDef()?.FmModulationSources, SourceAlias)?.Name ?? SourceAlias;
            set => SourceAlias = AwgScpiRepository.ToAlias(GetDef()?.FmModulationSources, i => i.Name, i => i.Alias, value);
        }

        [Browsable(false)] public string InternalFunctionAlias { get; set; } = "";

        [Display("Modulation Shape", "The waveform shape of the internal modulating signal (e.g., Sine, Square).", Group: "FM Parameters", Order: 4)]
        [EnabledIf(nameof(IsFmIntFuncSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsInternalSelected), true, HideIfDisabled = false)]
        [AvailableValues(nameof(AvailableFmFunctions))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string InternalFunctionName
        {
            get => AwgScpiRepository.FindItem(GetDef()?.FmInternalFunctions, InternalFunctionAlias)?.Name ?? InternalFunctionAlias;
            set => InternalFunctionAlias = AwgScpiRepository.ToAlias(GetDef()?.FmInternalFunctions, i => i.Name, i => i.Alias, value);
        }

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

        protected override ChannelScope Scope => ChannelScope.Modulation;

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;
            var def = AwgScpiRepository.GetDefinition(Awg.Model) ?? throw new Exception("Definition not found.");

            // 0. Resolve the aliases (stored in the TapPlan) on this AWG BEFORE sending anything
            if (Enable)
            {
                string missing =
                    (IsFmSourceSupported && !string.IsNullOrEmpty(SourceAlias) && AwgScpiRepository.FindItem(def.FmModulationSources, SourceAlias) == null) ? $"Modulation source '{SourceAlias}'" :
                    (IsInternalSelected && IsFmIntFuncSupported && !string.IsNullOrEmpty(InternalFunctionAlias) && AwgScpiRepository.FindItem(def.FmInternalFunctions, InternalFunctionAlias) == null) ? $"Modulation shape '{InternalFunctionAlias}'" :
                    null;
                if (missing != null)
                {
                    Log.Error($"{missing} is not available on {Awg.Model}.");
                    UpgradeVerdict(Verdict.Fail);
                    return;
                }
            }

            // 1. Safety: Disable FM first 
            Validated(CC.FmStatOffCommand, CC.FmStatQuery, CC.FmStatOff ?? "0");

            if (!Enable)
            {
                Log.Info("FM modulation disabled.");
                return;
            }

            // 2. Configure Source from XML
            if (IsFmSourceSupported && !string.IsNullOrEmpty(SourceAlias))
            {
                var src = AwgScpiRepository.FindItem(def.FmModulationSources, SourceAlias);
                if (src != null)
                {
                    Validated(CC.FmSourceCommand.Replace("{Value}", src.ScpiValue), CC.FmSourceQuery, src.ScpiValue);
                }
            }

            // 3. Deviation
            if (IsFmDeviationSupported)
            {
                string devStr = Deviation.ToString("F3", CultureInfo.InvariantCulture);
                Validated(CC.FmDeviationCommand.Replace("{Value}", devStr), CC.FmDeviationQuery, devStr);
            }

            // 4. Internal Modulation Settings
            if (IsInternalSelected)
            {
                // Shape
                if (IsFmIntFuncSupported && !string.IsNullOrEmpty(InternalFunctionAlias))
                {
                    var func = AwgScpiRepository.FindItem(def.FmInternalFunctions, InternalFunctionAlias);
                    if (func != null)
                        Validated(CC.FmIntFuncCommand.Replace("{Value}", func.ScpiValue), CC.FmIntFuncQuery, func.ScpiValue);
                }

                // Internal Frequency
                if (IsFmIntFreqSupported)
                {
                    string freqStr = InternalFrequency.ToString("F3", CultureInfo.InvariantCulture);
                    Validated(CC.FmIntFreqCommand.Replace("{Value}", freqStr), CC.FmIntFreqQuery, freqStr);
                }
            }

            // 5. Final Enable
            Validated(CC.FmStatOnCommand, CC.FmStatQuery, CC.FmStatOn ?? "1");
            Log.Info($"FM Modulation enabled: {Deviation} Hz deviation via {SourceName}.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}