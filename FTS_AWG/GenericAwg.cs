using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.IO;
using System.Linq;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace FTS_AWG
{
    [Display("Basic AWG", Group: "FTS_AWG",
        Description: "Driver to communicate with a SCPI Arbitrary Waveform Generator over RS-232.")]
    public class GenericAwg : ScpiInstrument
    {
        #region Private fields
        private string _successPrompt;
        private string _commandErrorPrompt;
        private string _executionErrorPrompt;
        private bool _hasPrompt;
        private bool _UseOpcSync;

        #endregion

        #region Active state (shared with test steps)
        [Browsable(false)] public string ActiveWaveform { get; set; } = "";
        [Browsable(false)] public double ActiveFrequency { get; set; } = 1000.0;
        [Browsable(false)] public double ActiveAmplitude { get; set; } = 1.0;
        [Browsable(false)] public double ActiveOffset { get; set; } = 0.0;
        [Browsable(false)] public bool OutputEnabled { get; set; } = false;
        [Browsable(false)] public string LastArbName { get; set; } = "";
        #endregion

        #region Properties
        [Display("AWG Model", Group: "Setup", Order: 1,
            Description: "The exact model name (e.g., '33120A') used to look up command definitions in the XML repository.")]
        [AvailableValues(nameof(AvailableModelNames))]
        public string Model
        {
            get => _model;
            set { _model = value; OnPropertyChanged(nameof(Model)); }
        }
        private string _model;

        [Browsable(false)]
        public IEnumerable<string> AvailableModelNames => AwgScpiRepository.GetModels();

        [Display("Send Remote on Open", Group: "Connection", Order: 1.1,
            Description: "Puts the instrument into remote control state when the connection opens.")]
        public bool SendRemoteOnOpen { get; set; } = true;

        [Display("Send Local on Close", Group: "Connection", Order: 1.2,
            Description: "Returns the instrument to local (front panel) control when the connection closes.")]
        public bool SendLocalOnClose { get; set; } = true;
        #endregion

        #region Constructor
        public GenericAwg()
        {
            Name = "AWG";
            InitializeRepository();
        }
        #endregion

        #region Repository initialization
        private void InitializeRepository()
        {
            try
            {
                string pluginDir = Path.GetDirectoryName(typeof(GenericAwg).Assembly.Location);
                string folderPath = Path.Combine(pluginDir ?? AppDomain.CurrentDomain.BaseDirectory, "AwgModels");

                if (!Directory.Exists(folderPath))
                {
                    Log.Warning($"AwgModels folder not found: {folderPath}. Creating directory.");
                    Directory.CreateDirectory(folderPath);
                    return;
                }

                AwgScpiRepository.Initialize(folderPath);
            }
            catch (Exception ex)
            {
                Log.Error("Failed to initialize AWG Repository: " + ex.Message);
            }
        }
        #endregion

        #region Open / Close
        public override void Open()
        {
            base.Open();

            var definition = AwgScpiRepository.GetDefinition(Model);
            if (definition == null)
                throw new Exception($"Model '{Model}' not found in AwgModels folder.");

            var comm = definition.CommSettings;
            _successPrompt = comm?.SuccessPrompt;
            _commandErrorPrompt = comm?.CommandErrorPrompt;
            _executionErrorPrompt = comm?.ExecutionErrorPrompt;
            _hasPrompt = !string.IsNullOrEmpty(_successPrompt);
            _UseOpcSync = comm?.UseOpcSync ?? false;

            if (_hasPrompt)
            {
                QueryErrorAfterCommand = false;
                FlushOutputQueue();
            }

            if (SendRemoteOnOpen)
            {
                var cmd = definition.CommonCommands.RemoteCommand;
                if (!string.IsNullOrEmpty(cmd))
                {
                    Log.Info("Setting AWG to Remote mode.");
                    ExecuteCommand(cmd, expectQuery: false);
                }
            }

            Log.Info($"[Open] AWG '{Model}' ready.");
        }

        public override void Close()
        {
            _hasPrompt = false;
            if (SendLocalOnClose)
            {
                var cmd = AwgScpiRepository.GetDefinition(Model)?.CommonCommands.LocalCommand;
                if (!string.IsNullOrEmpty(cmd))
                {
                    Log.Info("Setting AWG to Local mode.");
                    ExecuteCommand(cmd, expectQuery: false);
                }
            }
            base.Close();
        }
        #endregion

        #region Channels

        /// <summary>Number of output channels of the selected model (XML ChannelCount, 1 if absent).</summary>
        public int GetChannelCount() =>
            Math.Max(1, AwgScpiRepository.GetDefinition(Model)?.CommonCommands.ChannelCount ?? 1);

        /// <summary>Number of channels supporting AM/FM/FSK/Sweep/Burst (XML ModChannelCount, same as ChannelCount if absent).</summary>
        public int GetModChannelCount()
        {
            int n = AwgScpiRepository.GetDefinition(Model)?.CommonCommands.ModChannelCount ?? 0;
            return n > 0 ? Math.Min(n, GetChannelCount()) : GetChannelCount();
        }

        /// <summary>Replaces {Channel} in a SCPI template. Templates without {Channel} are returned unchanged.</summary>
        public static string ApplyChannel(string template, int channel) =>
            string.IsNullOrEmpty(template) ? template : template.Replace("{Channel}", channel.ToString(CultureInfo.InvariantCulture));

        #endregion

        #region Execution helpers

        /// <summary>
        /// Sends a command and queries back to validate the instrument accepted it.
        /// Uses tolerance from XML for numeric comparisons.
        /// </summary>
        public bool ScpiCommandValidated(string setCommand, string validateQuery, string expectedValue, int channel = 1)
        {
            setCommand = ApplyChannel(setCommand, channel);
            validateQuery = ApplyChannel(validateQuery, channel);

            if (string.IsNullOrEmpty(setCommand)) return true;

            ExecuteCommand(setCommand, expectQuery: false);

            if (string.IsNullOrEmpty(validateQuery)) return true;

            TapThread.Sleep(250);
            string actual = ExecuteCommand(validateQuery, expectQuery: true);

            // Get tolerance from XML definition
            double tolerance = AwgScpiRepository.GetDefinition(Model)
                                   ?.CommonCommands.ValidationTolerance ?? 1e-4;

            bool match = ScpiHelper.ValuesMatch(expectedValue, actual, tolerance);
            if (!match)
            {
                Log.Error("Validation Failed — Cmd: {0} | Expected: {1} | Got: {2}",
                          setCommand, expectedValue, actual);
                return false;
            }

            Log.Info("Validation Passed for {0}", setCommand);
            return true;
        }

     

        public string ExecuteCommand(string command, bool expectQuery = false, int channel = 1)
        {
            command = ApplyChannel(command, channel);
            string response = null;

            if (expectQuery)
            {
                // Standard Query (e.g., FUNC? or FREQ?)
                // Trim removes the terminator (represented by '.' in your logs)
                response = ScpiQuery(command).Trim();
            }
            else
            {
                if (_UseOpcSync)
                {
                    // Chain with *OPC? to force the 33120A to stabilize
                    string syncCommand = $"{command};*OPC?";

                    try
                    {
                        // We use ScpiQuery because we expect the "1" response
                        string opcResponse = ScpiQuery(syncCommand).Trim();

                        if (opcResponse != "1")
                        {
                            Log.Warning("OPC Sync failed for command '{0}'. Received: '{1}'", command, opcResponse);
                        }
                    }
                    catch (TimeoutException) // Variable 'ex' removed as it was unused
                    {
                        Log.Error("Timeout waiting for *OPC? on command '{0}'. Check Communication settings.", command);
                        throw;
                    }
                }
                else
                {
                    // Standard mode: passing 'false' to checkErrors prevents 
                    // the base class from sending its own *OPC? automatically.
                    ScpiCommand(command, false);
                }
            }

            return response;
        }

        public void WaitForIdle()
        {

            try
            {
                string WaitCmd = "*OPC?";
                if (string.IsNullOrEmpty(WaitCmd)) return;

                string result = ExecuteCommand(WaitCmd, expectQuery: true);
                if (result?.Trim() != "1")
                    Log.Warning("AWG did not return '1' for OPC? — status uncertain.");
            }
            catch (Exception ex)
            {
                Log.Error($"WaitForIdle failed: {ex.Message}");
            }
        }
        #endregion

        #region Low-level IO

        /// <summary>
        /// Sends raw bytes directly to the instrument IO stream
        /// and reads back the *OPC? response already chained in the payload.
        /// </summary>
        public void RawWrite(byte[] data)
        {
            try
            {
                var io = ((IScpiInstrument)this).IO;
                int written = 0;
                io.Write(new ArraySegment<byte>(data), data.Length, ref written);
                Log.Debug($"RawWrite: {written} of {data.Length} bytes sent.");
            }
            catch (Exception ex)
            {
                Log.Error($"RawWrite failed: {ex.Message}");
                throw;
            }
        }



        /// <summary>
        /// Sends raw binary data to the instrument.
        /// Bypasses string encoding to prevent data corruption in IEEE 488.2 blocks.
        /// </summary>
        /// <param name="data">The byte array containing command, header, and binary data.</param>
        public void SendRawBytes(byte[] data)
        {
            if (data == null || data.Length == 0) return;

            try
            {
                var io = ((IScpiInstrument)this).IO;
                int bytesWritten = 0;
                var segment = new ArraySegment<byte>(data);

                // Standard IScpiIO.Write requires: Segment, Count, and a Ref for actual bytes written.
                io.Write(segment, data.Length, ref bytesWritten);

                if (bytesWritten != data.Length)
                {
                    Log.Warning("Binary Transfer Incomplete: Sent {0} of {1} bytes.", bytesWritten, data.Length);
                }
            }
            catch (Exception ex)
            {
                Log.Error("Fatal error during binary transfer: " + ex.Message);
                throw;
            }
        }

        private string ReadSinglePromptRaw()
        {
            try
            {
                var io = ((IScpiInstrument)this).IO;
                byte[] buffer = new byte[256];
                int bytesRead = 0;
                bool eoi = false;
                io.Read(new ArraySegment<byte>(buffer), buffer.Length, ref eoi, ref bytesRead);
                return bytesRead > 0 ? System.Text.Encoding.ASCII.GetString(buffer, 0, bytesRead).Trim() : null;
            }
            catch { return null; }
        }

        private void FlushOutputQueue()
        {
            int original = IoTimeout;
            IoTimeout = 200;
            for (int i = 0; i < 5; i++)
                if (ReadSinglePromptRaw() == null) break;
            IoTimeout = original;
            Log.Info("Flush Output Queue.");
        }
        #endregion
    }
}
