# FTS_AWG

An [OpenTAP](https://www.opentap.io/) plugin providing test steps and instrument definitions for SCPI Arbitrary Waveform Generators. Designed for automated signal generation, stimulus configuration, and production test plans.

---

## Supported Instruments

| Model | Interface | Waveforms | XML Definition |
|---|---|---|---|
| Keysight / Agilent 33120A | RS-232 | Sine, Square, Triangle, Ramp, Noise, DC, Sinc, Neg Ramp, Exp Rise/Fall, Cardiac | `Keysight_33120A.xml` |

Adding support for a new model requires only a new XML definition file — no C# code changes.

---

## Features

All Test Steps required to control a supported AWG have been grouped under the **FTS_AWG** group in the OpenTAP Editor:

- **FTS_AWG**: Group of Test Steps to configure the AWG waveform, frequency, amplitude, and DC offset, control the output state, read back and validate configured parameters, and send or query any SCPI command directly.

---

## Test Steps Reference

### FTS_AWG

The FTS_AWG Test Steps provide full control of a SCPI-based Arbitrary Waveform Generator. A typical sequence starts with **AWG Function** to configure the waveform parameters, followed by **AWG Output** to enable the signal, and optionally **AWG Measure** to read back and validate what the instrument has accepted. **AWG Command** and **AWG Query** are available for direct SCPI access when finer control is needed.

| Step Name | Description |
|-----------|-------------|
| **AWG Function** | Configures the AWG waveform shape, frequency, amplitude, and DC offset. Each parameter can be individually enabled or disabled. This step must be placed before an **AWG Output** or **AWG Measure** step. |
| **AWG Output** | Enables or disables the AWG output terminal. Optionally queries the instrument to verify the output state and publishes the result. |
| **AWG Measure** | Reads back a configured parameter (Frequency, Amplitude, or DC Offset) from the instrument and validates the value against Low/High limits. Result is published. |
| **AWG Command** | Sends a SCPI command to the AWG. Supports predefined commands selected from a dropdown, custom commands typed directly, and parameterized commands with one or two value placeholders. An optional validation query can be sent after the command to verify the instrument accepted it. |
| **AWG Query** | Sends a SCPI query to the AWG and returns the response as an output parameter. Optionally validates that the response contains an expected substring and sets the step verdict accordingly. |

---

#### AWG Function — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| AWG | Reference to the `Basic AWG` instrument to configure. |

**Setup**

| Parameter | Description |
|-----------|-------------|
| Waveform | Waveform shape to generate (e.g., Sine, Square, Triangle). Available values are loaded from the instrument XML definition. |

**Frequency**

| Parameter | Default | Description |
|-----------|---------|-------------|
| Set Frequency | ✅ Enabled | Enable to send a frequency command to the instrument. |
| Frequency (Hz) | 1000 Hz | Output frequency in Hz. Valid range depends on the selected waveform (100 µHz to 15 MHz for Sine/Square). |

**Amplitude**

| Parameter | Default | Description |
|-----------|---------|-------------|
| Set Amplitude | ✅ Enabled | Enable to send an amplitude command to the instrument. |
| Amplitude (Vpp) | 1.0 Vpp | Peak-to-peak output voltage. Valid range: 10 mVpp to 10 Vpp into 50 Ω. |

**DC Offset**

| Parameter | Default | Description |
|-----------|---------|-------------|
| Set Offset | ☐ Disabled | Enable to send a DC offset command to the instrument. |
| DC Offset (V) | 0.0 V | DC offset voltage. The sum of (Amplitude/2 + \|Offset\|) must not exceed 5 V. |

---

#### AWG Output — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| AWG | Reference to the `Basic AWG` instrument to control. |

**Output Control**

| Parameter | Description |
|-----------|-------------|
| Action | `Enable` — turns the output ON. `Disable` — turns the output OFF. |
| Verify Output State | When enabled, queries the instrument after the command to confirm the output state. Result is published as Pass or Fail. |

---

#### AWG Measure — Parameters

**Hardware**

| Parameter | Description |
|-----------|-------------|
| AWG | Reference to the `Basic AWG` instrument to read from. |
| Measure | Selects which parameter to read back: `Frequency` (Hz), `Amplitude` (Vpp), or `Offset` (V). |

**Limits**

| Parameter | Description |
|-----------|-------------|
| Low Limit | Minimum acceptable value. Step verdict is `Fail` if the reading is below this value. |
| High Limit | Maximum acceptable value. Step verdict is `Fail` if the reading is above this value. |

**Output**

| Parameter | Description |
|-----------|-------------|
| Measured Value | Output — numeric reading returned by the instrument. |
| Measured Unit | Output — engineering unit of the reading (`Hz`, `Vpp`, or `V`). |

---

#### AWG Command — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| AWG | Reference to the `Basic AWG` instrument to communicate with. |

**Command**

| Parameter | Description |
|-----------|-------------|
| Command | Select a predefined command from the instrument XML definition. Auto-fills the SCPI Command field. |
| SCPI Command | The SCPI string to send. Auto-filled from the predefined selection, or enter a custom command directly. |

**Command w/ Parameter**

| Parameter | Description |
|-----------|-------------|
| Command w/ Parameter | Select a parameterized command from the instrument XML definition. A value field appears for each placeholder. |
| SCPI Template | Read-only template showing `{Value}` / `{Value1}` / `{Value2}` placeholders. Auto-filled from the selection. |
| Parameter Value | Value substituted into the `{Value}` or `{Value1}` placeholder. |
| Parameter Value 2 | Value substituted into the `{Value2}` placeholder. Only visible for two-parameter commands. |

**Validation**

| Parameter | Description |
|-----------|-------------|
| Validate? | When enabled, sends a follow-up query after the command to verify the instrument accepted it. |
| Predefined Query | Select a predefined query from the instrument XML definition for validation. |
| Validation Query | SCPI query to verify state. Auto-filled from the predefined selection, or enter a custom query. |
| Expected Response | Expected string from the validation query. Step verdict is set to `Pass` or `Fail` based on the comparison. |

---

#### AWG Query — Parameters

**Resources**

| Parameter | Description |
|-----------|-------------|
| AWG | Reference to the `Basic AWG` instrument to query. |

**Command**

| Parameter | Description |
|-----------|-------------|
| Predefined Query | Select a predefined query from the instrument XML definition. Auto-fills the SCPI Query field. |
| SCPI Query | The SCPI query to send. Auto-filled from the predefined selection, or enter a custom query directly. |

**Verdict Logic**

| Parameter | Description |
|-----------|-------------|
| Check Response? | When enabled, compares the response against the expected substring and sets the step verdict. |
| Expected Substring | Validation passes if this string is found anywhere in the response. |

**Output**

| Parameter | Description |
|-----------|-------------|
| Response Output | Output — the raw string returned by the AWG, available for use in subsequent steps. |

---

## Instrument Driver — Basic AWG

The `Basic AWG` instrument driver is the SCPI communication layer shared by all test steps.

| Parameter | Description |
|-----------|-------------|
| AWG Model | The exact model name (e.g., `33120A`) used to look up command definitions in the XML repository. |
| Send Remote on Open | When enabled, puts the instrument into remote control state when the connection opens (`SYST:REM`). |
| Send Local on Close | When enabled, returns the instrument to local (front panel) control when the connection closes (`SYST:LOC`). |

---

## Project Structure

```
FTS_AWG/
├── FTS_AWG.csproj
├── AwgDataModels.cs         — Data model classes (AwgDefinition, AwgWaveform, AwgCommand, etc.)
├── AwgScpiRepository.cs     — XML loader — parses instrument definitions at runtime
├── BaseAwgTestStep.cs       — Base class with result publishing helpers
├── GenericAwg.cs            — Instrument driver (ScpiInstrument)
├── AwgFunction.cs           — Configure waveform, frequency, amplitude, DC offset
├── AwgOutput.cs             — Enable / disable output with optional verification
├── AwgMeasure.cs            — Read back parameter with Low/High limits check
├── AwgCommand.cs            — Send any SCPI command (predefined, custom, or parameterized)
├── AwgQuery.cs              — Send any SCPI query with optional response validation
├── README.md
└── AwgModels/
    └── Keysight_33120A.xml  — Keysight 33120A instrument definition
```

---

## XML Instrument Definition

Each instrument is defined in a single XML file placed in the `AwgModels/` folder. The driver loads all XML files at runtime — no hardcoded paths.

### Structure Overview

```xml
<AwgModels>
  <Awg Model="33120A">

    <CommunicationSettings>
      <SuccessPrompt></SuccessPrompt>        <!-- Leave empty if model uses no prompt -->
    </CommunicationSettings>

    <CommonCommands>
      <OutputOnCommand>OUTP ON</OutputOnCommand>
      <OutputOffCommand>OUTP OFF</OutputOffCommand>
      <OutputQuery>OUTP?</OutputQuery>
      <FunctionCommand>FUNC {Waveform}</FunctionCommand>
      <FunctionQuery>FUNC?</FunctionQuery>
      <FrequencyCommand>FREQ {Value}</FrequencyCommand>
      <FrequencyQuery>FREQ?</FrequencyQuery>
      <AmplitudeCommand>VOLT {Value}</AmplitudeCommand>
      <AmplitudeQuery>VOLT?</AmplitudeQuery>
      <OffsetCommand>VOLT:OFFS {Value}</OffsetCommand>
      <OffsetQuery>VOLT:OFFS?</OffsetQuery>
      <RemoteCommand>SYST:REM</RemoteCommand>
      <LocalCommand>SYST:LOC</LocalCommand>
      <WaitCommand>*OPC?</WaitCommand>
    </CommonCommands>

    <Waveforms>
      <Waveform Name="Sine" ScpiValue="SIN" Unit="Hz"
                FreqMin="100E-6" FreqMax="15E6"
                AmpMin="0.01"   AmpMax="10.0" />
      ...
    </Waveforms>

    <Commands>
      <Command Name="*RST" Scpi="*RST" Description="Reset to factory defaults" />
      ...
    </Commands>

    <CommandsWithParam>
      <Command Name="FREQ" Scpi="FREQ {Value}"
               Description="Set frequency (Hz)" ParamLabel="Frequency (Hz)" />
      ...
    </CommandsWithParam>

    <Queries>
      <Query Name="FUNC?" Scpi="FUNC?" Description="Query active waveform function" />
      ...
    </Queries>

  </Awg>
</AwgModels>
```

---

## Build

### Prerequisites
- .NET 6+
- OpenTAP 9.x

### Build the Plugin

```bash
dotnet build -c Release
```

### Create the OpenTAP Package

```bash
tap package create package.xml
```

### Install

```bash
tap package install FTS_AWG.TapPackage
```

---

## Adding a New Instrument Model

1. Create a new XML file in `AwgModels/` following the structure above.
2. Set the `Model` attribute on the `<Awg>` element to the exact model string.
3. Define `CommonCommands`, `Waveforms`, `Commands`, `CommandsWithParam`, and `Queries`.
4. Add the file to `package.xml` under `<Files>`.

No C# code changes required.

---

## License

MIT License — see [`LICENSE`](LICENSE) for details.
