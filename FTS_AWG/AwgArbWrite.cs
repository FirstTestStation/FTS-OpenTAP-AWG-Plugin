using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;

namespace FTS_AWG
{
    [Display("AWG ARB Write", Groups: new[] { "FTS_AWG", "Advanced" },
        Description: "Uploads an arbitrary waveform to the instrument memory using ASCII or IEEE 488.2 binary block format. " +
                     "Supports loading from a binary block file, CSV file, or inline DAC data points. " +
                     "Must be placed before an AWG Function step that selects Custom ARB.")]
    public class AwgArbWrite : BaseAwgTestStep
    {
        #region Properties

        [Display("AWG", Group: "Hardware", Order: 1,
            Description: "Reference to the Basic AWG instrument to configure.")]
        public override GenericAwg Awg { get; set; }

        // ── Waveform Name ─────────────────────────────────────────────────────

        [Display("Waveform Name", Group: "Setup", Order: 2,
            Description: "Name under which the waveform will be stored in instrument memory. " +
                         "Use this same name in the AWG Function step Custom ARB Name field.")]
        public string WaveformName { get; set; } = "CUSTOM1";

        [Display("Verify Catalog", Group: "Setup", Order: 2.1,
            Description: "After uploading, query DATA:CAT? to confirm the waveform " +
                         "was stored successfully under the given name.")]
        public bool VerifyCatalog { get; set; } = true;

        [Display("Skip If Already Present", Group: "Setup", Order: 2.2,
            Description: "If enabled, checks DATA:CAT? first and skips the upload " +
                         "if the waveform name already exists in instrument memory. " +
                         "Useful to avoid re-uploading on repeated test runs.")]
        public bool SkipIfPresent { get; set; } = false;

        // ── Data Format ───────────────────────────────────────────────────────

        [Display("Data Format", Group: "Waveform Data", Order: 3,
            Description: "ASCII sends comma-separated integers. " +
                         "Binary sends IEEE 488.2 definite-length block (faster, required for large waveforms).")]
        public ArbDataFormat DataFormat { get; set; } = ArbDataFormat.Binary;

        [Display("Byte Order", Group: "Waveform Data", Order: 3.1,
            Description: "Byte order for IEEE 488.2 binary block transfer.\n" +
                         "LittleEndian = LSB first\n" +
                         "BigEndian    = MSB first\n")]
        [EnabledIf(nameof(DataFormat), ArbDataFormat.Binary, HideIfDisabled = false)]
        public ArbByteOrder ByteOrder { get; set; } = ArbByteOrder.LittleEndian;

        // ── Data Source ───────────────────────────────────────────────────────

        [Display("Data Source", Group: "Waveform Data", Order: 3.2,
            Description: "Select whether to load data from a file or enter DAC points inline.")]
        public ArbDataSource DataSource { get; set; } = ArbDataSource.File;

        // ── File Source ───────────────────────────────────────────────────────

        [Display("Binary File Path", Group: "Waveform Data", Order: 3.3,
            Description: "Path to IEEE 488.2 binary block file (.bin) or CSV with DAC values.")]
        [EnabledIf(nameof(IsBinaryFile), true, HideIfDisabled = true)]
        [FilePath(FilePathAttribute.BehaviorChoice.Open,
                  "Binary files (*.bin)|*.bin|All files (*.*)|*.*")]
        public string BinaryFilePath { get; set; } = "";

        [Display("CSV File Path", Group: "Waveform Data", Order: 3.4,
            Description: "Path to CSV file with DAC integer values, one per line or comma-separated.")]
        [EnabledIf(nameof(IsAsciiFile), true, HideIfDisabled = true)]
        [FilePath(FilePathAttribute.BehaviorChoice.Open,
                  "CSV files (*.csv)|*.csv|Text files (*.txt)|*.txt|All files (*.*)|*.*")]
        public string CsvFilePath { get; set; } = "";


        // ── Inline Source ─────────────────────────────────────────────────────

        [Display("Inline DAC Points", Group: "Waveform Data", Order: 3.4,
            Description: "Comma-separated DAC integer values (ASCII mode only). " +
                         "Valid range and point count loaded from instrument XML definition. " +
                         "Example: 0,512,1024,2047,1024,512,0,-512,-1024,-2047,-1024,-512")]
        [EnabledIf(nameof(IsInlineAscii), true, HideIfDisabled = false)]
        public string InlineData { get; set; } = "";

        [Output]
        [Display("ARB Waveform Name", Group: "Output", Order: 10,
    Description: "Waveform name stored in instrument memory. " +
                 "Connect this to AWG Function step 'ARB Waveform Name' input.")]
        public string ArbWaveformNameOutput { get; set; } = "";

        #endregion

        #region Run

        protected override ChannelScope Scope => ChannelScope.None;

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");

            var def = AwgScpiRepository.GetDefinition(Awg.Model)
                ?? throw new Exception($"No definition found for model '{Awg.Model}'.");

            var cc = def.CommonCommands;

            // ── Validate waveform name ────────────────────────────────────────
            if (string.IsNullOrWhiteSpace(WaveformName))
            {
                Log.Error("Waveform Name cannot be empty.");
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            // ── Log instrument ARB constraints ────────────────────────────────
            Log.Info($"ARB constraints — Points: {cc.ArbMinPoints}–{cc.ArbMaxPoints}, " +
                     $"DAC: {cc.ArbDacMin} to {cc.ArbDacMax} ({cc.ArbDacBits}-bit), " +
                     $"ByteOrder: {ByteOrder}");

            // ── Skip if already present / check free memory ───────────────────────
            if (!string.IsNullOrEmpty(cc.ArbCatalogQuery))
            {
                Log.Info($"Checking catalog for '{WaveformName}'...");
                string catalog = Awg.ExecuteCommand(cc.ArbCatalogQuery, expectQuery: true) ?? "";
                Log.Info($"ARB Catalog: {catalog}");

                bool alreadyPresent = catalog.Contains(WaveformName, StringComparison.OrdinalIgnoreCase);

                if (alreadyPresent && SkipIfPresent)
                {
                    // Waveform exists and user wants to skip — done
                    Log.Info($"'{WaveformName}' already present in catalog — upload skipped.");
                    UpgradeVerdict(Verdict.Pass);
                    return;
                }

                if (alreadyPresent)
                {
                    // Waveform exists and we will overwrite — no need to check free memory
                    Log.Info($"'{WaveformName}' already present — will overwrite, skipping free memory check.");
                }
                else
                {
                    // Waveform not present — check free memory before uploading
                    if (!string.IsNullOrEmpty(cc.ArbFreeQuery))
                    {
                        string freeStr = Awg.ExecuteCommand(cc.ArbFreeQuery, expectQuery: true) ?? "0";
                        Log.Info($"ARB free memory: {freeStr} slots available.");

                        if (double.TryParse(freeStr,
                                            System.Globalization.NumberStyles.Float,
                                            System.Globalization.CultureInfo.InvariantCulture,
                                            out double freeSlots) && freeSlots <= 0)
                        {
                            Log.Error("ARB memory is full — no free slots available. " +
                                      "Delete unused waveforms using DATA:DEL <name> or DATA:DEL:ALL.");
                            UpgradeVerdict(Verdict.Fail);
                            return;
                        }
                    }

                    Log.Info($"'{WaveformName}' not found in catalog — proceeding with upload.");
                }
            }

            // ── Step 1 — Upload waveform data to volatile memory ──────────────
            bool uploadOk = DataFormat == ArbDataFormat.Binary
                ? UploadBinary(cc)
                : UploadAscii(cc);

            if (!uploadOk)
            {
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            // ── Step 2 — DATA:COPY <name> ─────────────────────────────────────
            string copyCmd = cc.ArbCopyCommand?.Replace("{Name}", WaveformName) ?? "";
            if (string.IsNullOrEmpty(copyCmd))
            {
                Log.Error("ArbCopyCommand is not defined in XML for this model.");
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            Log.Info($"Saving waveform to instrument memory as '{WaveformName}'.");
            bool ok = Awg.ScpiCommandValidated(copyCmd, null, null);
            UpgradeVerdict(ok ? Verdict.Pass : Verdict.Fail);


            // ── Step 3 — DATA:CAT? (verify catalog) ──────────────────────────
            if (VerifyCatalog && !string.IsNullOrEmpty(cc.ArbCatalogQuery))
            {
                Log.Info($"Verifying catalog for '{WaveformName}'.");
                string catalog = Awg.ExecuteCommand(cc.ArbCatalogQuery, expectQuery: true);
                Log.Info($"ARB Catalog: {catalog}");

                if (!catalog.Contains(WaveformName, StringComparison.OrdinalIgnoreCase))
                {
                    Log.Error($"Catalog verification failed — '{WaveformName}' not found in: {catalog}");
                    UpgradeVerdict(Verdict.Fail);
                    return;
                }

                Log.Info($"Catalog verified — '{WaveformName}' found.");
            }

            Awg.WaitForIdle();

            ArbWaveformNameOutput = WaveformName;
            Log.Info($"Output ArbWaveformName = '{ArbWaveformNameOutput}'");


            UpgradeVerdict(Verdict.Pass);
        }



        #endregion

        #region Upload helpers

        private bool UploadBinary(AwgCommonCommands cc)
        {
            // ── Set byte order on instrument ──────────────────────────────────────
            if (!string.IsNullOrEmpty(cc.FormatBorderCommand))
            {
                // Look up the correct SCPI value for the selected byte order from XML
                string borderVal = ByteOrder == ArbByteOrder.LittleEndian
                    ? cc.FormatBorderLittleEndian   // ← from XML: NORM for 33120A
                    : cc.FormatBorderBigEndian;     // ← from XML: SWAP for 33120A

                string borderCmd = cc.FormatBorderCommand.Replace("{Value}", borderVal);

                Log.Info($"Setting FORMat:BORDer {borderVal} for {ByteOrder} file.");
                if (!Awg.ScpiCommandValidated(borderCmd, cc.FormatBorderQuery, borderVal))
                {
                    Log.Error($"FORMat:BORDer failed — expected '{borderVal}'.");
                    UpgradeVerdict(Verdict.Fail);
                    return false;
                }
            }

            // ── Resolve binary block ──────────────────────────────────────────
            byte[] block;
            if (DataSource == ArbDataSource.File)
            {
                string resolvedBinPath = ResolvePath(BinaryFilePath);
                if (string.IsNullOrWhiteSpace(resolvedBinPath) || !File.Exists(resolvedBinPath))
                {
                    Log.Error($"Binary file not found: {BinaryFilePath} (resolved: {resolvedBinPath})");
                    return false;
                }

                byte[] fileBytes = File.ReadAllBytes(resolvedBinPath);

                if (fileBytes.Length == 0) { Log.Error("File is empty."); return false; }

                if (fileBytes[0] == (byte)'#')
                {
                    block = fileBytes;
                    Log.Info($"Loaded IEEE 488.2 binary block from file: {resolvedBinPath} ({block.Length} bytes.");
                }
                else
                {
                    int[] points = LoadCsvPoints(resolvedBinPath, cc);
                    if (points == null) return false;
                    block = BuildIeeeBlock(points, cc);
                    Log.Info($"Built IEEE 488.2 block from CSV: {points.Length} points → {block.Length} bytes.");
                }
            }
            else
            {
                int[] points = ParseInlinePoints(InlineData, cc);
                if (points == null) return false;
                block = BuildIeeeBlock(points, cc);
                Log.Info($"Built IEEE 488.2 block from inline data: {points.Length} points → {block.Length} bytes.");
            }

            // ── Build payload: prefix + block + \n  (NO *OPC? chained) ──────
            string prefix = cc.ArbDataCommand ?? "DATA:DAC VOLATILE,";
            byte[] cmdBytes = Encoding.ASCII.GetBytes(prefix);
            byte[] lf = Encoding.ASCII.GetBytes("\n");

            byte[] payload = new byte[cmdBytes.Length + block.Length + lf.Length];
            Buffer.BlockCopy(cmdBytes, 0, payload, 0, cmdBytes.Length);
            Buffer.BlockCopy(block, 0, payload, cmdBytes.Length, block.Length);
            Buffer.BlockCopy(lf, 0, payload, cmdBytes.Length + block.Length, lf.Length);

            Log.Info($"Sending: {prefix}#...<{block.Length} bytes> " +
                     $"({cmdBytes.Length} + {block.Length} + 1 LF = {payload.Length} bytes total).");

            // ── Send raw bytes ────────────────────────────────────────────────
            int chunkSize = cc.ChunkSizeBytes > 0 ? cc.ChunkSizeBytes : 64;
            int chunkDelay = cc.ChunkDelayMs >= 0 ? cc.ChunkDelayMs : 500;

            int totalSent = 0;

            Log.Info($"Sending {payload.Length} bytes in chunks of {chunkSize} bytes... using delay of {chunkDelay} mS");

            while (totalSent < payload.Length)
            {
                int remaining = payload.Length - totalSent;
                int toSend = Math.Min(chunkSize, remaining);

                byte[] chunk = new byte[toSend];
                Buffer.BlockCopy(payload, totalSent, chunk, 0, toSend);

                Awg.RawWrite(chunk);
                totalSent += toSend;

                Log.Debug($"Sent {totalSent}/{payload.Length} bytes...");

                TapThread.Sleep(chunkDelay);
            }

            Log.Info($"All {payload.Length} bytes sent successfully.");


            TapThread.Sleep(chunkDelay);
            // ── Poll *OPC? — up to 10 attempts x 500 ms = 5 seconds ─────────
            bool ready = false;
            for (int attempt = 1; attempt <= 10; attempt++)
            {
                try
                {
                    string opc = Awg.ExecuteCommand("*OPC?", expectQuery: true)?.Trim();
                    Log.Info($"*OPC? attempt {attempt}: '{opc}'");
                    if (opc == "1")
                    {
                        ready = true;
                        break;
                    }
                }
                catch (Exception ex)
                {
                    Log.Warning($"*OPC? attempt {attempt} failed: {ex.Message}");
                }

                TapThread.Sleep(500);
            }

            if (!ready)
            {
                Log.Error("Instrument did not respond to *OPC? after binary block transfer.");
                return false;
            }

            Log.Info("Instrument ready — binary block processed successfully.");
            return true;
        }

        private bool UploadAscii(AwgCommonCommands cc)
        {
            int[] points;

            if (DataSource == ArbDataSource.File)
            {
                points = LoadCsvPoints(ResolvePath(CsvFilePath), cc);
                if (points == null) return false;
            }
            else
            {
                points = ParseInlinePoints(InlineData, cc);
                if (points == null) return false;
            }

            if (points.Length == 0)
            {
                Log.Error("No DAC points to upload.");
                return false;
            }

            string dacData = string.Join(", ", points);
            string prefix = cc.ArbDataCommand ?? "DATA:DAC VOLATILE,";
            string dataCmd = prefix.TrimEnd() + " " + dacData;

            Log.Info($"Uploading {points.Length} DAC points as ASCII to volatile memory.");
            Log.Debug($"Command: {dataCmd}");

            // ── Build payload bytes ───────────────────────────────────────────────
            byte[] payload = Encoding.ASCII.GetBytes(dataCmd + "\n");

            // ── Send raw bytes in chunks ──────────────────────────────────────────
            int chunkSize = cc.ChunkSizeBytes > 0 ? cc.ChunkSizeBytes : 64;
            int chunkDelay = cc.ChunkDelayMs >= 0 ? cc.ChunkDelayMs : 500;
            int totalSent = 0;
            int expectedChunks = (int)Math.Ceiling((double)payload.Length / chunkSize);

            Log.Info($"Sending {payload.Length} bytes in {expectedChunks} chunks of {chunkSize} bytes, {chunkDelay} ms delay...");

            while (totalSent < payload.Length)
            {
                int toSend = Math.Min(chunkSize, payload.Length - totalSent);
                byte[] chunk = new byte[toSend];
                Buffer.BlockCopy(payload, totalSent, chunk, 0, toSend);

                Awg.RawWrite(chunk);
                totalSent += toSend;

                Log.Debug($"Sent {totalSent}/{payload.Length} bytes...");
                TapThread.Sleep(chunkDelay);
            }

            Log.Info($"All {payload.Length} bytes sent successfully.");

            TapThread.Sleep(chunkDelay);
            // ── Poll *OPC? — up to 10 attempts x 500 ms ──────────────────────────
            bool ready = false;
            for (int attempt = 1; attempt <= 10; attempt++)
            {
                try
                {
                    string opc = Awg.ExecuteCommand("*OPC?", expectQuery: true)?.Trim();
                    Log.Info($"*OPC? attempt {attempt}: '{opc}'");
                    if (opc == "1") { ready = true; break; }
                }
                catch (Exception ex)
                {
                    Log.Warning($"*OPC? attempt {attempt} failed: {ex.Message}");
                }
                TapThread.Sleep(500);
            }

            if (!ready)
            {
                Log.Error("Instrument did not respond to *OPC? after ASCII data transfer.");
                return false;
            }

            Log.Info("Instrument ready — ASCII data processed successfully.");
            return true;
        }



        #endregion

        #region Data helpers

        private string ResolvePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return path;

            // 1. Absolute path → OK
            if (Path.IsPathRooted(path))
                return path;

            // 2. Try application base directory (works for Editor + OperatorGUI)
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string appPath = Path.Combine(baseDir, path);
            if (File.Exists(appPath))
                return appPath;

            // 3. Try plugin (DLL) location
            string dllDir = Path.GetDirectoryName(GetType().Assembly.Location);
            string dllPath = Path.Combine(dllDir, path);
            if (File.Exists(dllPath))
                return dllPath;

            // 4. Fallback (debug info)
            string full = Path.GetFullPath(path);
            return full;
        }

        private int[] LoadCsvPoints(string path, AwgCommonCommands cc)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                Log.Error("File Path is empty.");
                return null;
            }

            if (!File.Exists(path))
            {
                Log.Error($"File not found: {path}");
                return null;
            }

            try
            {
                string[] raw = File.ReadAllLines(path)
         .Select(l => l.Contains('#') ? l.Substring(0, l.IndexOf('#')) : l)  // ← strip inline comments
         .Select(l => l.Trim())
         .Where(l => !string.IsNullOrEmpty(l))                                // ← skip blank/comment-only lines
         .SelectMany(l => l.Split(','))
         .Select(v => v.Trim())
         .Where(v => !string.IsNullOrEmpty(v))
         .ToArray();

                Log.Info($"Read {raw.Length} raw DAC values from: {path}");
                return ValidateAndParse(raw, cc);
            }
            catch (Exception ex)
            {
                Log.Error($"Failed to read CSV file: {ex.Message}");
                return null;
            }
        }

        private int[] ParseInlinePoints(string data, AwgCommonCommands cc)
        {
            if (string.IsNullOrWhiteSpace(data))
            {
                Log.Error("Inline DAC Points are empty.");
                return null;
            }

            string[] raw = data.Split(',')
                .Select(v => v.Trim())
                .Where(v => !string.IsNullOrEmpty(v))
                .ToArray();

            return ValidateAndParse(raw, cc);
        }

        private int[] ValidateAndParse(string[] points, AwgCommonCommands cc)
        {
            if (points.Length == 0)
            {
                Log.Error("No DAC points found in data source.");
                return null;
            }

            if (points.Length < cc.ArbMinPoints)
            {
                Log.Error($"Too few DAC points: {points.Length} — " +
                          $"minimum is {cc.ArbMinPoints} for model {Awg.Model}.");
                return null;
            }

            if (points.Length > cc.ArbMaxPoints)
            {
                Log.Error($"Too many DAC points: {points.Length} — " +
                          $"maximum is {cc.ArbMaxPoints} for model {Awg.Model}.");
                return null;
            }

            var result = new int[points.Length];
            int outOfRange = 0;

            for (int i = 0; i < points.Length; i++)
            {
                if (!int.TryParse(points[i], out int val))
                {
                    Log.Error($"Invalid DAC value '{points[i]}' at index {i} — must be an integer.");
                    return null;
                }

                if (val < cc.ArbDacMin || val > cc.ArbDacMax)
                {
                    outOfRange++;
                    val = Math.Max(cc.ArbDacMin, Math.Min(cc.ArbDacMax, val));
                }

                result[i] = val;
            }

            if (outOfRange > 0)
                Log.Warning($"{outOfRange} DAC point(s) clamped to " +
                            $"{cc.ArbDacBits}-bit range ({cc.ArbDacMin} to {cc.ArbDacMax}).");

            Log.Info($"Validated {result.Length} DAC points — OK.");
            return result;
        }

        /// <summary>
        /// Builds IEEE 488.2 definite-length binary block.
        /// Byte order driven by the step-level ByteOrder property.
        /// Format: #&lt;ndigits&gt;&lt;bytecount&gt;&lt;16-bit signed integers&gt;
        /// </summary>
        private byte[] BuildIeeeBlock(int[] points, AwgCommonCommands cc)
        {
            bool isLittleEndian = ByteOrder == ArbByteOrder.LittleEndian;

            byte[] data = new byte[points.Length * 2];
            for (int i = 0; i < points.Length; i++)
            {
                short s = (short)Math.Max(cc.ArbDacMin, Math.Min(cc.ArbDacMax, points[i]));

                if (isLittleEndian)
                {
                    data[i * 2] = (byte)(s & 0xFF);    // LSB first
                    data[i * 2 + 1] = (byte)(s >> 8);      // MSB second
                }
                else
                {
                    data[i * 2] = (byte)(s >> 8);      // MSB first
                    data[i * 2 + 1] = (byte)(s & 0xFF);    // LSB second
                }
            }

            string byteCount = data.Length.ToString();
            string header = $"#{byteCount.Length}{byteCount}";

            Log.Debug($"IEEE 488.2 block — Header: '{header}' | " +
                      $"ByteOrder: {ByteOrder} | " +
                      $"Data: {data.Length} bytes ({points.Length} points × 2).");

            return Encoding.ASCII.GetBytes(header).Concat(data).ToArray();
        }

        #endregion

        #region UI helpers
        [Browsable(false)]
        public bool IsBinaryFile => DataFormat == ArbDataFormat.Binary && DataSource == ArbDataSource.File;

        [Browsable(false)]
        public bool IsAsciiFile => DataFormat == ArbDataFormat.ASCII && DataSource == ArbDataSource.File;


        [Browsable(false)]
        public bool IsInlineAscii =>
            DataSource == ArbDataSource.Inline && DataFormat == ArbDataFormat.ASCII;

        #endregion
    }

    // ── Enums ─────────────────────────────────────────────────────────────────

    public enum ArbDataFormat
    {
        [Display("IEEE 488.2 Binary")] Binary,
        [Display("ASCII")] ASCII
    }

    public enum ArbDataSource
    {
        [Display("File")] File,
        [Display("Inline")] Inline
    }

    public enum ArbByteOrder
    {
        [Display("Little-Endian (LSB first)")] LittleEndian,
        [Display("Big-Endian (MSB first)")] BigEndian
    }
}
