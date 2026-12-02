using OpenTap;
using System;
using System.Globalization;

namespace FTS_AWG
{
    [Display("AWG Measure", Groups: new[] { "FTS_AWG", "Basic" },
        Description: "Reads back the configured AWG parameter (Frequency, Amplitude, or DC Offset) " +
                     "and validates the value against Low/High limits. Result is published.")]
    public class AwgMeasure : BaseAwgTestStep
    {
        public enum MeasureTarget { Frequency, Amplitude, Offset }

        #region Properties

        [Display("AWG", Group: "Hardware", Order: 1,
            Description: "Reference to the Basic AWG instrument to read from.")]
        public override GenericAwg Awg { get; set; }

        [Display("Measure", Group: "Hardware", Order: 2,
            Description: "Select which parameter to read back from the instrument.")]
        public MeasureTarget Target { get; set; } = MeasureTarget.Frequency;

        [Display("Low Limit", Group: "Limits", Order: 10,
            Description: "Minimum acceptable value. Step verdict is Fail if the reading is below this value.")]
        public double LowLimit { get; set; } = 0.0;

        [Display("High Limit", Group: "Limits", Order: 11,
            Description: "Maximum acceptable value. Step verdict is Fail if the reading is above this value.")]
        public double HighLimit { get; set; } = 100000.0;

        [Output]
        [Display("Measured Value", Group: "Output", Order: 20,
            Description: "Numeric value returned by the instrument query.")]
        public double MeasuredValue { get; private set; }

        [Output]
        [Display("Measured Unit", Group: "Output", Order: 21,
            Description: "Engineering unit of the measured value (Hz, V).")]
        public string MeasuredUnit { get; private set; } = "";

        #endregion

        #region Run
        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;

            var def = AwgScpiRepository.GetDefinition(Awg.Model)
                ?? throw new Exception($"No definition found for model '{Awg.Model}'.");

            var cc = def.CommonCommands;

            string query;
            string unit;

            switch (Target)
            {
                case MeasureTarget.Frequency:
                    query = cc.FrequencyQuery;
                    unit  = "Hz";
                    break;
                case MeasureTarget.Amplitude:
                    query = cc.AmplitudeQuery;
                    unit  = "Vpp";
                    break;
                case MeasureTarget.Offset:
                    query = cc.OffsetQuery;
                    unit  = "V";
                    break;
                default:
                    throw new InvalidOperationException($"Unhandled target: {Target}");
            }

            if (string.IsNullOrEmpty(query))
            {
                Log.Error($"{Target} query not defined for model '{Awg.Model}'.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            string raw = Exec(query, expectQuery: true);

            if (string.IsNullOrWhiteSpace(raw))
            {
                Log.Error("AWG returned an empty response.");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            if (!double.TryParse(raw.Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out double val))
            {
                Log.Error($"Could not parse numeric value from: '{raw}'");
                UpgradeVerdict(Verdict.Error);
                return;
            }

            MeasuredValue = val;
            MeasuredUnit  = unit;

            bool    isPass  = val >= LowLimit && val <= HighLimit;
            Verdict verdict = isPass ? Verdict.Pass : Verdict.Fail;
            UpgradeVerdict(verdict);

            PublishDouble(Target.ToString(), MeasuredValue, LowLimit, HighLimit, MeasuredUnit, verdict);
        }
        #endregion
    }
}
