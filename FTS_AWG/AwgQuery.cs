using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace FTS_AWG
{
    [Display("AWG Query", Groups: new[] { "FTS_AWG", "Basic" },
        Description: "Sends a SCPI query to the AWG and returns the response. " +
                     "Optionally validates the response contains an expected substring and publishes the result.")]
    public class AwgQry : BaseAwgTestStep
    {
        #region Properties

        [Display("AWG", Group: "Resources", Order: 1,
            Description: "Reference to the Basic AWG instrument to query.")]
        public override GenericAwg Awg { get; set; }

        private AwgDefinition GetDef() => AwgScpiRepository.GetDefinition(Awg?.Model);

        // Stored in the TapPlan: AWG-independent alias (hidden)
        [Browsable(false)]
        public string QueryAlias { get; set; } = "";

        [Display("Predefined Query", Group: "Command", Order: 2.1,
            Description: "Select a predefined query of the selected AWG. Only its alias is saved in the TapPlan.")]
        [AvailableValues(nameof(AvailableQueries))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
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

        [Display("Custom SCPI Query", Group: "Command", Order: 2.2,
            Description: "Raw SCPI query (NOT portable between AWGs). Used only when no predefined query is selected.")]
        [EnabledIf(nameof(NoAliasSelected), true)]
        public string ScpiQuery { get; set; } = "";

        [Display("Actual SCPI", Group: "Command", Order: 2.3,
            Description: "SCPI that will really be sent to the selected AWG (read-only).")]
        [Browsable(true)]
        [XmlIgnore]
        public string ActualScpi
        {
            get
            {
                if (Awg == null) return "";
                return ResolveQuery(out string query, out string error) ? WithChannel(query) : error;
            }
        }

        [Display("Check Response?", Group: "Verdict Logic", Order: 3.1,
            Description: "Enable to compare the response against an expected substring and set the step verdict.")]
        public bool CheckResponse { get; set; } = false;

        [EnabledIf(nameof(CheckResponse), true)]
        [Display("Expected Substring", Group: "Verdict Logic", Order: 3.2,
            Description: "Validation passes if this string is found anywhere in the response.")]
        public string Expected { get; set; } = "";

        [Output]
        [Display("Response Output", Group: "Output", Order: 4.1,
            Description: "The raw string returned by the AWG, available for use in subsequent steps.")]
        public string Response { get; private set; } = "";

        #endregion

        #region Available values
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

        [Browsable(false)]
        public bool NoAliasSelected => string.IsNullOrWhiteSpace(QueryAlias);
        #endregion

        #region Run
        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;

            // Resolve alias -> SCPI of the AWG currently assigned
            if (!ResolveQuery(out string scpiQuery, out string error))
            {
                Log.Error(error);
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            if (string.IsNullOrWhiteSpace(scpiQuery))
            {
                Log.Warning("No query specified — step skipped.");
                return;
            }

            string raw = Exec(scpiQuery, expectQuery: true) ?? "";
            Response = raw.Trim();
            Log.Info($"AWG Response: '{Response}'");

            if (CheckResponse)
            {
                double tolerance = AwgScpiRepository.GetDefinition(Awg?.Model)?.CommonCommands.ValidationTolerance ?? 0.001;
                bool isMatch = ScpiHelper.ValuesMatch(Expected, Response, tolerance);

                Verdict verdict = isMatch ? Verdict.Pass : Verdict.Fail;
                UpgradeVerdict(verdict);

                if (isMatch)
                    Log.Info($"VERDICT PASS: '{Response}' matches expected value '{Expected}'");
                else
                    Log.Error($"VERDICT FAIL: Comparison failed — Expected: '{Expected}' | Received: '{Response}'");

                // Alias in the result file so results are identical whatever the AWG
                PublishString(string.IsNullOrWhiteSpace(QueryAlias) ? scpiQuery : QueryAlias, Response, Expected, "numcmp", verdict);
            }
            else
            {
                UpgradeVerdict(Verdict.Pass);
            }
        }
        #endregion

        #region Private helpers

        // Alias > custom query
        private bool ResolveQuery(out string query, out string error)
        {
            query = ScpiQuery?.Trim() ?? ""; error = null;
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
