using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

namespace FTS_AWG
{
    [Display("AWG Burst", Groups: new[] { "FTS_AWG", "Advanced" },
        Description: "Configures burst mode on the AWG using dynamic XML definitions.")]
    public class AwgBurst : BaseAwgTestStep
    {
        #region Hardware & Command Cache

        private GenericAwg _awg;

        [Display("AWG", "The AWG instrument to configure.", Group: "Hardware", Order: 1)]
        public GenericAwg Awg
        {
            get => _awg;
            set
            {
                _awg = value;
                // Reset cache and notify UI to refresh "EnabledIf" fields
                _cc = null;
                OnPropertyChanged(nameof(IsBurstSourceSupported));
                OnPropertyChanged(nameof(IsBurstModeSupported));
                OnPropertyChanged(nameof(IsCycleCountSupported));
                OnPropertyChanged(nameof(IsBurstPhaseSupported));
                OnPropertyChanged(nameof(IsBurstRateSupported));
                OnPropertyChanged(nameof(IsBurstPeriodSupported));
                OnPropertyChanged(nameof(IsTrigSourceSupported));
                OnPropertyChanged(nameof(IsGatePolaritySupported));
                OnPropertyChanged(nameof(AvailableTriggerSources));
                OnPropertyChanged(nameof(AvailableBurstModes));
                OnPropertyChanged(nameof(AvailableBurstSources));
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

        #region Visibility Helpers (Browsable False)

        [Browsable(false)] public bool IsBurstSourceSupported => !string.IsNullOrEmpty(CC?.BurstSourceCommand);
        [Browsable(false)] public bool IsBurstModeSupported => !string.IsNullOrEmpty(CC?.BurstModeCommand);
        [Browsable(false)] public bool IsCycleCountSupported => !string.IsNullOrEmpty(CC?.BurstCycleCommand);
        [Browsable(false)] public bool IsBurstPhaseSupported => !string.IsNullOrEmpty(CC?.BurstPhaseCommand);
        [Browsable(false)] public bool IsBurstRateSupported => !string.IsNullOrEmpty(CC?.BurstRateCommand);
        [Browsable(false)] public bool IsBurstPeriodSupported => !string.IsNullOrEmpty(CC?.BurstPeriodCommand);
        [Browsable(false)] public bool IsTrigSourceSupported => !string.IsNullOrEmpty(CC?.BurstTrigSourceCommand);
        [Browsable(false)] public bool IsGatePolaritySupported => !string.IsNullOrEmpty(CC?.BurstGatePolarityCommand);

        #endregion

        #region Dynamic Lists for Dropdowns

        [Browsable(false)]
        public List<string> AvailableTriggerSources =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.TriggerSources.Select(x => x.Name).ToList() ?? new List<string>();

        [Browsable(false)]
        public List<string> AvailableBurstModes =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.BurstModes.Select(x => x.Name).ToList() ?? new List<string>();

        [Browsable(false)]
        public List<string> AvailableBurstSources =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.BurstSources.Select(x => x.Name).ToList() ?? new List<string>();

        #endregion

        #region Properties

        [Display("Enable Burst", "Turn Burst mode ON or OFF.", Group: "Setup", Order: 2)]
        public bool Enable { get; set; } = true;

        [Display("Burst Source", "Select Internal or External signal source.", Group: "Burst Parameters", Order: 3)]
        [AvailableValues(nameof(AvailableBurstSources))]
        [EnabledIf(nameof(IsBurstSourceSupported), true, HideIfDisabled = true)]
        public string Source { get; set; }

        [Display("Burst Mode", "Triggered (Fixed cycles) or Gated (Continuous while active).", Group: "Burst Parameters", Order: 4)]
        [AvailableValues(nameof(AvailableBurstModes))]
        [EnabledIf(nameof(IsBurstModeSupported), true, HideIfDisabled = true)]
        public string BurstMode { get; set; }

        [Display("Cycle Count", "Number of waveform cycles per trigger.", Group: "Burst Parameters", Order: 5)]
        [EnabledIf(nameof(IsCycleCountSupported), true, HideIfDisabled = true)]
        public int CycleCount { get; set; } = 1;

        [Display("Burst Phase", "Starting phase angle of the burst.", Group: "Burst Parameters", Order: 6)]
        [Unit("°")]
        [EnabledIf(nameof(IsBurstPhaseSupported), true, HideIfDisabled = true)]
        public double BurstPhase { get; set; } = 0.0;

        [Display("Burst Rate", "Internal repetition rate for immediate triggers.", Group: "Burst Parameters", Order: 7)]
        [Unit("Hz")]
        [EnabledIf(nameof(IsBurstRateSupported), true, HideIfDisabled = true)]
        public double BurstRate { get; set; } = 100.0;

        [Display("Burst Period", "Time between consecutive bursts.", Group: "Burst Parameters", Order: 8)]
        [Unit("s")]
        [EnabledIf(nameof(IsBurstPeriodSupported), true, HideIfDisabled = true)]
        public double BurstPeriod { get; set; } = 0.01;

        [Display("Trigger Source", "The signal that initiates the burst.", Group: "Burst Parameters", Order: 9)]
        [AvailableValues(nameof(AvailableTriggerSources))]
        [EnabledIf(nameof(IsTrigSourceSupported), true, HideIfDisabled = true)]
        public string TriggerSource { get; set; }

        [Display("Gate Polarity", "Signal level to activate output in Gated mode (Normal/Inverted).", Group: "Burst Parameters", Order: 10)]
        [EnabledIf(nameof(IsGatePolaritySupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailablePolarities))] // Links to the list below
        public string GatePolarity { get; set; }

        [Browsable(false)]
        public List<string> AvailablePolarities =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.Polarities.Select(p => p.Name).ToList()
            ?? new List<string>();

        #endregion

        #region Run Logic

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            var def = AwgScpiRepository.GetDefinition(Awg.Model) ?? throw new Exception($"Missing definition for {Awg.Model}");
            var cc = def.CommonCommands;

            // 1. Initial State: Disable Burst
            Awg.ScpiCommandValidated(cc.BurstStatOffCommand, cc.BurstStatQuery, cc.BurstStatOff ?? "0");

            if (!Enable)
            {
                Log.Info("Burst mode disabled.");
                return;
            }

            // 2. Configure Burst Source (Internal/External)
            if (IsBurstSourceSupported && !string.IsNullOrEmpty(Source))
            {
                var srcItem = def.BurstSources.FirstOrDefault(s => s.Name == Source);
                if (srcItem != null)
                    Awg.ScpiCommandValidated(cc.BurstSourceCommand.Replace("{Value}", srcItem.ScpiValue), cc.BurstSourceQuery, srcItem.ScpiValue);
            }

            // 3. Configure Burst Mode (Triggered/Gated)
            bool isGated = false;
            if (IsBurstModeSupported && !string.IsNullOrEmpty(BurstMode))
            {
                var modeItem = def.BurstModes.FirstOrDefault(m => m.Name == BurstMode);
                if (modeItem != null)
                {
                    Awg.ScpiCommandValidated(cc.BurstModeCommand.Replace("{Value}", modeItem.ScpiValue), cc.BurstModeQuery, modeItem.ScpiValue);
                    isGated = modeItem.Name.Equals("Gated", StringComparison.OrdinalIgnoreCase);
                }
            }

            // 4. Configure Parameters (If not Gated)
            if (!isGated)
            {
                if (IsCycleCountSupported)
                    Awg.ScpiCommandValidated(cc.BurstCycleCommand.Replace("{Value}", CycleCount.ToString()), cc.BurstCycleQuery, CycleCount.ToString());

                if (IsBurstPhaseSupported)
                {
                    string phaseStr = BurstPhase.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                    Awg.ScpiCommandValidated(cc.BurstPhaseCommand.Replace("{Value}", phaseStr), cc.BurstPhaseQuery, phaseStr);
                }

                if (IsBurstRateSupported)
                {
                    string rateStr = BurstRate.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                    Awg.ScpiCommandValidated(cc.BurstRateCommand.Replace("{Value}", rateStr), cc.BurstRateQuery, rateStr);
                }

                // 5. Trigger Source Logic
                if (IsTrigSourceSupported && !string.IsNullOrEmpty(TriggerSource))
                {
                    var trigItem = def.TriggerSources.FirstOrDefault(t => t.Name == TriggerSource);
                    if (trigItem != null)
                        Awg.ScpiCommandValidated(cc.BurstTrigSourceCommand.Replace("{Value}", trigItem.ScpiValue), cc.BurstTrigSourceQuery, trigItem.ScpiValue);
                }
            }
            else // Gated Specifics
            {
                if (IsGatePolaritySupported && !string.IsNullOrEmpty(GatePolarity))
                {
                    // Find the XML item where Name matches the GUI selection
                    var polItem = def.Polarities.FirstOrDefault(p => p.Name == GatePolarity);

                    if (polItem != null)
                    {
                        // Replaces {Value} in your command (e.g., "BURS:GATE:POL {Value}")
                        Awg.ScpiCommandValidated(
                            cc.BurstGatePolarityCommand.Replace("{Value}", polItem.ScpiValue),
                            cc.BurstGatePolarityQuery,
                            polItem.ScpiValue
                        );
                    }
                }
            }

            // 6. Final Enable
            Awg.ScpiCommandValidated(cc.BurstStatOnCommand, cc.BurstStatQuery, cc.BurstStatOn ?? "1");
            Log.Info($"Burst configured successfully for {Awg.Model}.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}