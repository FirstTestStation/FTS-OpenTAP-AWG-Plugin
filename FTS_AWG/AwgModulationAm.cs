using OpenTap;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.Globalization;
using System.ComponentModel;

namespace FTS_AWG
{
    [Display("AWG Modulation AM", Groups: new[] { "FTS_AWG", "Advanced" },
        Description: "Configures Amplitude Modulation (AM) using dynamic XML definitions for both functions and sources.")]
    public class AwgModulationAm : BaseAwgTestStep
    {
        #region Hardware & Cache

        private GenericAwg _awg;

        private AwgDefinition GetDef() => AwgScpiRepository.GetDefinition(Awg?.Model);

        [Display("AWG", "Select the target Arbitrary Waveform Generator instrument.", Group: "Hardware", Order: 1)]
        public override GenericAwg Awg
        {
            get => _awg;
            set
            {
                _awg = value;
                OnPropertyChanged(nameof(IsMultiChannel));
                _cc = null;
                OnPropertyChanged(nameof(IsAmSourceSupported));
                OnPropertyChanged(nameof(IsAmDepthSupported));
                OnPropertyChanged(nameof(IsAmIntFreqSupported));
                OnPropertyChanged(nameof(IsAmIntFuncSupported));
                OnPropertyChanged(nameof(AvailableAmFunctions));
                OnPropertyChanged(nameof(AvailableModSources));
            }
        }

        private AwgCommonCommands _cc;
        private AwgCommonCommands CC => _cc ??= AwgScpiRepository.GetDefinition(Awg?.Model)?.CommonCommands;

        #endregion

        #region Visibility Helpers

        [Browsable(false)] public bool IsAmSourceSupported => !string.IsNullOrEmpty(CC?.AmSourceCommand);
        [Browsable(false)] public bool IsAmDepthSupported => !string.IsNullOrEmpty(CC?.AmDepthCommand);
        [Browsable(false)] public bool IsAmIntFreqSupported => !string.IsNullOrEmpty(CC?.AmIntFreqCommand);
        [Browsable(false)] public bool IsAmIntFuncSupported => !string.IsNullOrEmpty(CC?.AmIntFuncCommand);

        // Helper to check if currently selected source is the one labeled "Internal" in XML
        [Browsable(false)]
        public bool IsInternalSelected => string.IsNullOrEmpty(SourceAlias) || SourceAlias.Equals("Internal", StringComparison.OrdinalIgnoreCase);

        #endregion

        #region Properties

        [Display("Enable AM", "Toggle Amplitude Modulation state ON or OFF.", Group: "Setup", Order: 2)]
        public bool Enable { get; set; } = true;

        [Browsable(false)] public string SourceAlias { get; set; } = "";

        [Display("Modulation Source", "Select the trigger/signal source for modulation (Internal/External).", Group: "AM Parameters", Order: 3)]
        [EnabledIf(nameof(IsAmSourceSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableModSources))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string SourceName
        {
            get => AwgScpiRepository.FindItem(GetDef()?.AmModulationSources, SourceAlias)?.Name ?? SourceAlias;
            set => SourceAlias = AwgScpiRepository.ToAlias(GetDef()?.AmModulationSources, i => i.Name, i => i.Alias, value);
        }

        [Browsable(false)] public string InternalFunctionAlias { get; set; } = "";

        [Display("Modulation Shape", "The waveform shape used for the internal modulating signal.", Group: "AM Parameters", Order: 4)]
        [EnabledIf(nameof(IsAmIntFuncSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsInternalSelected), true, HideIfDisabled = false)]
        [AvailableValues(nameof(AvailableAmFunctions))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string InternalFunctionName
        {
            get => AwgScpiRepository.FindItem(GetDef()?.AmInternalFunctions, InternalFunctionAlias)?.Name ?? InternalFunctionAlias;
            set => InternalFunctionAlias = AwgScpiRepository.ToAlias(GetDef()?.AmInternalFunctions, i => i.Name, i => i.Alias, value);
        }

        [Display("AM Depth", "The extent of amplitude variation relative to the unmodulated carrier.", Group: "AM Parameters", Order: 5)]
        [Unit("%")]
        [EnabledIf(nameof(IsAmDepthSupported), true, HideIfDisabled = true)]
        public double Depth { get; set; } = 100.0;

        [Display("Internal Frequency", "The frequency of the internal modulating oscillator.", Group: "AM Parameters", Order: 6)]
        [Unit("Hz")]
        [EnabledIf(nameof(IsAmIntFreqSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsInternalSelected), true, HideIfDisabled = false)]
        public double InternalFrequency { get; set; } = 1000.0;

        [Browsable(false)]
        public List<string> AvailableAmFunctions =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.AmInternalFunctions.Select(f => f.Name).ToList()
            ?? new List<string>();

        [Browsable(false)]
        public List<string> AvailableModSources =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.AmModulationSources.Select(s => s.Name).ToList()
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
                    (IsAmSourceSupported && !string.IsNullOrEmpty(SourceAlias) && AwgScpiRepository.FindItem(def.AmModulationSources, SourceAlias) == null) ? $"Modulation source '{SourceAlias}'" :
                    (IsInternalSelected && IsAmIntFuncSupported && !string.IsNullOrEmpty(InternalFunctionAlias) && AwgScpiRepository.FindItem(def.AmInternalFunctions, InternalFunctionAlias) == null) ? $"Modulation shape '{InternalFunctionAlias}'" :
                    null;
                if (missing != null)
                {
                    Log.Error($"{missing} is not available on {Awg.Model}.");
                    UpgradeVerdict(Verdict.Fail);
                    return;
                }
            }

            // 1. Safety: Disable AM first
            Validated(CC.AmStatOffCommand, CC.AmStatQuery, CC.AmStatOff ?? "0");

            if (!Enable)
            {
                Log.Info("AM modulation disabled.");
                return;
            }

            // 2. Configure Source from XML List
            if (IsAmSourceSupported && !string.IsNullOrEmpty(SourceAlias))
            {
                var src = AwgScpiRepository.FindItem(def.AmModulationSources, SourceAlias);
                if (src != null)
                {
                    Validated(CC.AmSourceCommand.Replace("{Value}", src.ScpiValue), CC.AmSourceQuery, src.ScpiValue);
                }
            }

            // 3. Configure Depth
            if (IsAmDepthSupported)
            {
                string depthStr = Depth.ToString("F2", CultureInfo.InvariantCulture);
                Validated(CC.AmDepthCommand.Replace("{Value}", depthStr), CC.AmDepthQuery, depthStr);
            }

            // 4. Configure Internal Parameters (Only if Source is "Internal")
            if (IsInternalSelected)
            {
                // Shape
                if (IsAmIntFuncSupported && !string.IsNullOrEmpty(InternalFunctionAlias))
                {
                    var func = AwgScpiRepository.FindItem(def.AmInternalFunctions, InternalFunctionAlias);
                    if (func != null)
                        Validated(CC.AmIntFuncCommand.Replace("{Value}", func.ScpiValue), CC.AmIntFuncQuery, func.ScpiValue);
                }

                // Internal Frequency
                if (IsAmIntFreqSupported)
                {
                    string freqStr = InternalFrequency.ToString("F3", CultureInfo.InvariantCulture);
                    Validated(CC.AmIntFreqCommand.Replace("{Value}", freqStr), CC.AmIntFreqQuery, freqStr);
                }
            }

            // 5. Final Enable
            Validated(CC.AmStatOnCommand, CC.AmStatQuery, CC.AmStatOn ?? "1");
            Log.Info($"AM Modulation enabled: {Depth}% depth via {SourceName}.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}