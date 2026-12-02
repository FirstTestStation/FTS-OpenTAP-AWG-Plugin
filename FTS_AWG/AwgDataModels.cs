using System.Collections.Generic;

#nullable enable
namespace FTS_AWG
{
    public class AwgDefinition
    {
        public string Model { get; set; } = "";
        public AwgCommSettings CommSettings { get; set; } = new AwgCommSettings();
        public AwgCommonCommands CommonCommands { get; set; } = new AwgCommonCommands();
        public List<AwgWaveform> Waveforms { get; set; } = new List<AwgWaveform>();
        public List<AwgCommand> Commands { get; set; } = new List<AwgCommand>();
        public List<AwgParamCommand> CommandsWithParam { get; set; } = new List<AwgParamCommand>();
        public List<AwgQuery> Queries { get; set; } = new List<AwgQuery>();
        public List<AwgXmlItem> AmInternalFunctions { get; set; } = new List<AwgXmlItem>();
        public List<AwgXmlItem> FmInternalFunctions { get; set; } = new List<AwgXmlItem>();

        public List<AwgXmlItem> BurstModes { get; set; } = new List<AwgXmlItem>();
        public List<AwgXmlItem> BurstSources { get; set; } = new List<AwgXmlItem>();
        public List<AwgXmlItem> SweepSpacings { get; set; } = new List<AwgXmlItem>();
        public List<AwgXmlItem> TriggerSources { get; set; } = new List<AwgXmlItem>();
        public List<AwgXmlItem> AmModulationSources { get; set; } = new List<AwgXmlItem>();

        public List<AwgXmlItem> FmModulationSources { get; set; } = new List<AwgXmlItem>();
        public List<AwgXmlItem> FskModulationSources { get; set; } = new List<AwgXmlItem>();
        public List<AwgXmlItem> Polarities { get; set; } = new List<AwgXmlItem>();

        public List<AwgXmlItem> OutputLoad { get; set; } = new List<AwgXmlItem>();

    }

    public class AwgXmlItem
    {
        public string Name { get; set; } = "";
        public string Alias { get; set; } = "";       // standard name stored in the TapPlan (defaults to Name)
        public string ScpiValue { get; set; } = "";
        public string Description { get; set; } = "";
    }
    public class AwgCommSettings
    {
        public string SuccessPrompt { get; set; } = "";
        public string CommandErrorPrompt { get; set; } = "";
        public string ExecutionErrorPrompt { get; set; } = "";

        public bool UseOpcSync { get; set; }
    }

    public class AwgCommonCommands
    {
        // Channels (elements absent in the XML = single-channel instrument)
        public int ChannelCount { get; set; } = 1;       // output channels: replaces {Channel} in SOUR{Channel}:, OUTP{Channel}: ...
        public int ModChannelCount { get; set; } = 0;    // channels supporting AM/FM/FSK/Sweep/Burst. 0 = same as ChannelCount

        // Output
        public string OutputOnCommand { get; set; } = "";       // e.g. "OUTP ON"
        public string OutputOffCommand { get; set; } = "";      // e.g. "OUTP OFF"
        public string OutputQuery { get; set; } = "";           // e.g. "OUTP?"

        // Output Load properties
        public string OutputLoadCommand { get; set; } = "";
        public string OutputLoadQuery { get; set; } = "";
        public string OutputOn { get; set; } = "";
        public string OutputOff { get; set; } = "";

        // Sync Output properties
        public string SyncOnCommand { get; set; } = "";
        public string SyncOffCommand { get; set; } = "";
        public string SyncQuery { get; set; } = "";
        public string SyncOnResponse { get; set; } = "";
        public string SyncOffResponse { get; set; } = "";

        // Function
        public string FunctionCommand { get; set; } = "";       // e.g. "FUNC {Waveform}"
        public string FunctionQuery { get; set; } = "";         // e.g. "FUNC?"

        // Frequency
        public string FrequencyCommand { get; set; } = "";      // e.g. "FREQ {Value}"
        public string FrequencyQuery { get; set; } = "";        // e.g. "FREQ?"

        // Amplitude
        public string AmplitudeCommand { get; set; } = "";      // e.g. "VOLT {Value}"
        public string AmplitudeQuery { get; set; } = "";        // e.g. "VOLT?"

        // Offset
        public string OffsetCommand { get; set; } = "";         // e.g. "VOLT:OFFS {Value}"
        public string OffsetQuery { get; set; } = "";           // e.g. "VOLT:OFFS?"

        // Remote / Local
        public string RemoteCommand { get; set; } = "";
        public string LocalCommand { get; set; } = "";


        // ARB
        public string? ArbSelectCommand { get; set; }
        public string? ArbActivateCommand { get; set; }
        public string? ArbQuery { get; set; }

        // ARB Load / Upload
        public string? ArbDataCommand { get; set; }   // DATA:DAC VOLATILE, {Data}
        public string? ArbCopyCommand { get; set; }   // FUNC:USER:COPY {Name}
        public string? ArbCatalogQuery { get; set; }   // FUNC:USER:CAT?
        public string? ArbDeleteCommand { get; set; }   // FUNC:USER:DEL {Name}
        public string? ArbFreeQuery { get; set; }   // DATA:NVOLatile:FREE?


        // ARB DAC Constraints
        public int ArbMinPoints { get; set; }
        public int ArbMaxPoints { get; set; }
        public int ArbDacBits { get; set; }
        public int ArbDacMin { get; set; }
        public int ArbDacMax { get; set; }
        public int ChunkSizeBytes { get; set; }
        public int ChunkDelayMs { get; set; }



        // Binary Transfer Byte Order
        public string? FormatBorderCommand { get; set; }
        public string? FormatBorderQuery { get; set; }
        public string? FormatBorderLittleEndian { get; set; }
        public string? FormatBorderBigEndian { get; set; }


        public double ValidationTolerance { get; set; }

        // AM
        public string AmStatOnCommand { get; set; } = "";
        public string AmStatOffCommand { get; set; } = "";
        public string AmStatQuery { get; set; } = "";
        public string AmStatOn { get; set; } = "";
        public string AmStatOff { get; set; } = "";

        public string AmSourceCommand { get; set; } = "";
        public string AmSourceQuery { get; set; } = "";
        public string AmDepthCommand { get; set; } = "";
        public string AmDepthQuery { get; set; } = "";
        public string AmIntFuncCommand { get; set; } = "";
        public string AmIntFuncQuery { get; set; } = "";
        public string AmIntFreqCommand { get; set; } = "";
        public string AmIntFreqQuery { get; set; } = "";



        // FM
        public string FmStatOnCommand { get; set; } = "";
        public string FmStatOffCommand { get; set; } = "";
        public string FmStatQuery { get; set; } = "";

        public string FmStatOn { get; set; } = "";
        public string FmStatOff { get; set; } = "";

        public string FmSourceCommand { get; set; } = "";
        public string FmSourceQuery { get; set; } = "";
        public string FmDeviationCommand { get; set; } = "";
        public string FmDeviationQuery { get; set; } = "";
        public string FmIntFuncCommand { get; set; } = "";
        public string FmIntFuncQuery { get; set; } = "";
        public string FmIntFreqCommand { get; set; } = "";
        public string FmIntFreqQuery { get; set; } = "";
        public string FmSourceInternal { get; set; } = "";
        public string FmSourceExternal { get; set; } = "";

        // Sweep
        public string SweepStatOnCommand { get; set; } = "";
        public string SweepStatOffCommand { get; set; } = "";
        public string SweepStatQuery { get; set; } = "";
        public string SweepStatOn { get; set; } = "";
        public string SweepStatOff { get; set; } = "";
        public string SweepSpacingCommand { get; set; } = "";
        public string SweepSpacingQuery { get; set; } = "";
        public string SweepStartFreqCommand { get; set; } = "";
        public string SweepStartFreqQuery { get; set; } = "";
        public string SweepStopFreqCommand { get; set; } = "";
        public string SweepStopFreqQuery { get; set; } = "";
        public string SweepTimeCommand { get; set; } = "";
        public string SweepTimeQuery { get; set; } = "";
        public string SweepTrigSourceCommand { get; set; } = "";
        public string SweepTrigSourceQuery { get; set; } = "";
        public string SweepSpacingLinear { get; set; } = "";
        public string SweepSpacingLog { get; set; } = "";


        // Pulse
        public string PulseFuncCommand { get; set; } = "";
        public string PulseFuncQuery { get; set; } = "";
        public string PulsePeriodCommand { get; set; } = "";
        public string PulsePeriodQuery { get; set; } = "";
        public string PulseWidthCommand { get; set; } = "";
        public string PulseWidthQuery { get; set; } = "";
        public string PulseDelayCommand { get; set; } = "";
        public string PulseDelayQuery { get; set; } = "";
        public string PulsePolarityCommand { get; set; } = "";
        public string PulsePolarityQuery { get; set; } = "";

        public string PulseDutyCycleCommand { get; set; } = "";
        public string PulseDutyCycleQuery { get; set; } = "";

        // ── Burst Stat ────────────────────────────────────────────────────────
        public string BurstStatOnCommand { get; set; } = "";
        public string BurstStatOffCommand { get; set; } = "";
        public string BurstStatQuery { get; set; } = "";
        public string BurstStatOn { get; set; } = "";  // "1"
        public string BurstStatOff { get; set; } = "";  // "0"

        public string BurstPhaseCommand { get; set; } = "";
        public string BurstPhaseQuery { get; set; } = "";
        public string BurstPhaseMin { get; set; } = "";
        public string BurstPhaseMax { get; set; } = "";

        // ── Burst Source ──────────────────────────────────────────────────────
        public string BurstSourceCommand { get; set; } = "";
        public string BurstSourceQuery { get; set; } = "";
        public string BurstSourceInternal { get; set; } = "";
        public string BurstSourceExternal { get; set; } = "";

        // ── Burst Mode ────────────────────────────────────────────────────────
        public string BurstModeCommand { get; set; } = "";
        public string BurstModeQuery { get; set; } = "";
        public string BurstModeTriggered { get; set; } = "";
        public string BurstModeGated { get; set; } = "";

        // ── Burst Cycle ───────────────────────────────────────────────────────
        public string BurstCycleCommand { get; set; } = "";
        public string BurstCycleQuery { get; set; } = "";

        // ── Burst Rate (BM:INT:RATE) vs Period (BURS:INT:PER) ─────────────────
        public string BurstRateCommand { get; set; } = "";  // ADD
        public string BurstRateQuery { get; set; } = "";  // ADD
        public string BurstPeriodCommand { get; set; } = "";
        public string BurstPeriodQuery { get; set; } = "";

        // ── Burst Trigger Source ──────────────────────────────────────────────
        public string BurstTrigSourceCommand { get; set; } = "";
        public string BurstTrigSourceQuery { get; set; } = "";


        // ── Burst Gate Polarity ───────────────────────────────────────────────
        public string BurstGatePolarityCommand { get; set; } = "";
        public string BurstGatePolarityQuery { get; set; } = "";
        public string PolarityNormal { get; set; } = "";
        public string PolarityInverted { get; set; } = "";



        // ── FSK ───────────────────────────────────────────────────────────────
        public string FskStatOnCommand { get; set; } = "";
        public string FskStatOffCommand { get; set; } = "";
        public string FskStatQuery { get; set; } = "";
        public string FskStatOn { get; set; } = "";
        public string FskStatOff { get; set; } = "";
        public string FskHopFreqCommand { get; set; } = "";
        public string FskHopFreqQuery { get; set; } = "";
        public string FskRateCommand { get; set; } = "";
        public string FskRateQuery { get; set; } = "";
        public string FskSourceCommand { get; set; } = "";
        public string FskSourceQuery { get; set; } = "";


        // Trigger source values
        public string TrigSourceImmediate { get; set; } = "";
        public string TrigSourceExternal { get; set; } = "";
        public string TrigSourceBus { get; set; } = "";


    }

    public enum ArbType
    {
        None,       // Standard waveform
        BuiltIn,    // Built-in ARB (Sinc, Cardiac, etc.)
        Custom      // User-loaded custom ARB
    }

    public class AwgWaveform
    {
        public string Name { get; set; } = "";        // e.g. "Sine"
        public string Alias { get; set; } = "";       // standard name stored in the TapPlan (defaults to Name)
        public string ScpiValue { get; set; } = "";   // e.g. "SIN"

        public bool IsArb { get; set; }
        public ArbType ArbType { get; set; }
        public string Unit { get; set; } = "";        // e.g. "Hz"

        public double FreqMin { get; set; }
        public double FreqMax { get; set; }
        public double AmpMin { get; set; }
        public double AmpMax { get; set; }
    }


    public class AmInternalFunction
    {
        public string Name { get; set; } = "";
        public string ScpiValue { get; set; } = "";
        public string Description { get; set; } = "";

        // Optional (future-proof like Waveforms)
        public bool IsUser { get; set; }
    }

    public class FmInternalFunction
    {
        public string Name { get; set; } = "";
        public string ScpiValue { get; set; } = "";
        public string Description { get; set; } = "";

        // Optional (future-proof like Waveforms)
        public bool IsUser { get; set; }
    }

    public class AwgCommand
    {
        public string Name { get; set; } = "";
        public string Alias { get; set; } = "";       // standard name stored in the TapPlan (defaults to Name)
        public string Scpi { get; set; } = "";
        public string Description { get; set; } = "";
    }

    public class AwgParamCommand
    {
        public string Name { get; set; } = "";
        public string Alias { get; set; } = "";       // standard name stored in the TapPlan (defaults to Name)
        public string Scpi { get; set; } = "";
        public string Description { get; set; } = "";
        public string ParamLabel { get; set; } = "";
        public string ParamLabel2 { get; set; } = "";
        public bool HasTwoParams => !string.IsNullOrEmpty(Scpi) && Scpi.Contains("{Value2}");
    }

    public class AwgQuery
    {
        public string Name { get; set; } = "";
        public string Alias { get; set; } = "";       // standard name stored in the TapPlan (defaults to Name)
        public string Scpi { get; set; } = "";
        public string Description { get; set; } = "";
    }
}
