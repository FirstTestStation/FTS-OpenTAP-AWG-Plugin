using OpenTap;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System;

namespace FTS_AWG
{
    public abstract class BaseAwgTestStep : TestStep
    {
        #region Channel support

        /// <summary>The AWG used by the step (each step declares it with its own display attributes).</summary>
        public abstract GenericAwg Awg { get; set; }

        /// <summary>Which channel count limits the Channel property for this step.</summary>
        protected enum ChannelScope
        {
            None,        // global to the instrument (e.g. ARB edit memory): Channel not used
            Output,      // limited by ChannelCount
            Modulation   // AM/FM/FSK/Sweep/Burst: limited by ModChannelCount
        }

        protected virtual ChannelScope Scope => ChannelScope.Output;

        [Display("Channel", "Output channel of the AWG. Replaces {Channel} in the SCPI of the XML. Shown only if the AWG has several channels.",
            Group: "Hardware", Order: 1.1)]
        [EnabledIf(nameof(IsMultiChannel), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailableChannels))]
        public int Channel { get; set; } = 1;

        [Browsable(false)]
        public IEnumerable<int> AvailableChannels => Enumerable.Range(1, Math.Max(1, MaxChannel));

        [Browsable(false)]
        public int MaxChannel
        {
            get
            {
                var awg = Awg;
                if (awg == null || Scope == ChannelScope.None) return 1;
                return Scope == ChannelScope.Modulation ? awg.GetModChannelCount() : awg.GetChannelCount();
            }
        }

        [Browsable(false)]
        public bool IsMultiChannel => MaxChannel > 1;

        protected BaseAwgTestStep()
        {
            Rules.Add(() => Channel >= 1 && Channel <= MaxChannel, "Channel is out of range for the selected AWG.", nameof(Channel));
        }

        /// <summary>Fails the step when the channel does not exist on the AWG (e.g. TapPlan moved to a single-channel model).</summary>
        protected bool CheckChannel()
        {
            if (Awg == null) return true;
            if (Channel >= 1 && Channel <= MaxChannel) return true;
            Log.Error($"Channel {Channel} is not available on {Awg.Model} for this step (valid: 1 to {MaxChannel}).");
            UpgradeVerdict(Verdict.Fail);
            return false;
        }

        protected bool Validated(string setCommand, string validateQuery, string expectedValue)
        {
            bool ok = Awg.ScpiCommandValidated(setCommand, validateQuery, expectedValue, Channel);

            // Escalate the step verdict on any validation failure
            if (!ok)
                UpgradeVerdict(Verdict.Fail);

            return ok;
        }


        protected string Exec(string command, bool expectQuery = false) =>
            Awg.ExecuteCommand(command, expectQuery, Channel);

        protected string WithChannel(string template) => GenericAwg.ApplyChannel(template, Channel);

        #endregion

        private string GetMeta(string key)
        {
            var p = PlanRun?.Parameters.FirstOrDefault(x => x.Name == key);
            return p?.Value?.ToString() ?? "";
        }

        private void PublishResult(string param, IConvertible value, IConvertible low, IConvertible high,
                                   string unit, Verdict verdict)
        {
            // Channel 1 keeps the plain parameter name (results identical on every AWG); other channels are suffixed
            if (Scope != ChannelScope.None && Channel > 1) param = $"{param} CH{Channel}";

            var columns = new List<string>();
            var values  = new List<IConvertible>();

            // Metadata — only included when populated by SetupResultFile
            AddMeta("SerialNumber",   columns, values);
            AddMeta("ProductName",    columns, values);
            AddMeta("ProductNumber",  columns, values);
            AddMeta("FixtureName",    columns, values);
            AddMeta("FixtureNumber",  columns, values);
            AddMeta("FixtureSerial",  columns, values);
            AddMeta("ID",             columns, values);

            // Result columns — always present
            columns.AddRange(new[] { "StepName", "Parameter", "Value", "LowerLimit", "UpperLimit", "Units", "Status" });
            values.AddRange(new IConvertible[] { Name, param, value, low, high, unit ?? "", verdict.ToString() });

            Results.Publish("TestResults", columns, values.ToArray());
        }

        private void AddMeta(string key, List<string> columns, List<IConvertible> values)
        {
            string v = GetMeta(key);
            if (string.IsNullOrEmpty(v)) return;
            columns.Add(key);
            values.Add(v);
        }

        protected void PublishDouble(string param, double value, double low, double high,
                                     string unit, Verdict verdict)
        {
            Log.Info($"[{Name}] {param} = {value} ({unit}) | Limits [{low}, {high}] | {verdict}");
            PublishResult(param, value, low, high, unit, verdict);
        }

        protected void PublishString(string param, string actual, string expected,
                                     string unit, Verdict verdict)
        {
            Log.Info($"[{Name}] {param} = '{actual}' | Expected '{expected}' | {verdict}");
            PublishResult(param, actual, expected, expected, unit, verdict);
        }
    }
}
