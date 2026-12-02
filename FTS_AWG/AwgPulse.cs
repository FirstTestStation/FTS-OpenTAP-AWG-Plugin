using OpenTap;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Xml.Serialization;

namespace FTS_AWG
{
    [Display("AWG Pulse", Groups: new[] { "FTS_AWG", "Advanced" },
        Description: "Configures pulse waveform output on the AWG. " +
                     "Note: Parameters (Period, Width, Delay, etc.) are context-aware; " +
                     "they will only appear in this list if the corresponding SCPI command " +
                     "is defined in the instrument's XML configuration file.")]
    public class AwgPulse : BaseAwgTestStep
    {
        #region Properties

        private GenericAwg _awg;

        private AwgDefinition GetDef() => AwgScpiRepository.GetDefinition(Awg?.Model);
        [Display("AWG", Group: "Hardware", Order: 1, Description: "Reference to the AWG instrument.")]
        public override GenericAwg Awg
        {
            get => _awg;
            set
            {
                _awg = value;
                OnPropertyChanged(nameof(IsMultiChannel));
                // Force le rafraîchissement des conditions d'affichage
                OnPropertyChanged(nameof(IsPeriodSupported));
                OnPropertyChanged(nameof(IsWidthSupported));
                OnPropertyChanged(nameof(IsDelaySupported));
                OnPropertyChanged(nameof(IsPolaritySupported));
                OnPropertyChanged(nameof(IsDutyCycleSupported));
            }
        }

        #region Visibility Helpers (Hidden)

        [Browsable(false)]
        public bool IsPeriodSupported => Awg != null && !string.IsNullOrEmpty(AwgScpiRepository.GetDefinition(Awg.Model)?.CommonCommands.PulsePeriodCommand);

        [Browsable(false)]
        public bool IsWidthSupported => Awg != null && !string.IsNullOrEmpty(AwgScpiRepository.GetDefinition(Awg.Model)?.CommonCommands.PulseWidthCommand);

        [Browsable(false)]
        public bool IsDelaySupported => Awg != null && !string.IsNullOrEmpty(AwgScpiRepository.GetDefinition(Awg.Model)?.CommonCommands.PulseDelayCommand);

        [Browsable(false)]
        public bool IsPolaritySupported => Awg != null && !string.IsNullOrEmpty(AwgScpiRepository.GetDefinition(Awg.Model)?.CommonCommands.PulsePolarityCommand);

        [Browsable(false)]
        public bool IsDutyCycleSupported => Awg != null && !string.IsNullOrEmpty(AwgScpiRepository.GetDefinition(Awg.Model)?.CommonCommands.PulseDutyCycleCommand);

        #endregion

        [Display("Period (s)", Group: "Pulse Parameters", Order: 2)]
        [Unit("s")]
        [EnabledIf(nameof(IsPeriodSupported), true, HideIfDisabled = true)]
        public double Period { get; set; } = 0.001;

        [Display("Width (s)", Group: "Pulse Parameters", Order: 3)]
        [Unit("s")]
        [EnabledIf(nameof(IsWidthSupported), true, HideIfDisabled = true)]
        public double Width { get; set; } = 0.0001;

        [Display("Delay (s)", Group: "Pulse Parameters", Order: 4)]
        [Unit("s")]
        [EnabledIf(nameof(IsDelaySupported), true, HideIfDisabled = true)]
        public double Delay { get; set; } = 0.0;

        [Browsable(false)] public string PolarityAlias { get; set; } = "";

        [Display("Polarity", "Select the pulse signal polarity (Normal/Inverted).", Group: "Pulse Parameters", Order: 5)]
        [EnabledIf(nameof(IsPolaritySupported), true, HideIfDisabled = true)]
        [AvailableValues(nameof(AvailablePolarities))]
        [Browsable(true)] // XmlIgnore hides a setting from the editor unless Browsable(true) is explicit
        [XmlIgnore]
        public string PolarityName
        {
            get => AwgScpiRepository.FindItem(GetDef()?.Polarities, PolarityAlias)?.Name ?? PolarityAlias;
            set => PolarityAlias = AwgScpiRepository.ToAlias(GetDef()?.Polarities, i => i.Name, i => i.Alias, value);
        }

        [Browsable(false)]
        public List<string> AvailablePolarities =>
            AwgScpiRepository.GetDefinition(Awg?.Model)?.Polarities.Select(p => p.Name).ToList()
            ?? new List<string>();

        [Display("Duty Cycle (%)", Group: "Pulse Parameters", Order: 6)]
        [EnabledIf(nameof(IsDutyCycleSupported), true, HideIfDisabled = true)]
        public double DutyCycle { get; set; } = 50.0;

        #endregion

        #region Run

        public override void Run()
        {
            if (Awg == null) throw new ArgumentNullException("AWG instrument not assigned.");
            if (!CheckChannel()) return;

            var def = AwgScpiRepository.GetDefinition(Awg.Model)
                ?? throw new Exception($"No definition found for model '{Awg.Model}'.");

            var cc = def.CommonCommands;

            // Resolve the polarity alias on this AWG BEFORE sending anything
            if (IsPolaritySupported && !string.IsNullOrEmpty(PolarityAlias)
                && AwgScpiRepository.FindItem(def.Polarities, PolarityAlias) == null)
            {
                Log.Error($"Polarity '{PolarityAlias}' is not available on {Awg.Model}.");
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            var msgParts = new List<string>();

            // --- Construction dynamique du message de log ---
            if (IsPeriodSupported) msgParts.Add($"Period: {Period} s");
            if (IsWidthSupported) msgParts.Add($"Width: {Width} s");
            if (IsDelaySupported && Delay > 0) msgParts.Add($"Delay: {Delay} s");

            if (IsPolaritySupported && !string.IsNullOrEmpty(PolarityAlias))
                msgParts.Add($"Polarity: {PolarityName}");

            if (IsDutyCycleSupported) msgParts.Add($"DutyCycle: {DutyCycle}%");

            Log.Info("Configuring Pulse — " + string.Join(", ", msgParts));

            // --- Validation ---
            if (IsWidthSupported && IsPeriodSupported && Width >= Period)
            {
                Log.Error($"Pulse Width ({Width} s) must be less than Period ({Period} s).");
                UpgradeVerdict(Verdict.Fail);
                return;
            }

            // --- Execution des commandes SCPI ---

            // 1. Function PULSE
            if (!string.IsNullOrEmpty(cc.PulseFuncCommand))
            {
                if (!string.IsNullOrEmpty(cc.PulseFuncQuery))
                    Validated(cc.PulseFuncCommand, cc.PulseFuncQuery, "PULS");
                else
                    Awg.ScpiCommand(cc.PulseFuncCommand);
            }

            // 2. Period
            if (IsPeriodSupported)
            {
                string pStr = Period.ToString("F9", System.Globalization.CultureInfo.InvariantCulture);
                Validated(cc.PulsePeriodCommand.Replace("{Value}", pStr), cc.PulsePeriodQuery, pStr);
            }

            // 3. Width
            if (IsWidthSupported)
            {
                string wStr = Width.ToString("F9", System.Globalization.CultureInfo.InvariantCulture);
                Validated(cc.PulseWidthCommand.Replace("{Value}", wStr), cc.PulseWidthQuery, wStr);
            }

            // 4. Delay
            if (IsDelaySupported && Delay > 0)
            {
                string dStr = Delay.ToString("F9", System.Globalization.CultureInfo.InvariantCulture);
                Validated(cc.PulseDelayCommand.Replace("{Value}", dStr), cc.PulseDelayQuery, dStr);
            }

            // 5. Polarity
            if (IsPolaritySupported && !string.IsNullOrEmpty(PolarityAlias))
            {
                var polItem = AwgScpiRepository.FindItem(def.Polarities, PolarityAlias);
                if (polItem != null)
                {
                    // Replaces {Value} with the ScpiValue from XML (e.g., "NORM" or "INV")
                    Validated(
                        cc.PulsePolarityCommand.Replace("{Value}", polItem.ScpiValue),
                        cc.PulsePolarityQuery,
                        polItem.ScpiValue
                    );
                }
            }


            // 6. Duty Cycle
            if (IsDutyCycleSupported)
            {
                string dcStr = DutyCycle.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
                Validated(cc.PulseDutyCycleCommand.Replace("{Value}", dcStr), cc.PulseDutyCycleQuery, dcStr);
            }

            Log.Info("Pulse configured successfully.");
            UpgradeVerdict(Verdict.Pass);
        }

        #endregion
    }
}