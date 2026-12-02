using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace FTS_AWG
{
    [Display("AWG Burst", Groups: new[] { "FTS_AWG", "Advanced" },
        Description: "Configures burst mode on the AWG using dynamic XML definitions.")]
    public class AwgBurst : BaseAwgTestStep
    {
        #region Hardware & Command Cache

        private GenericAwg _awg;

        private AwgDefinition GetDef() => AwgScpiRepository.GetDefinition(Awg?.Model);

        [Display("AWG", "The AWG instrument to configure.", Group: "Hardware", Order: 1)]
        public override GenericAwg Awg
        {
            get => _awg;
            set
            {
                _awg = value;
                OnPropertyChanged(nameof(IsMultiChannel));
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

        [Browsable(false)] public string SourceAlias { get; set; } = "";

        [Display("Burst Source", "Select Internal or External signal source.", Group: "Burst Parameters", Order: 3)]
        [AvailableValues(nameof(AvailableBurstSources))]
        [EnabledIf(nameof(IsBurstSourceSupported), true, HideIfDisabled = true)]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string Source
        {
            get => AwgScpiRepository.FindItem(GetDef()?.BurstSources, SourceAlias)?.Name ?? SourceAlias;
            set => SourceAlias = AwgScpiRepository.ToAlias(GetDef()?.BurstSources, i => i.Name, i => i.Alias, value);
        }

        [Browsable(false)] public string BurstModeAlias { get; set; } = "";

        [Display("Burst Mode", "Triggered (Fixed cycles) or Gated (Continuous while active).", Group: "Burst Parameters", Order: 4)]
        [AvailableValues(nameof(AvailableBurstModes))]
        [EnabledIf(nameof(IsBurstModeSupported), true, HideIfDisabled = true)]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string BurstMode
        {
            get => AwgScpiRepository.FindItem(GetDef()?.BurstModes, BurstModeAlias)?.Name ?? BurstModeAlias;
            set => BurstModeAlias = AwgScpiRepository.ToAlias(GetDef()?.BurstModes, i => i.Name, i => i.Alias, value);
        }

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

        [Browsable(false)] public string TriggerSourceAlias { get; set; } = "";

        [Display("Trigger Source", "The signal that initiates the burst.", Group: "Burst Parameters", Order: 9)]
        [AvailableValues(nameof(AvailableTriggerSources))]
        [EnabledIf(nameof(IsTrigSourceSupported), true, HideIfDisabled = true)]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string TriggerSource
        {
            get => AwgScpiRepository.FindItem(GetDef()?.TriggerSources, TriggerSourceAlias)?.Name ?? TriggerSourceAlias;
            set => TriggerSourceAlias = AwgScpiRepository.ToAlias(GetDef()?.TriggerSources, i => i.Name, i => i.Alias, value);
        }

        [Browsable(false)] public string GatePolarityAlias { get; set; } = "";

        [Display("Gate Polarity", "Signal level to activate output in Gated mode (Normal/Inverted).", Group: "Burst Parameters", Order: 10)]
        [EnabledIf(nameof(IsGatePolaritySupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailablePolarities))] // Links to the list below
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string GatePolarity
        {
            get => AwgScpiRepository.FindItem(GetDef()?.Polarities, GatePolarityAlias)?.Name ?? GatePolarityAlias;
            set => GatePolarityAlias = AwgScpiRepository.ToAlias(GetDef()?.Polarities, i => i.Name, i => i.Alias, value);
        }

        [Browsable(false)]
        public List<string> AvailablePolarities =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.Polarities.Select(p => p.Name).ToList()
            ?? new List<string>();

        #endregion

        #region Run Logic

        protected override ChannelScope Scope => ChannelScope.Modulation;

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;
            var def = AwgScpiRepository.GetDefinition(Awg.Model) ?? throw new Exception($"Missing definition for {Awg.Model}");
            var cc = def.CommonCommands;

            // 0. Resolve the aliases (stored in the TapPlan) on this AWG BEFORE sending anything
            if (Enable)
            {
                var modeResolved = AwgScpiRepository.FindItem(def.BurstModes, BurstModeAlias);
                bool gated = IsBurstModeSupported && modeResolved?.Alias != null
                             && modeResolved.Alias.Equals("Gated", StringComparison.OrdinalIgnoreCase);
                string missing =
                    (IsBurstSourceSupported && !string.IsNullOrEmpty(SourceAlias) && AwgScpiRepository.FindItem(def.BurstSources, SourceAlias) == null) ? $"Burst source '{SourceAlias}'" :
                    (IsBurstModeSupported && !string.IsNullOrEmpty(BurstModeAlias) && modeResolved == null) ? $"Burst mode '{BurstModeAlias}'" :
                    (!gated && IsTrigSourceSupported && !string.IsNullOrEmpty(TriggerSourceAlias) && AwgScpiRepository.FindItem(def.TriggerSources, TriggerSourceAlias) == null) ? $"Trigger source '{TriggerSourceAlias}'" :
                    (gated && IsGatePolaritySupported && !string.IsNullOrEmpty(GatePolarityAlias) && AwgScpiRepository.FindItem(def.Polarities, GatePolarityAlias) == null) ? $"Gate polarity '{GatePolarityAlias}'" :
                    null;
                if (missing != null)
                {
                    Log.Error($"{missing} is not available on {Awg.Model}.");
                    UpgradeVerdict(Verdict.Fail);
                    return;
                }
            }

            // 1. Initial State: Disable Burst
            Validated(cc.BurstStatOffCommand, cc.BurstStatQuery, cc.BurstStatOff ?? "0");

            if (!Enable)
            {
                Log.Info("Burst mode disabled.");
                return;
            }

            // 2. Configure Burst Source (Internal/External)
            if (IsBurstSourceSupported && !string.IsNullOrEmpty(SourceAlias))
            {
                var srcItem = AwgScpiRepository.FindItem(def.BurstSources, SourceAlias);
                if (srcItem != null)
                    Validated(cc.BurstSourceCommand.Replace("{Value}", srcItem.ScpiValue), cc.BurstSourceQuery, srcItem.ScpiValue);
            }

            // 3. Configure Burst Mode (Triggered/Gated)
            bool isGated = false;
            if (IsBurstModeSupported && !string.IsNullOrEmpty(BurstModeAlias))
            {
                var modeItem = AwgScpiRepository.FindItem(def.BurstModes, BurstModeAlias);
                if (modeItem != null)
                {
                    Validated(cc.BurstModeCommand.Replace("{Value}", modeItem.ScpiValue), cc.BurstModeQuery, modeItem.ScpiValue);
                    isGated = modeItem.Alias.Equals("Gated", StringComparison.OrdinalIgnoreCase);
                }
            }

            // 4. Configure Parameters (If not Gated)
            if (!isGated)
            {
                if (IsCycleCountSupported)
                    Validated(cc.BurstCycleCommand.Replace("{Value}", CycleCount.ToString()), cc.BurstCycleQuery, CycleCount.ToString());

                if (IsBurstPhaseSupported)
                {
                    string phaseStr = BurstPhase.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                    Validated(cc.BurstPhaseCommand.Replace("{Value}", phaseStr), cc.BurstPhaseQuery, phaseStr);
                }

                if (IsBurstRateSupported)
                {
                    string rateStr = BurstRate.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                    Validated(cc.BurstRateCommand.Replace("{Value}", rateStr), cc.BurstRateQuery, rateStr);
                }

                // 5. Trigger Source Logic
                if (IsTrigSourceSupported && !string.IsNullOrEmpty(TriggerSourceAlias))
                {
                    var trigItem = AwgScpiRepository.FindItem(def.TriggerSources, TriggerSourceAlias);
                    if (trigItem != null)
                        Validated(cc.BurstTrigSourceCommand.Replace("{Value}", trigItem.ScpiValue), cc.BurstTrigSourceQuery, trigItem.ScpiValue);
                }
            }
            else // Gated Specifics
            {
                if (IsGatePolaritySupported && !string.IsNullOrEmpty(GatePolarityAlias))
                {
                    // Find the XML item where Name matches the GUI selection
                    var polItem = AwgScpiRepository.FindItem(def.Polarities, GatePolarityAlias);

                    if (polItem != null)
                    {
                        // Replaces {Value} in your command (e.g., "BURS:GATE:POL {Value}")
                        Validated(
                            cc.BurstGatePolarityCommand.Replace("{Value}", polItem.ScpiValue),
                            cc.BurstGatePolarityQuery,
                            polItem.ScpiValue
                        );
                    }
                }
            }

            // 6. Final Enable
            Validated(cc.BurstStatOnCommand, cc.BurstStatQuery, cc.BurstStatOn ?? "1");
            Log.Info($"Burst configured successfully for {Awg.Model}.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}