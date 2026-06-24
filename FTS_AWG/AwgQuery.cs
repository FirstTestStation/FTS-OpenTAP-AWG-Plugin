using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;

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
        public GenericAwg Awg { get; set; }

        [Display("Predefined Query", Group: "Command", Order: 2.1,
            Description: "Select a predefined query from the instrument XML definition. Auto-fills the SCPI Query field.")]
        [AvailableValues(nameof(AvailableQueries))]
        public string SelectedQuery
        {
            get => _selectedQuery;
            set { _selectedQuery = value; SyncQueryFromSelection(); }
        }
        private string _selectedQuery = "";

        [Display("SCPI Query", Group: "Command", Order: 2.2,
            Description: "The SCPI query to send. Auto-filled from predefined selection, or enter a custom query.")]
        public string ScpiQuery { get; set; } = "";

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
                var list    = new List<string> { "" };
                var queries = AwgScpiRepository.GetDefinition(Awg?.Model)?.Queries;
                if (queries != null)
                    list.AddRange(queries.Select(q => $"{q.Scpi} — {q.Description}"));
                return list;
            }
        }
        #endregion

        #region Run
        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");

            if (string.IsNullOrWhiteSpace(ScpiQuery))
            {
                Log.Warning("No query specified — step skipped.");
                return;
            }

            string raw = Awg.ExecuteCommand(ScpiQuery, expectQuery: true) ?? "";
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

                PublishString(ScpiQuery, Response, Expected, "numcmp", verdict);
            }
            else
            {
                UpgradeVerdict(Verdict.Pass);
            }
        }
        #endregion

        #region Private helpers
    

        private string ExtractFirstField(string input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return input;

            // Split only once (important for messages containing commas)
            var parts = input.Split(new[] { ',' }, 2);

            return parts[0].Trim();
        }

        #endregion

        #region Private helpers
        private void SyncQueryFromSelection()
        {
            if (string.IsNullOrWhiteSpace(SelectedQuery)) return;
            var def = AwgScpiRepository.GetDefinition(Awg?.Model);
            if (def?.Queries == null) return;

            string scpi  = SelectedQuery.Contains(" — ")
                ? SelectedQuery.Split(new[] { " — " }, StringSplitOptions.None)[0].Trim()
                : SelectedQuery.Trim();

            var match = def.Queries.FirstOrDefault(q => q.Scpi == scpi);
            if (match != null) ScpiQuery = match.Scpi;
        }
        #endregion
    }
}
