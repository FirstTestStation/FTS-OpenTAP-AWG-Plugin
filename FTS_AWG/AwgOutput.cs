using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;
using System.Globalization;

namespace FTS_AWG
{
    [Display("AWG Output", Groups: new[] { "FTS_AWG", "Basic" },
        Description: "Configure AWG output settings. Properties are context-aware and only appear if defined in the instrument XML.")]
    public class AwgOutput : BaseAwgTestStep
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
                _cc = null; // Clear cache to force reload of definition
                OnPropertyChanged(nameof(IsOutputStateSupported));
                OnPropertyChanged(nameof(IsLoadSupported));
                OnPropertyChanged(nameof(IsSyncSupported));
                OnPropertyChanged(nameof(AvailableLoadOptions));
            }
        }

        private AwgCommonCommands _cc;
        private AwgCommonCommands CC => _cc ??= AwgScpiRepository.GetDefinition(Awg?.Model)?.CommonCommands;

        #endregion

        #region Visibility Helpers

        [Browsable(false)] public bool IsOutputStateSupported => !string.IsNullOrEmpty(CC?.OutputOnCommand);
        [Browsable(false)] public bool IsLoadSupported => !string.IsNullOrEmpty(CC?.OutputLoadCommand);
        [Browsable(false)] public bool IsSyncSupported => !string.IsNullOrEmpty(CC?.SyncOnCommand);
        [Browsable(false)] public bool IsLoadNoChange => string.IsNullOrEmpty(LoadAlias) || LoadAlias.Equals("NoChange", StringComparison.OrdinalIgnoreCase);

        #endregion

        #region Output Properties


        [Display("Output State", "Enable or Disable the main output channel.", Group: "Output Control", Order: 2)]
        [EnabledIf(nameof(IsOutputStateSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableOutputStates))]
        public string OutputState { get; set; } = "No Change";

        // Stored in the TapPlan: "NoChange" or the alias of the load (e.g. "50Ohm", "HighZ")
        [Browsable(false)] public string LoadAlias { get; set; } = "NoChange";

        // Shown in the editor: "No Change" or the label of the load on the selected AWG
        [Display("Load Impedance", "Set the output termination (e.g., 50Ω, High-Z).", Group: "Output Control", Order: 3)]
        [EnabledIf(nameof(IsLoadSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableLoadOptions))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string LoadName
        {
            get => IsLoadNoChange
                ? "No Change"
                : AwgScpiRepository.FindItem(GetDef()?.OutputLoad, LoadAlias)?.Name ?? LoadAlias;
            set => LoadAlias = string.IsNullOrEmpty(value) || value.Equals("No Change", StringComparison.OrdinalIgnoreCase)
                ? "NoChange"
                : AwgScpiRepository.ToAlias(GetDef()?.OutputLoad, i => i.Name, i => i.Alias, value);
        }

        [Display("Sync Output", "Control the TTL sync/trigger output state.", Group: "Sync Settings", Order: 4)]
        [EnabledIf(nameof(IsSyncSupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableSyncStates))]
        public string SyncState { get; set; } = "No Change";

        #endregion

        #region Dynamic Lists for Dropdowns

        [Browsable(false)]
        public List<string> AvailableOutputStates => new List<string> { "No Change", "Enable", "Disable" };

        [Browsable(false)]
        public List<string> AvailableSyncStates => new List<string> { "No Change", "Enable", "Disable" };

        [Browsable(false)]
        public List<string> AvailableLoadOptions =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.OutputLoad.Select(l => l.Name).Prepend("No Change").ToList()
            ?? new List<string> { "No Change" };

        #endregion

        #region Run Logic

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;
            var def = AwgScpiRepository.GetDefinition(Awg.Model) ?? throw new Exception("Definition not found.");

            // Resolve the load alias on this AWG BEFORE sending anything
            if (IsLoadSupported && !IsLoadNoChange && AwgScpiRepository.FindItem(def.OutputLoad, LoadAlias) == null)
            {
                Log.Error($"Output load '{LoadAlias}' is not available on {Awg.Model}.");
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            bool actionTaken = false;

            // 1. Handle Output Enable/Disable
            if (IsOutputStateSupported && !OutputState.Equals("No Change", StringComparison.OrdinalIgnoreCase))
            {
                actionTaken = true;
                bool isEnabling = OutputState.Equals("Enable", StringComparison.OrdinalIgnoreCase);
                string cmd = isEnabling ? CC.OutputOnCommand : CC.OutputOffCommand;
                string expected = isEnabling ? (CC.OutputOn ?? "1") : (CC.OutputOff ?? "0");

                Log.Info($"Main Output → {OutputState}");
                Validated(cmd, CC.OutputQuery, expected);
                Awg.OutputEnabled = isEnabling;
            }

            // 2. Handle Load Impedance
            if (IsLoadSupported && !IsLoadNoChange)
            {
                actionTaken = true;
                var loadItem = AwgScpiRepository.FindItem(def.OutputLoad, LoadAlias);
                if (loadItem != null)
                {
                    Log.Info($"Output Load → {LoadName}");
                    Validated(CC.OutputLoadCommand.Replace("{Value}", loadItem.ScpiValue),
                                             CC.OutputLoadQuery,
                                             loadItem.ScpiValue);
                }
            }

            // 3. Handle Sync Output
            if (IsSyncSupported && !SyncState.Equals("No Change", StringComparison.OrdinalIgnoreCase))
            {
                actionTaken = true;
                bool isEnabling = SyncState.Equals("Enable", StringComparison.OrdinalIgnoreCase);
                string cmd = isEnabling ? CC.SyncOnCommand : CC.SyncOffCommand;
                string expected = isEnabling ? (CC.SyncOnResponse ?? "1") : (CC.SyncOffResponse ?? "0");

                Log.Info($"Sync Output → {SyncState}");
                Validated(cmd, CC.SyncQuery, expected);
            }

            if (!actionTaken)
                Log.Warning("No action specified - all settings set to 'No Change'.");

            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}