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
                    ScpiValue = w.Attribute("ScpiValue")?.Value,
                    IsArb = bool.Parse(w.Attribute("IsArb")?.Value ?? "false"),
                    ArbType = Enum.TryParse(w.Attribute("ArbType")?.Value, out ArbType at)? at : ArbType.None,
                    Unit = w.Attribute("Unit")?.Value ?? "Hz",
                    FreqMin = double.TryParse(w.Attribute("FreqMin")?.Value, out double fmin) ? fmin : 0,
                    FreqMax = double.TryParse(w.Attribute("FreqMax")?.Value, out double fmax) ? fmax : 15e6,
                    AmpMin = double.TryParse(w.Attribute("AmpMin")?.Value, out double amin) ? amin : 0.01,
                    AmpMax = double.TryParse(w.Attribute("AmpMax")?.Value, out double amax) ? amax : 10.0,
                }).ToList() ?? new List<AwgWaveform>();

            def.AmInternalFunctions = node.Element("AM_Internal_Functions")?.Elements("Function")
    .Select(f => new AwgXmlItem
    {
        Name = f.Attribute("Name")?.Value,
        ScpiValue = f.Attribute("ScpiValue")?.Value,
        Description = f.Attribute("Description")?.Value
    }).ToList() ?? new List<AwgXmlItem>();

            def.FmInternalFunctions = node.Element("FM_Internal_Functions")?.Elements("Function")
.Select(f => new AwgXmlItem
{
Name = f.Attribute("Name")?.Value,
ScpiValue = f.Attribute("ScpiValue")?.Value,
Description = f.Attribute("Description")?.Value
}).ToList() ?? new List<AwgXmlItem>();


            def.OutputLoad = node.Element("OutputLoads")?.Elements("Load")
    .Select(m => new AwgXmlItem
    {
        Name = m.Attribute("Name")?.Value,
        ScpiValue = m.Attribute("ScpiValue")?.Value,
        Description = m.Attribute("Description")?.Value
    }).ToList() ?? new List<AwgXmlItem>();


            def.BurstModes = node.Element("BurstModes")?.Elements("Mode")
    .Select(m => new AwgXmlItem
    {
        Name = m.Attribute("Name")?.Value,
        ScpiValue = m.Attribute("ScpiValue")?.Value,
        Description = m.Attribute("Description")?.Value
    }).ToList() ?? new List<AwgXmlItem>();

            def.BurstSources = node.Element("BurstSources")?.Elements("Source")
                .Select(s => new AwgXmlItem
                {
                    Name = s.Attribute("Name")?.Value,
                    ScpiValue = s.Attribute("ScpiValue")?.Value,
                    Description = s.Attribute("Description")?.Value
                }).ToList() ?? new List<AwgXmlItem>();


            // ── Sweep Spacings (Linear, Log, etc.) ──────────────────────────────────
            def.SweepSpacings = node.Element("SweepSpacings")?
                .Elements("Mode")
                .Select(m => new AwgXmlItem
                {
                    Name = m.Attribute("Name")?.Value,
                    ScpiValue = m.Attribute("ScpiValue")?.Value,
                    Description = m.Attribute("Description")?.Value
                }).ToList() ?? new List<AwgXmlItem>();

            // ── Trigger Sources (Immediate, External, Bus, etc.) ─────────────────────
            def.TriggerSources = node.Element("TriggerSources")?
                .Elements("Source")
                .Select(s => new AwgXmlItem
                {
                    Name = s.Attribute("Name")?.Value,
                    ScpiValue = s.Attribute("ScpiValue")?.Value,
                    Description = s.Attribute("Description")?.Value
                }).ToList() ?? new List<AwgXmlItem>();

            // ── Modulation Sources (Both, External)
            def.AmModulationSources = node.Element("AmModulationSources")?
                .Elements("Source")
                .Select(s => new AwgXmlItem
                {
                    Name = s.Attribute("Name")?.Value,
                    ScpiValue = s.Attribute("ScpiValue")?.Value
                }).ToList() ?? new List<AwgXmlItem>();

            // ── Modulation Sources (Both, External)
            def.FmModulationSources = node.Element("FmModulationSources")?
                .Elements("Source")
                .Select(s => new AwgXmlItem
                {
                    Name = s.Attribute("Name")?.Value,
                    ScpiValue = s.Attribute("ScpiValue")?.Value
                }).ToList() ?? new List<AwgXmlItem>();


            // ── Modulation Sources (Internal, External)
            def.FskModulationSources = node.Element("FskModulationSources")?
                .Elements("Source")
                .Select(s => new AwgXmlItem
                {
                    Name = s.Attribute("Name")?.Value,
                    ScpiValue = s.Attribute("ScpiValue")?.Value
                }).ToList() ?? new List<AwgXmlItem>();


            // Parse Polarities
            def.Polarities = node.Element("Polarities")?
                .Elements("Polarity")
                .Select(s => new AwgXmlItem
                {
                    Name = s.Attribute("Name")?.Value,
                    ScpiValue = s.Attribute("ScpiValue")?.Value
                }).ToList() ?? new List<AwgXmlItem>();

            // Commands
            def.Commands = node.Element("Commands")?.Elements("Command")
                .Select(c => new AwgCommand
                {
                    Name = c.Attribute("Name")?.Value,
                    Scpi = c.Attribute("Scpi")?.Value,
                    Description = c.Attribute("Description")?.Value
                }).ToList() ?? new List<AwgCommand>();

            // CommandsWithParam
            def.CommandsWithParam = node.Element("CommandsWithParam")?.Elements("Command")
                .Select(c => new AwgParamCommand
                {
                    Name = c.Attribute("Name")?.Value,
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
                    Scpi = q.Attribute("Scpi")?.Value,
                    Description = q.Attribute("Description")?.Value
                }).ToList() ?? new List<AwgQuery>();


            return def;
        }

        // ── Public API ─────────────────────────────────────────────────────────

        public static IEnumerable<string> GetModels() => _cache.Keys;

        public static AwgDefinition GetDefinition(string model) =>
            (!string.IsNullOrEmpty(model) && _cache.TryGetValue(model, out var def)) ? def : null;

        public static List<AwgWaveform> GetWaveforms(string model) =>
            GetDefinition(model)?.Waveforms ?? new List<AwgWaveform>();
    }
}
