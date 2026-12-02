using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace FTS_AWG
{
    [Display("AWG Command", Groups: new[] { "FTS_AWG", "Basic" },
        Description: "Sends a SCPI command to the AWG. Select from a predefined list (stored as an AWG-independent alias in the TapPlan), " +
                     "enter a custom command, or use a parameterized command with value placeholders.")]
    public class AwgCmd : BaseAwgTestStep
    {
        #region Properties

        [Display("AWG", Group: "Resources", Order: 1,
            Description: "Reference to the Basic AWG instrument to communicate with.")]
        public override GenericAwg Awg { get; set; }

        private AwgDefinition GetDef() => AwgScpiRepository.GetDefinition(Awg?.Model);

        // ── Stored in the TapPlan: AWG-independent ALIASES (hidden) ─────────────
        [Browsable(false)] public string CommandAlias { get; set; } = "";
        [Browsable(false)] public string ParamCommandAlias { get; set; } = "";
        [Browsable(false)] public string QueryAlias { get; set; } = "";

        // ── Fixed command ─────────────────────────────────────────────────────

        [Display("Command", Group: "Command", Order: 2.1,
            Description: "Select a predefined command of the selected AWG. Only its alias is saved in the TapPlan.")]
        [AvailableValues(nameof(AvailableCommands))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string SelectedCommand
        {
            get
            {
                var c = AwgScpiRepository.FindCommand(GetDef(), CommandAlias);
                return c != null ? AwgScpiRepository.CommandLabel(c) : CommandAlias;
            }
            set => CommandAlias = AwgScpiRepository.ToAlias(GetDef()?.Commands, AwgScpiRepository.CommandLabel, c => c.Alias, value);
        }

        [Display("Custom SCPI Command", Group: "Command", Order: 2.2,
            Description: "Raw SCPI sent as-is (NOT portable between AWGs). Used only when no predefined command is selected.")]
        [EnabledIf(nameof(NoAliasSelected), true)]
        public string ScpiCommand { get; set; } = "";

        [Display("Actual SCPI", Group: "Command", Order: 2.3,
            Description: "SCPI that will really be sent to the selected AWG (read-only).")]
        [Browsable(true)]
        [XmlIgnore]
        public string ActualScpi
        {
            get
            {
                if (Awg == null) return "";
                return ResolveCommand(out string cmd, out string error) ? WithChannel(cmd) : error;
            }
        }

        // ── Parameterized command ─────────────────────────────────────────────

        [Display("Command w/ Parameter", Group: "Command w/ Parameter", Order: 3.1,
            Description: "Select a parameterized command — value field(s) will appear below.")]
        [AvailableValues(nameof(AvailableParamCommands))]
        [Browsable(true)]
        [XmlIgnore]
        public string SelectedParamCommand
        {
            get
            {
                var c = AwgScpiRepository.FindParamCommand(GetDef(), ParamCommandAlias);
                return c != null ? AwgScpiRepository.ParamCommandLabel(c) : ParamCommandAlias;
            }
            set => ParamCommandAlias = AwgScpiRepository.ToAlias(GetDef()?.CommandsWithParam, AwgScpiRepository.ParamCommandLabel, c => c.Alias, value);
        }

        // Read-only: resolved from the AWG definition, never stored in the TapPlan
        [Display("SCPI Template", Group: "Command w/ Parameter", Order: 3.2,
            Description: "SCPI template of the selected AWG (read-only). Placeholders are replaced by the values below.")]
        [Browsable(true)]
        [XmlIgnore]
        public string ScpiParamTemplate =>
            AwgScpiRepository.FindParamCommand(GetDef(), ParamCommandAlias)?.Scpi ?? "";

        [EnabledIf(nameof(HasParamCommand), true, HideIfDisabled = true)]
        [Display("Parameter Value", Group: "Command w/ Parameter", Order: 3.3,
            Description: "Value substituted into the {Value} or {Value1} placeholder.")]
        public string ParameterValue { get; set; } = "";

        [EnabledIf(nameof(HasTwoParams), true, HideIfDisabled = true)]
        [Display("Parameter Value 2", Group: "Command w/ Parameter", Order: 3.4,
            Description: "Value substituted into the {Value2} placeholder (only for two-parameter commands).")]
        public string ParameterValue2 { get; set; } = "";

        // ── Validation ────────────────────────────────────────────────────────

        [Display("Validate?", Group: "Validation", Order: 4.1,
            Description: "Send a query after the command to verify the instrument accepted it.")]
        public bool Validate { get; set; } = false;

        [EnabledIf(nameof(Validate), true)]
        [Display("Predefined Query", Group: "Validation", Order: 4.2,
            Description: "Select a predefined query of the selected AWG. Only its alias is saved in the TapPlan.")]
        [AvailableValues(nameof(AvailableQueries))]
        [Browsable(true)]
        [XmlIgnore]
        public string SelectedQuery
        {
            get
            {
                var q = AwgScpiRepository.FindQuery(GetDef(), QueryAlias);
                return q != null ? AwgScpiRepository.QueryLabel(q) : QueryAlias;
            }
            set => QueryAlias = AwgScpiRepository.ToAlias(GetDef()?.Queries, AwgScpiRepository.QueryLabel, q => q.Alias, value);
        }

        [EnabledIf(nameof(CanEditCustomQuery), true)]
        [Display("Custom Validation Query", Group: "Validation", Order: 4.3,
            Description: "Raw SCPI query (NOT portable between AWGs). Used only when no predefined query is selected.")]
        public string ValidationQuery { get; set; } = "";

        [EnabledIf(nameof(Validate), true)]
        [Display("Expected Response", Group: "Validation", Order: 4.4,
            Description: "Expected string returned by the validation query. Step verdict set to Pass or Fail.")]
        public string ExpectedResponse { get; set; } = "";

        #endregion

        #region Available value lists (labels of the selected AWG)
        [Browsable(false)]
        public IEnumerable<string> AvailableCommands
        {
            get
            {
                var list = new List<string> { "" };
                var cmds = GetDef()?.Commands;
                if (cmds != null) list.AddRange(cmds.Select(AwgScpiRepository.CommandLabel));
                return list.Distinct();
            }
        }

        [Browsable(false)]
        public IEnumerable<string> AvailableParamCommands
        {
            get
            {
                var list = new List<string> { "" };
                var cmds = GetDef()?.CommandsWithParam;
                if (cmds != null) list.AddRange(cmds.Select(AwgScpiRepository.ParamCommandLabel));
                return list.Distinct();
            }
        }

        [Browsable(false)]
        public IEnumerable<string> AvailableQueries
        {
            get
            {
                var list = new List<string> { "" };
                var queries = GetDef()?.Queries;
                if (queries != null) list.AddRange(queries.Select(AwgScpiRepository.QueryLabel));
                return list.Distinct();
            }
        }

        [Browsable(false)] public bool NoAliasSelected =>
            string.IsNullOrWhiteSpace(CommandAlias) && string.IsNullOrWhiteSpace(ParamCommandAlias);
        [Browsable(false)] public bool CanEditCustomQuery => Validate && string.IsNullOrWhiteSpace(QueryAlias);
        [Browsable(false)] public bool HasParamCommand => !string.IsNullOrWhiteSpace(ScpiParamTemplate);
        [Browsable(false)] public bool HasTwoParams => HasParamCommand && ScpiParamTemplate.Contains("{Value2}");
        #endregion

        #region Run
        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;

            // Resolve everything BEFORE sending, so an incompatible TapPlan sends nothing.
            if (!ResolveCommand(out string commandToSend, out string error))
            {
                Log.Error(error);
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            string validationQuery = "";
            if (Validate && !ResolveQuery(out validationQuery, out error))
            {
                Log.Error(error);
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            // 1. Send the command if one is provided
            if (!string.IsNullOrWhiteSpace(commandToSend))
            {
                Log.Info($"Sending: {WithChannel(commandToSend)}");
                Exec(commandToSend, expectQuery: false);
            }
            else if (!Validate)
            {
                // If no command AND no validation, there's nothing to do
                Log.Warning("No command specified and Validation is disabled — step skipped.");
                return;
            }

            // 2. Perform Validation
            if (Validate)
            {
                if (string.IsNullOrWhiteSpace(validationQuery))
                {
                    Log.Error("Validation enabled but no Validation Query specified.");
                    UpgradeVerdict(Verdict.Error);
                    return;
                }

                string actual = (Exec(validationQuery, expectQuery: true) ?? "").Trim();

                // Use the tolerance from the XML repository
                double tolerance = AwgScpiRepository.GetDefinition(Awg.Model)?.CommonCommands.ValidationTolerance ?? 0.001;

                bool isMatch = ScpiHelper.ValuesMatch(ExpectedResponse, actual, tolerance);
                Verdict verdict = isMatch ? Verdict.Pass : Verdict.Fail;
                UpgradeVerdict(verdict);

                if (isMatch)
                    Log.Info($"VERDICT PASS: '{validationQuery}' returned '{actual}' (Matches: '{ExpectedResponse}')");
                else
                    Log.Error($"VERDICT FAIL: '{validationQuery}' returned '{actual}', expected '{ExpectedResponse}'");

                // Alias in the result file so results are identical whatever the AWG
                string resultName = !string.IsNullOrWhiteSpace(ParamCommandAlias) ? ParamCommandAlias
                                  : !string.IsNullOrWhiteSpace(CommandAlias) ? CommandAlias
                                  : string.IsNullOrWhiteSpace(commandToSend) ? "QueryOnly" : commandToSend;
                PublishString(resultName, actual, ExpectedResponse, "ValueCheck", verdict);
            }
            else
            {
                // If we sent a command and didn't need to validate, it's a pass
                UpgradeVerdict(Verdict.Pass);
            }
        }
        #endregion

        #region Private helpers

        // Parameterized alias > fixed alias > custom SCPI
        private bool ResolveCommand(out string command, out string error)
        {
            command = ""; error = null;
            var def = GetDef();

            if (!string.IsNullOrWhiteSpace(ParamCommandAlias))
            {
                var pc = AwgScpiRepository.FindParamCommand(def, ParamCommandAlias);
                if (pc == null)
                {
                    error = $"Command alias '{ParamCommandAlias}' is not available on {Awg?.Model}.";
                    return false;
                }
                command = pc.Scpi
                    .Replace("{Value1}", ParameterValue?.Trim() ?? "")
                    .Replace("{Value2}", ParameterValue2?.Trim() ?? "")
                    .Replace("{Value}", ParameterValue?.Trim() ?? "")
                    .Trim();
                return true;
            }

            if (!string.IsNullOrWhiteSpace(CommandAlias))
            {
                var c = AwgScpiRepository.FindCommand(def, CommandAlias);
                if (c == null)
                {
                    error = $"Command alias '{CommandAlias}' is not available on {Awg?.Model}.";
                    return false;
                }
                command = c.Scpi?.Trim() ?? "";
                return true;
            }

            command = ScpiCommand?.Trim() ?? "";
            return true;
        }

        // Query alias > custom query
        private bool ResolveQuery(out string query, out string error)
        {
            query = ValidationQuery?.Trim() ?? ""; error = null;
            if (string.IsNullOrWhiteSpace(QueryAlias)) return true;

            var q = AwgScpiRepository.FindQuery(GetDef(), QueryAlias);
            if (q == null)
            {
                error = $"Query alias '{QueryAlias}' is not available on {Awg?.Model}.";
                return false;
            }
            query = q.Scpi?.Trim() ?? "";
            return true;
        }
        #endregion
    }
}
