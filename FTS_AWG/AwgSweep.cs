using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;
using System.Globalization;

namespace FTS_AWG
{
    [Display("AWG Sweep", Groups: new[] { "FTS_AWG", "Advanced" },
        Description: "Configures frequency sweep on the AWG. Parameters are loaded dynamically from the XML.")]
    public class AwgSweep : BaseAwgTestStep
    {
        #region AWG Property + Cache

        private GenericAwg _awg;

        private AwgDefinition GetDef() => AwgScpiRepository.GetDefinition(Awg?.Model);

        [Display("AWG", Group: "Hardware", Order: 1)]
        public override GenericAwg Awg
        {
            get => _awg;
            set
            {
                _awg = value;
                OnPropertyChanged(nameof(IsMultiChannel));
                _cc = null; // Reset cache

                // Notifier l'interface de rafraîchir les listes et la visibilité
                OnPropertyChanged(nameof(AvailableSweepModes));
                OnPropertyChanged(nameof(AvailableTriggerSources));
                OnPropertyChanged(nameof(IsSweepSpacingSupported));
                OnPropertyChanged(nameof(IsStartFreqSupported));
                OnPropertyChanged(nameof(IsStopFreqSupported));
                OnPropertyChanged(nameof(IsSweepTimeSupported));
                OnPropertyChanged(nameof(IsTrigSourceSupported));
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

        #region Dynamic Lists (XML Driven)

        [Browsable(false)]
        public List<string> AvailableSweepModes =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.SweepSpacings.Select(s => s.Name).ToList() ?? new List<string>();

        [Browsable(false)]
        public List<string> AvailableTriggerSources =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.TriggerSources.Select(s => s.Name).ToList() ?? new List<string>();

        #endregion

        #region Visibility Helpers (Hidden)

        [Browsable(false)] public bool IsSweepSpacingSupported => !string.IsNullOrEmpty(CC?.SweepSpacingCommand);
        [Browsable(false)] public bool IsStartFreqSupported => !string.IsNullOrEmpty(CC?.SweepStartFreqCommand);
        [Browsable(false)] public bool IsStopFreqSupported => !string.IsNullOrEmpty(CC?.SweepStopFreqCommand);
        [Browsable(false)] public bool IsSweepTimeSupported => !string.IsNullOrEmpty(CC?.SweepTimeCommand);
        [Browsable(false)] public bool IsTrigSourceSupported => !string.IsNullOrEmpty(CC?.SweepTrigSourceCommand);

        #endregion

        #region Properties
        [Display("Enable Sweep", "Turn the frequency sweep function ON or OFF.", Group: "Setup", Order: 2)]
        public bool Enable { get; set; } = true;

        [Browsable(false)] public string SweepModeAlias { get; set; } = "";

        [Display("Sweep Spacing", "Select how frequency points are distributed (Linear or Logarithmic).", Group: "Sweep Parameters", Order: 3)]
        [AvailableValues(nameof(AvailableSweepModes))]
        [EnabledIf(nameof(IsSweepSpacingSupported), true, HideIfDisabled = true)]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string SweepMode
        {
            get => AwgScpiRepository.FindItem(GetDef()?.SweepSpacings, SweepModeAlias)?.Name ?? SweepModeAlias;
            set => SweepModeAlias = AwgScpiRepository.ToAlias(GetDef()?.SweepSpacings, i => i.Name, i => i.Alias, value);
        }

        [Display("Start Frequency", "The lower frequency limit where the sweep begins.", Group: "Sweep Parameters", Order: 4)]
        [Unit("Hz")]
        [EnabledIf(nameof(IsStartFreqSupported), true, HideIfDisabled = true)]
        public double StartFrequency { get; set; } = 100.0;

        [Display("Stop Frequency", "The upper frequency limit where the sweep ends.", Group: "Sweep Parameters", Order: 5)]
        [Unit("Hz")]
        [EnabledIf(nameof(IsStopFreqSupported), true, HideIfDisabled = true)]
        public double StopFrequency { get; set; } = 10000.0;

        [Display("Sweep Time", "The duration required to sweep from the Start to the Stop frequency.", Group: "Sweep Parameters", Order: 6)]
        [Unit("s")]
        [EnabledIf(nameof(IsSweepTimeSupported), true, HideIfDisabled = true)]
        public double SweepTime { get; set; } = 1.0;

        [Browsable(false)] public string TriggerSourceAlias { get; set; } = "";

        [Display("Trigger Source", "The signal source that initiates the sweep (Immediate, External, or Bus).", Group: "Sweep Parameters", Order: 7)]
        [AvailableValues(nameof(AvailableTriggerSources))]
        [EnabledIf(nameof(IsTrigSourceSupported), true, HideIfDisabled = true)]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string TriggerSource
        {
            get => AwgScpiRepository.FindItem(GetDef()?.TriggerSources, TriggerSourceAlias)?.Name ?? TriggerSourceAlias;
            set => TriggerSourceAlias = AwgScpiRepository.ToAlias(GetDef()?.TriggerSources, i => i.Name, i => i.Alias, value);
        }


        #endregion

        #region Run

        protected override ChannelScope Scope => ChannelScope.Modulation;

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;
            if (CC == null) throw new Exception($"No definition found for model '{Awg.Model}'.");

            var def = AwgScpiRepository.GetDefinition(Awg.Model);
            var culture = CultureInfo.InvariantCulture;

            // Resolve the aliases (stored in the TapPlan) on this AWG BEFORE sending anything
            if (Enable)
            {
                string missing =
                    (IsSweepSpacingSupported && !string.IsNullOrEmpty(SweepModeAlias) && AwgScpiRepository.FindItem(def.SweepSpacings, SweepModeAlias) == null) ? $"Sweep spacing '{SweepModeAlias}'" :
                    (IsTrigSourceSupported && !string.IsNullOrEmpty(TriggerSourceAlias) && AwgScpiRepository.FindItem(def.TriggerSources, TriggerSourceAlias) == null) ? $"Trigger source '{TriggerSourceAlias}'" :
                    null;
                if (missing != null)
                {
                    Log.Error($"{missing} is not available on {Awg.Model}.");
                    UpgradeVerdict(Verdict.Fail);
                    return;
                }
            }

            // 1. Validation de base (On/Off requis pour le Sweep)
            if (string.IsNullOrEmpty(CC.SweepStatOnCommand) || string.IsNullOrEmpty(CC.SweepStatOffCommand))
            {
                Log.Error("Sweep status commands are not defined in XML.");
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            // 2. Désactivation avant configuration
            Validated(CC.SweepStatOffCommand, CC.SweepStatQuery, CC.SweepStatOff ?? "0");

            if (!Enable)
            {
                Log.Info("Sweep disabled.");
                UpgradeVerdict(Verdict.Pass);
                return;
            }

            // 3. Spacing (Linear/Log) - Recherche dynamique du ScpiValue
            if (IsSweepSpacingSupported && !string.IsNullOrEmpty(SweepModeAlias))
            {
                var modeDef = AwgScpiRepository.FindItem(def.SweepSpacings, SweepModeAlias);
                if (modeDef != null)
                {
                    Validated(CC.SweepSpacingCommand.Replace("{Value}", modeDef.ScpiValue), CC.SweepSpacingQuery, modeDef.ScpiValue);
                }
            }

            // 4. Start Frequency
            if (IsStartFreqSupported)
            {
                string sStr = StartFrequency.ToString("F6", culture);
                Validated(CC.SweepStartFreqCommand.Replace("{Value}", sStr), CC.SweepStartFreqQuery, sStr);
            }

            // 5. Stop Frequency
            if (IsStopFreqSupported)
            {
                string eStr = StopFrequency.ToString("F6", culture);
                Validated(CC.SweepStopFreqCommand.Replace("{Value}", eStr), CC.SweepStopFreqQuery, eStr);
            }

            // 6. Sweep Time
            if (IsSweepTimeSupported)
            {
                string tStr = SweepTime.ToString("F6", culture);
                Validated(CC.SweepTimeCommand.Replace("{Value}", tStr), CC.SweepTimeQuery, tStr);
            }

            // 7. Trigger Source - Recherche dynamique du ScpiValue
            if (IsTrigSourceSupported && !string.IsNullOrEmpty(TriggerSourceAlias))
            {
                var trigDef = AwgScpiRepository.FindItem(def.TriggerSources, TriggerSourceAlias);
                if (trigDef != null)
                {
                    Validated(CC.SweepTrigSourceCommand.Replace("{Value}", trigDef.ScpiValue), CC.SweepTrigSourceQuery, trigDef.ScpiValue);
                }
            }

            // 8. Activation Finale
            if (!Validated(CC.SweepStatOnCommand, CC.SweepStatQuery, CC.SweepStatOn ?? "1"))
            {
                Log.Error("Failed to enable Sweep.");
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            Log.Info("Sweep successfully configured.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}