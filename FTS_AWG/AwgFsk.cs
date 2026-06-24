using OpenTap;
using System;
using System.Collections.Generic;
using System.Linq;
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

        [Display("AWG", "Select the target Arbitrary Waveform Generator instrument.", Group: "Hardware", Order: 1)]
        public GenericAwg Awg
        {
            get => _awg;
            set
            {
                _awg = value;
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

        [Browsable(false)]
        public bool IsInternalSelected => SourceName?.Equals("Internal", StringComparison.OrdinalIgnoreCase) ?? true;

        #endregion

        #region Properties

        [Display("Enable FSK", "Toggle Frequency Shift Keying state ON or OFF.", Group: "Setup", Order: 2)]
        public bool Enable { get; set; } = true;

        [Display("Hop Frequency", "The frequency the AWG 'hops' to when the FSK signal is high.", Group: "FSK Parameters", Order: 3)]
        [Unit("Hz")]
        [EnabledIf(nameof(IsHopFreqSupported), true, HideIfDisabled = true)]
        public double HopFrequency { get; set; } = 1000.0;

        [Display("Modulation Source", "Choose 'Internal' for a fixed rate or 'External' to trigger hops via a BNC input.", Group: "FSK Parameters", Order: 5)]
        [EnabledIf(nameof(IsFskSourceSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableModSources))]
        public string SourceName { get; set; }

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

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            var def = AwgScpiRepository.GetDefinition(Awg.Model) ?? throw new Exception("Definition not found.");

            // 1. Safety: Disable FSK first
            Awg.ScpiCommandValidated(CC.FskStatOffCommand, CC.FskStatQuery, CC.FskStatOff ?? "0");

            if (!Enable)
            {
                Log.Info("FSK modulation disabled.");
                return;
            }

            // 2. Configure Hop Frequency
            if (IsHopFreqSupported)
            {
                string hopStr = HopFrequency.ToString("F3", CultureInfo.InvariantCulture);
                Awg.ScpiCommandValidated(CC.FskHopFreqCommand.Replace("{Value}", hopStr), CC.FskHopFreqQuery, hopStr);
            }

            // 3. Configure Source from XML List
            if (IsFskSourceSupported && !string.IsNullOrEmpty(SourceName))
            {
                var src = def.FskModulationSources.FirstOrDefault(s => s.Name == SourceName);
                if (src != null)
                {
                    Awg.ScpiCommandValidated(CC.FskSourceCommand.Replace("{Value}", src.ScpiValue), CC.FskSourceQuery, src.ScpiValue);
                }
            }

            // 4. Configure Rate (Internal only)
            if (IsInternalSelected && IsFskRateSupported)
            {
                string rateStr = FskRate.ToString("F3", CultureInfo.InvariantCulture);
                Awg.ScpiCommandValidated(CC.FskRateCommand.Replace("{Value}", rateStr), CC.FskRateQuery, rateStr);
            }

            // 5. Final Enable
            Awg.ScpiCommandValidated(CC.FskStatOnCommand, CC.FskStatQuery, CC.FskStatOn ?? "1");
            Log.Info($"FSK Modulation enabled: Hopping to {HopFrequency} Hz via {SourceName}.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}