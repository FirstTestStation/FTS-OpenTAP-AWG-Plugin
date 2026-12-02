using OpenTap;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Serialization;
using System.Globalization;
using System.ComponentModel;

namespace FTS_AWG
{
    [Display("AWG Modulation FSK", Groups: new[] { "FTS_AWG", "Advanced" },
        Description: "Configures Frequency Shift Keying (FSK). The output frequency 'hops' between the carrier and a specified hop frequency.")]
    public class AwgFsk : BaseAwgTestStep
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
                OnPropertyChanged(nameof(IsHopFreqSupported));
                OnPropertyChanged(nameof(IsFskRateSupported));
                OnPropertyChanged(nameof(IsFskSourceSupported));
                OnPropertyChanged(nameof(AvailableModSources));
            }
        }

        private AwgCommonCommands _cc;
        private AwgCommonCommands CC => _cc ??= AwgScpiRepository.GetDefinition(Awg?.Model)?.CommonCommands;

        #endregion

        #region Visibility Helpers

        [Browsable(false)] public bool IsHopFreqSupported => !string.IsNullOrEmpty(CC?.FskHopFreqCommand);
        [Browsable(false)] public bool IsFskRateSupported => !string.IsNullOrEmpty(CC?.FskRateCommand);
        [Browsable(false)] public bool IsFskSourceSupported => !string.IsNullOrEmpty(CC?.FskSourceCommand);

        // Tested on the ALIAS ("Internal"), so it works whatever the label of the selected AWG
        [Browsable(false)]
        public bool IsInternalSelected => string.IsNullOrEmpty(SourceAlias) || SourceAlias.Equals("Internal", StringComparison.OrdinalIgnoreCase);

        #endregion

        #region Properties

        [Display("Enable FSK", "Toggle Frequency Shift Keying state ON or OFF.", Group: "Setup", Order: 2)]
        public bool Enable { get; set; } = true;

        [Display("Hop Frequency", "The frequency the AWG 'hops' to when the FSK signal is high.", Group: "FSK Parameters", Order: 3)]
        [Unit("Hz")]
        [EnabledIf(nameof(IsHopFreqSupported), true, HideIfDisabled = true)]
        public double HopFrequency { get; set; } = 1000.0;

        [Browsable(false)] public string SourceAlias { get; set; } = "";

        [Display("Modulation Source", "Choose 'Internal' for a fixed rate or 'External' to trigger hops via a BNC input.", Group: "FSK Parameters", Order: 5)]
        [EnabledIf(nameof(IsFskSourceSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableModSources))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string SourceName
        {
            get => AwgScpiRepository.FindItem(GetDef()?.FskModulationSources, SourceAlias)?.Name ?? SourceAlias;
            set => SourceAlias = AwgScpiRepository.ToAlias(GetDef()?.FskModulationSources, i => i.Name, i => i.Alias, value);
        }

        [Display("FSK Rate", "The rate (frequency) at which the output toggles between carrier and hop frequency.", Group: "FSK Parameters", Order: 4)]
        [Unit("Hz")]
        [EnabledIf(nameof(IsFskRateSupported), true, HideIfDisabled = true)]
        [EnabledIf(nameof(IsInternalSelected), true, HideIfDisabled = false)]
        public double FskRate { get; set; } = 10.0;

        [Browsable(false)]
        public List<string> AvailableModSources =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.FskModulationSources.Select(s => s.Name).ToList()
            ?? new List<string>();

        #endregion

        #region Run

        protected override ChannelScope Scope => ChannelScope.Modulation;

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;
            var def = AwgScpiRepository.GetDefinition(Awg.Model) ?? throw new Exception("Definition not found.");

            // 0. Resolve the source alias on this AWG BEFORE sending anything
            if (Enable && IsFskSourceSupported && !string.IsNullOrEmpty(SourceAlias)
                && AwgScpiRepository.FindItem(def.FskModulationSources, SourceAlias) == null)
            {
                Log.Error($"FSK source '{SourceAlias}' is not available on {Awg.Model}.");
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            // 1. Safety: Disable FSK first
            Validated(CC.FskStatOffCommand, CC.FskStatQuery, CC.FskStatOff ?? "0");

            if (!Enable)
            {
                Log.Info("FSK modulation disabled.");
                return;
            }

            // 2. Configure Hop Frequency
            if (IsHopFreqSupported)
            {
                string hopStr = HopFrequency.ToString("F3", CultureInfo.InvariantCulture);
                Validated(CC.FskHopFreqCommand.Replace("{Value}", hopStr), CC.FskHopFreqQuery, hopStr);
            }

            // 3. Configure Source from XML List
            if (IsFskSourceSupported && !string.IsNullOrEmpty(SourceAlias))
            {
                var src = AwgScpiRepository.FindItem(def.FskModulationSources, SourceAlias);
                if (src != null)
                {
                    Validated(CC.FskSourceCommand.Replace("{Value}", src.ScpiValue), CC.FskSourceQuery, src.ScpiValue);
                }
            }

            // 4. Configure Rate (Internal only)
            if (IsInternalSelected && IsFskRateSupported)
            {
                string rateStr = FskRate.ToString("F3", CultureInfo.InvariantCulture);
                Validated(CC.FskRateCommand.Replace("{Value}", rateStr), CC.FskRateQuery, rateStr);
            }

            // 5. Final Enable
            Validated(CC.FskStatOnCommand, CC.FskStatQuery, CC.FskStatOn ?? "1");
            Log.Info($"FSK Modulation enabled: Hopping to {HopFrequency} Hz via {SourceName}.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}