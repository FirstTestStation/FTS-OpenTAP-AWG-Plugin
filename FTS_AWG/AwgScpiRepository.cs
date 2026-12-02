using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Linq;

namespace FTS_AWG
{
    public static class AwgScpiRepository
    {
        private static readonly Dictionary<string, AwgDefinition> _cache =
            new Dictionary<string, AwgDefinition>(StringComparer.OrdinalIgnoreCase);

        public static void Initialize(string folderPath)
        {
            if (!Directory.Exists(folderPath)) return;

            _cache.Clear();
            foreach (var file in Directory.GetFiles(folderPath, "*.xml"))
            {
                try
                {
                    foreach (var node in XDocument.Load(file).Descendants("Awg"))
                    {
                        var def = ParseAwgNode(node);
                        if (def != null && !string.IsNullOrEmpty(def.Model))
                            _cache[def.Model] = def;
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"[AwgRepo] Failed to load {file}: {ex.Message}");
                }
            }
        }

        // Alias = standard name stored in the TapPlan. Falls back to Name when the attribute is absent
        // (so XML files without aliases keep working).
        private static string AliasOf(XElement e) =>
            e.Attribute("Alias")?.Value ?? e.Attribute("Name")?.Value;

        private static List<AwgXmlItem> ParseItems(XElement node, string section, string element) =>
            node.Element(section)?.Elements(element)
                .Select(e => new AwgXmlItem
                {
                    Name = e.Attribute("Name")?.Value,
                    Alias = AliasOf(e),
                    ScpiValue = e.Attribute("ScpiValue")?.Value,
                    Description = e.Attribute("Description")?.Value
                }).ToList() ?? new List<AwgXmlItem>();

        private static AwgDefinition ParseAwgNode(XElement node)
        {
            var def = new AwgDefinition
            {
                Model = node.Attribute("Model")?.Value
            };

            // Communication settings
            var comm = node.Element("CommunicationSettings");
            if (comm != null)
            {
                def.CommSettings.SuccessPrompt = comm.Element("SuccessPrompt")?.Value;
                def.CommSettings.CommandErrorPrompt = comm.Element("CommandErrorPrompt")?.Value;
                def.CommSettings.ExecutionErrorPrompt = comm.Element("ExecutionErrorPrompt")?.Value;
                def.CommSettings.UseOpcSync = comm.Element("UseOpcSync") != null && bool.TryParse(comm.Element("UseOpcSync")?.Value, out bool opc) ? opc : false;
            }

            // Common commands
            var cc = node.Element("CommonCommands");
            if (cc != null)
            {
                // Channels
                def.CommonCommands.ChannelCount = int.TryParse(cc.Element("ChannelCount")?.Value, out int chCount) && chCount > 0 ? chCount : 1;
                def.CommonCommands.ModChannelCount = int.TryParse(cc.Element("ModChannelCount")?.Value, out int modCh) && modCh > 0 ? modCh : 0;

                // Output ON/OFF
                def.CommonCommands.OutputOnCommand = cc.Element("OutputOnCommand")?.Value;
                def.CommonCommands.OutputOffCommand = cc.Element("OutputOffCommand")?.Value;
                def.CommonCommands.OutputQuery = cc.Element("OutputQuery")?.Value;
                def.CommonCommands.OutputOn = cc.Element("OutputOn")?.Value;
                def.CommonCommands.OutputOff = cc.Element("OutputOff")?.Value;

                // Output Load
                def.CommonCommands.OutputLoadCommand = cc.Element("OutputLoadCommand")?.Value;
                def.CommonCommands.OutputLoadQuery = cc.Element("OutputLoadQuery")?.Value;

                // Sync Output
                def.CommonCommands.SyncOnCommand = cc.Element("SyncOnCommand")?.Value;
                def.CommonCommands.SyncOffCommand = cc.Element("SyncOffCommand")?.Value;
                def.CommonCommands.SyncQuery = cc.Element("SyncQuery")?.Value;
                def.CommonCommands.SyncOnResponse = cc.Element("SyncOnResponse")?.Value;
                def.CommonCommands.SyncOffResponse = cc.Element("SyncOffResponse")?.Value;

                // Function
                def.CommonCommands.FunctionCommand = cc.Element("FunctionCommand")?.Value;
                def.CommonCommands.FunctionQuery = cc.Element("FunctionQuery")?.Value;

                // Frequency
                def.CommonCommands.FrequencyCommand = cc.Element("FrequencyCommand")?.Value;
                def.CommonCommands.FrequencyQuery = cc.Element("FrequencyQuery")?.Value;

                // Amplitude
                def.CommonCommands.AmplitudeCommand = cc.Element("AmplitudeCommand")?.Value;
                def.CommonCommands.AmplitudeQuery = cc.Element("AmplitudeQuery")?.Value;

                // Offset
                def.CommonCommands.OffsetCommand = cc.Element("OffsetCommand")?.Value;
                def.CommonCommands.OffsetQuery = cc.Element("OffsetQuery")?.Value;

                // Remote/Local
                def.CommonCommands.RemoteCommand = cc.Element("RemoteCommand")?.Value;
                def.CommonCommands.LocalCommand = cc.Element("LocalCommand")?.Value;



                // ARB Waveform Control
                def.CommonCommands.ArbSelectCommand = cc.Element("ArbSelectCommand")?.Value;
                def.CommonCommands.ArbActivateCommand = cc.Element("ArbActivateCommand")?.Value;
                def.CommonCommands.ArbQuery = cc.Element("ArbQuery")?.Value;

                // ARB Load / Upload
                def.CommonCommands.ArbDataCommand = cc.Element("ArbDataCommand")?.Value;
                def.CommonCommands.ArbCopyCommand = cc.Element("ArbCopyCommand")?.Value;
                def.CommonCommands.ArbCatalogQuery = cc.Element("ArbCatalogQuery")?.Value;
                def.CommonCommands.ArbDeleteCommand = cc.Element("ArbDeleteCommand")?.Value;
                def.CommonCommands.ArbFreeQuery = cc.Element("ArbFreeQuery")?.Value;

                // ARB DAC Constraints
                def.CommonCommands.ArbMinPoints = int.TryParse(
                    cc.Element("ArbMinPoints")?.Value, out int minPts) ? minPts : 8;

                def.CommonCommands.ArbMaxPoints = int.TryParse(
                    cc.Element("ArbMaxPoints")?.Value, out int maxPts) ? maxPts : 16384;

                def.CommonCommands.ArbDacBits = int.TryParse(
                    cc.Element("ArbDacBits")?.Value, out int bits) ? bits : 12;

                def.CommonCommands.ArbDacMin = int.TryParse(
                    cc.Element("ArbDacMin")?.Value, out int dacMin) ? dacMin : -2047;

                def.CommonCommands.ArbDacMax = int.TryParse(
                    cc.Element("ArbDacMax")?.Value, out int dacMax) ? dacMax : 2047;

                // ARB Chunked-transfer settings
                def.CommonCommands.ChunkSizeBytes = int.TryParse(
                    cc.Element("ChunkSizeBytes")?.Value, out int chunkSize) ? chunkSize : 64;
                def.CommonCommands.ChunkDelayMs = int.TryParse(
                    cc.Element("ChunkDelayMs")?.Value, out int chunkDelay) ? chunkDelay : 500;


                // Binary Transfer Byte Order
                def.CommonCommands.FormatBorderCommand = cc.Element("FormatBorderCommand")?.Value;
                def.CommonCommands.FormatBorderQuery = cc.Element("FormatBorderQuery")?.Value;
                def.CommonCommands.FormatBorderLittleEndian = cc.Element("FormatBorderLittleEndian")?.Value ?? "NORM";
                def.CommonCommands.FormatBorderBigEndian = cc.Element("FormatBorderBigEndian")?.Value ?? "SWAP";

                def.CommonCommands.ValidationTolerance =
                    double.TryParse(cc.Element("ValidationTolerance")?.Value,
                    System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture,
                    out double tol) ? tol : 1e-4;

                // ── AM Modulation ─────────────────────────────────────────────
                def.CommonCommands.AmStatOnCommand = cc.Element("AmStatOnCommand")?.Value;
                def.CommonCommands.AmStatOffCommand = cc.Element("AmStatOffCommand")?.Value;
                def.CommonCommands.AmStatQuery = cc.Element("AmStatQuery")?.Value;
                def.CommonCommands.AmStatOn = cc.Element("AmStatOn")?.Value;
                def.CommonCommands.AmStatOff = cc.Element("AmStatOff")?.Value;
                def.CommonCommands.AmSourceCommand = cc.Element("AmSourceCommand")?.Value;
                def.CommonCommands.AmSourceQuery = cc.Element("AmSourceQuery")?.Value;
                def.CommonCommands.AmDepthCommand = cc.Element("AmDepthCommand")?.Value;
                def.CommonCommands.AmDepthQuery = cc.Element("AmDepthQuery")?.Value;
                def.CommonCommands.AmIntFuncCommand = cc.Element("AmIntFuncCommand")?.Value;
                def.CommonCommands.AmIntFuncQuery = cc.Element("AmIntFuncQuery")?.Value;
                def.CommonCommands.AmIntFreqCommand = cc.Element("AmIntFreqCommand")?.Value;
                def.CommonCommands.AmIntFreqQuery = cc.Element("AmIntFreqQuery")?.Value;



                // ── FM Modulation ─────────────────────────────────────────────
                def.CommonCommands.FmStatOnCommand = cc.Element("FmStatOnCommand")?.Value;
                def.CommonCommands.FmStatOffCommand = cc.Element("FmStatOffCommand")?.Value;
                def.CommonCommands.FmStatQuery = cc.Element("FmStatQuery")?.Value;
                def.CommonCommands.FmStatOn = cc.Element("FmStatOn")?.Value;
                def.CommonCommands.FmStatOff = cc.Element("FmStatOff")?.Value;
                def.CommonCommands.FmSourceCommand = cc.Element("FmSourceCommand")?.Value;
                def.CommonCommands.FmSourceQuery = cc.Element("FmSourceQuery")?.Value;
                def.CommonCommands.FmDeviationCommand = cc.Element("FmDeviationCommand")?.Value;
                def.CommonCommands.FmDeviationQuery = cc.Element("FmDeviationQuery")?.Value;
                def.CommonCommands.FmIntFuncCommand = cc.Element("FmIntFuncCommand")?.Value;
                def.CommonCommands.FmIntFuncQuery = cc.Element("FmIntFuncQuery")?.Value;
                def.CommonCommands.FmIntFreqCommand = cc.Element("FmIntFreqCommand")?.Value;
                def.CommonCommands.FmIntFreqQuery = cc.Element("FmIntFreqQuery")?.Value;
                def.CommonCommands.FmSourceInternal = cc.Element("FmSourceInternal")?.Value;
                def.CommonCommands.FmSourceExternal = cc.Element("FmSourceExternal")?.Value;


                // ── Sweep ─────────────────────────────────────────────────────
                def.CommonCommands.SweepStatOnCommand = cc.Element("SweepStatOnCommand")?.Value;
                def.CommonCommands.SweepStatOffCommand = cc.Element("SweepStatOffCommand")?.Value;
                def.CommonCommands.SweepStatQuery = cc.Element("SweepStatQuery")?.Value;
                def.CommonCommands.SweepStatOn = cc.Element("SweepStatOn")?.Value;
                def.CommonCommands.SweepStatOff = cc.Element("SweepStatOff")?.Value;
                def.CommonCommands.SweepSpacingCommand = cc.Element("SweepSpacingCommand")?.Value;
                def.CommonCommands.SweepSpacingQuery = cc.Element("SweepSpacingQuery")?.Value;
                def.CommonCommands.SweepStartFreqCommand = cc.Element("SweepStartFreqCommand")?.Value;
                def.CommonCommands.SweepStartFreqQuery = cc.Element("SweepStartFreqQuery")?.Value;
                def.CommonCommands.SweepStopFreqCommand = cc.Element("SweepStopFreqCommand")?.Value;
                def.CommonCommands.SweepStopFreqQuery = cc.Element("SweepStopFreqQuery")?.Value;
                def.CommonCommands.SweepTimeCommand = cc.Element("SweepTimeCommand")?.Value;
                def.CommonCommands.SweepTimeQuery = cc.Element("SweepTimeQuery")?.Value;
                def.CommonCommands.SweepTrigSourceCommand = cc.Element("SweepTrigSourceCommand")?.Value;
                def.CommonCommands.SweepTrigSourceQuery = cc.Element("SweepTrigSourceQuery")?.Value;
                def.CommonCommands.SweepSpacingLinear = cc.Element("SweepSpacingLinear")?.Value;
                def.CommonCommands.SweepSpacingLog = cc.Element("SweepSpacingLog")?.Value;


                // ── Pulse ─────────────────────────────────────────────────────
                def.CommonCommands.PulseFuncCommand = cc.Element("PulseFuncCommand")?.Value;
                def.CommonCommands.PulseFuncQuery = cc.Element("PulseFuncQuery")?.Value;
                def.CommonCommands.PulsePeriodCommand = cc.Element("PulsePeriodCommand")?.Value;
                def.CommonCommands.PulsePeriodQuery = cc.Element("PulsePeriodQuery")?.Value;
                def.CommonCommands.PulseWidthCommand = cc.Element("PulseWidthCommand")?.Value;
                def.CommonCommands.PulseWidthQuery = cc.Element("PulseWidthQuery")?.Value;
                def.CommonCommands.PulseDelayCommand = cc.Element("PulseDelayCommand")?.Value;
                def.CommonCommands.PulseDelayQuery = cc.Element("PulseDelayQuery")?.Value;
                def.CommonCommands.PulsePolarityCommand = cc.Element("PulsePolarityCommand")?.Value;
                def.CommonCommands.PulsePolarityQuery = cc.Element("PulsePolarityQuery")?.Value;
                def.CommonCommands.PulseDutyCycleCommand = cc.Element("PulseDutyCycleCommand")?.Value;
                def.CommonCommands.PulseDutyCycleQuery = cc.Element("PulseDutyCycleQuery")?.Value;


                // ── Burst ─────────────────────────────────────────────────────
                // ── Burst Stat ────────────────────────────────────────────────────────
                def.CommonCommands.BurstStatOnCommand = cc.Element("BurstStatOnCommand")?.Value;
                def.CommonCommands.BurstStatOffCommand = cc.Element("BurstStatOffCommand")?.Value;
                def.CommonCommands.BurstStatQuery = cc.Element("BurstStatQuery")?.Value;
                def.CommonCommands.BurstStatOn = cc.Element("BurstStatOn")?.Value;   // "1"
                def.CommonCommands.BurstStatOff = cc.Element("BurstStatOff")?.Value;  // "0"

                def.CommonCommands.BurstPhaseCommand = cc.Element("BurstPhaseCommand")?.Value;
                def.CommonCommands.BurstPhaseQuery = cc.Element("BurstPhaseQuery")?.Value;
                def.CommonCommands.BurstPhaseMin = cc.Element("BurstPhaseMin")?.Value;
                def.CommonCommands.BurstPhaseMax = cc.Element("BurstPhaseMax")?.Value;


                // ── Burst Source (BM:SOUR INT/EXT) ───────────────────────────────────
                def.CommonCommands.BurstSourceCommand = cc.Element("BurstSourceCommand")?.Value;
                def.CommonCommands.BurstSourceQuery = cc.Element("BurstSourceQuery")?.Value;
                def.CommonCommands.BurstSourceInternal = cc.Element("BurstSourceInternal")?.Value;
                def.CommonCommands.BurstSourceExternal = cc.Element("BurstSourceExternal")?.Value;

                // ── Burst Mode (BURS:MODE TRIG/GAT — optional, not all AWGs) ─────────
                def.CommonCommands.BurstModeCommand = cc.Element("BurstModeCommand")?.Value;
                def.CommonCommands.BurstModeQuery = cc.Element("BurstModeQuery")?.Value;
                def.CommonCommands.BurstModeTriggered = cc.Element("BurstModeTriggered")?.Value;
                def.CommonCommands.BurstModeGated = cc.Element("BurstModeGated")?.Value;

                // ── Burst Cycle ───────────────────────────────────────────────────────
                def.CommonCommands.BurstCycleCommand = cc.Element("BurstCycleCommand")?.Value;
                def.CommonCommands.BurstCycleQuery = cc.Element("BurstCycleQuery")?.Value;

                // ── Burst Rate (BM:INT:RATE) vs Period (BURS:INT:PER) ─────────────────
                def.CommonCommands.BurstRateCommand = cc.Element("BurstRateCommand")?.Value;
                def.CommonCommands.BurstRateQuery = cc.Element("BurstRateQuery")?.Value;
                def.CommonCommands.BurstPeriodCommand = cc.Element("BurstPeriodCommand")?.Value;
                def.CommonCommands.BurstPeriodQuery = cc.Element("BurstPeriodQuery")?.Value;

                // ── Burst Trigger Source (TRIG:SOUR IMM/EXT/BUS) ─────────────────────
                def.CommonCommands.BurstTrigSourceCommand = cc.Element("BurstTrigSourceCommand")?.Value;
                def.CommonCommands.BurstTrigSourceQuery = cc.Element("BurstTrigSourceQuery")?.Value;
              

                // ── Burst Gate Polarity ───────────────────────────────────────────────
                def.CommonCommands.BurstGatePolarityCommand = cc.Element("BurstGatePolarityCommand")?.Value;
                def.CommonCommands.BurstGatePolarityQuery = cc.Element("BurstGatePolarityQuery")?.Value;
                def.CommonCommands.PolarityNormal = cc.Element("PolarityNormal")?.Value;
                def.CommonCommands.PolarityInverted = cc.Element("PolarityInverted")?.Value;

                // ── FSK ───────────────────────────────────────────────────────────────
                def.CommonCommands.FskStatOnCommand = cc.Element("FskStatOnCommand")?.Value;
                def.CommonCommands.FskStatOffCommand = cc.Element("FskStatOffCommand")?.Value;
                def.CommonCommands.FskStatQuery = cc.Element("FskStatQuery")?.Value;
                def.CommonCommands.FskStatOn = cc.Element("FskStatOn")?.Value;
                def.CommonCommands.FskStatOff = cc.Element("FskStatOff")?.Value;
                def.CommonCommands.FskHopFreqCommand = cc.Element("FskHopFreqCommand")?.Value;
                def.CommonCommands.FskHopFreqQuery = cc.Element("FskHopFreqQuery")?.Value;
                def.CommonCommands.FskRateCommand = cc.Element("FskRateCommand")?.Value;
                def.CommonCommands.FskRateQuery = cc.Element("FskRateQuery")?.Value;
                def.CommonCommands.FskSourceCommand = cc.Element("FskSourceCommand")?.Value;
                def.CommonCommands.FskSourceQuery = cc.Element("FskSourceQuery")?.Value;


                def.CommonCommands.TrigSourceImmediate = cc.Element("TrigSourceImmediate")?.Value;
                def.CommonCommands.TrigSourceExternal = cc.Element("TrigSourceExternal")?.Value;
                def.CommonCommands.TrigSourceBus = cc.Element("TrigSourceBus")?.Value;

            }

            // Waveforms
            def.Waveforms = node.Element("Waveforms")?.Elements("Waveform")
                .Select(w => new AwgWaveform
                {
                    Name = w.Attribute("Name")?.Value,
                    Alias = AliasOf(w),
                    ScpiValue = w.Attribute("ScpiValue")?.Value,
                    IsArb = bool.Parse(w.Attribute("IsArb")?.Value ?? "false"),
                    ArbType = Enum.TryParse(w.Attribute("ArbType")?.Value, out ArbType at) ? at : ArbType.None,
                    Unit = w.Attribute("Unit")?.Value ?? "Hz",
                    FreqMin = double.TryParse(w.Attribute("FreqMin")?.Value, out double fmin) ? fmin : 0,
                    FreqMax = double.TryParse(w.Attribute("FreqMax")?.Value, out double fmax) ? fmax : 15e6,
                    AmpMin = double.TryParse(w.Attribute("AmpMin")?.Value, out double amin) ? amin : 0.01,
                    AmpMax = double.TryParse(w.Attribute("AmpMax")?.Value, out double amax) ? amax : 10.0,
                }).ToList() ?? new List<AwgWaveform>();

            // Selectable lists (Name = what the step shows, Alias = what the TapPlan stores)
            def.AmInternalFunctions = ParseItems(node, "AM_Internal_Functions", "Function");
            def.FmInternalFunctions = ParseItems(node, "FM_Internal_Functions", "Function");
            def.OutputLoad = ParseItems(node, "OutputLoads", "Load");
            def.BurstModes = ParseItems(node, "BurstModes", "Mode");
            def.BurstSources = ParseItems(node, "BurstSources", "Source");
            def.SweepSpacings = ParseItems(node, "SweepSpacings", "Mode");       // Linear, Log, etc.
            def.TriggerSources = ParseItems(node, "TriggerSources", "Source");   // Immediate, External, Bus, etc.
            def.AmModulationSources = ParseItems(node, "AmModulationSources", "Source");
            def.FmModulationSources = ParseItems(node, "FmModulationSources", "Source");
            def.FskModulationSources = ParseItems(node, "FskModulationSources", "Source");
            def.Polarities = ParseItems(node, "Polarities", "Polarity");

            // Commands
            def.Commands = node.Element("Commands")?.Elements("Command")
                .Select(c => new AwgCommand
                {
                    Name = c.Attribute("Name")?.Value,
                    Alias = AliasOf(c),
                    Scpi = c.Attribute("Scpi")?.Value,
                    Description = c.Attribute("Description")?.Value
                }).ToList() ?? new List<AwgCommand>();

            // CommandsWithParam
            def.CommandsWithParam = node.Element("CommandsWithParam")?.Elements("Command")
                .Select(c => new AwgParamCommand
                {
                    Name = c.Attribute("Name")?.Value,
                    Alias = AliasOf(c),
                    Scpi = c.Attribute("Scpi")?.Value,
                    Description = c.Attribute("Description")?.Value,
                    ParamLabel = c.Attribute("ParamLabel")?.Value ?? "Value",
                    ParamLabel2 = c.Attribute("ParamLabel2")?.Value ?? "Value 2"
                }).ToList() ?? new List<AwgParamCommand>();

            // Queries
            def.Queries = node.Element("Queries")?.Elements("Query")
                .Select(q => new AwgQuery
                {
                    Name = q.Attribute("Name")?.Value,
                    Alias = AliasOf(q),
                    Scpi = q.Attribute("Scpi")?.Value,
                    Description = q.Attribute("Description")?.Value
                }).ToList() ?? new List<AwgQuery>();

            return def;
        }

        // ── Public API ─────────────────────────────────────────────────────────

        public static IEnumerable<string> GetModels() => _cache.Keys;

        public static AwgDefinition GetDefinition(string model) =>
            (!string.IsNullOrEmpty(model) && _cache.TryGetValue(model, out var def)) ? def : null;

        // ── Alias lookups ──────────────────────────────────────────────────────
        // The test steps SHOW the labels of the AWG currently assigned, but only the Alias is stored
        // in the TapPlan. Lookups accept an Alias first, then (for old TapPlans) the instrument Name.

        public static AwgXmlItem FindItem(IEnumerable<AwgXmlItem> items, string key)
        {
            if (items == null || string.IsNullOrEmpty(key)) return null;
            return items.FirstOrDefault(i => i.Alias == key) ?? items.FirstOrDefault(i => i.Name == key);
        }

        public static AwgWaveform FindWaveform(AwgDefinition def, string key)
        {
            if (def == null || string.IsNullOrEmpty(key)) return null;
            return def.Waveforms.FirstOrDefault(w => w.Alias == key) ?? def.Waveforms.FirstOrDefault(w => w.Name == key);
        }

        // "SCPI — Description" was the stored format before aliases existed: keep old TapPlans readable.
        private static string StripLegacy(string key) =>
            key != null && key.Contains(" — ")
                ? key.Split(new[] { " — " }, StringSplitOptions.None)[0].Trim()
                : key?.Trim();

        public static AwgCommand FindCommand(AwgDefinition def, string key)
        {
            key = StripLegacy(key);
            if (def == null || string.IsNullOrEmpty(key)) return null;
            return def.Commands.FirstOrDefault(c => c.Alias == key)
                ?? def.Commands.FirstOrDefault(c => c.Name == key)
                ?? def.Commands.FirstOrDefault(c => c.Scpi == key);
        }

        public static AwgParamCommand FindParamCommand(AwgDefinition def, string key)
        {
            key = StripLegacy(key);
            if (def == null || string.IsNullOrEmpty(key)) return null;
            return def.CommandsWithParam.FirstOrDefault(c => c.Alias == key)
                ?? def.CommandsWithParam.FirstOrDefault(c => c.Name == key);
        }

        public static AwgQuery FindQuery(AwgDefinition def, string key)
        {
            key = StripLegacy(key);
            if (def == null || string.IsNullOrEmpty(key)) return null;
            return def.Queries.FirstOrDefault(q => q.Alias == key)
                ?? def.Queries.FirstOrDefault(q => q.Name == key)
                ?? def.Queries.FirstOrDefault(q => q.Scpi == key);
        }

        // Labels shown in the editor for commands / queries
        public static string CommandLabel(AwgCommand c) => $"{c.Scpi} — {c.Description}";
        public static string ParamCommandLabel(AwgParamCommand c) => $"{c.Name} — {c.Description}";
        public static string QueryLabel(AwgQuery q) => $"{q.Scpi} — {q.Description}";

        /// <summary>Label picked in the editor -> alias to store. Unknown text is kept as is (treated as an alias).</summary>
        public static string ToAlias<T>(IEnumerable<T> items, Func<T, string> label, Func<T, string> alias, string value)
            where T : class
        {
            if (string.IsNullOrEmpty(value)) return "";
            var item = items?.FirstOrDefault(i => label(i) == value);
            return item != null ? alias(item) : value;
        }

        public static List<AwgWaveform> GetWaveforms(string model) =>
            GetDefinition(model)?.Waveforms ?? new List<AwgWaveform>();
    }
}
