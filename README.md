# FTS_AWG OpenTAP Plugin 800-1110-xxx

An [OpenTAP](https://www.opentap.io/) plugin providing test steps and instrument definitions for SCPI Arbitrary Waveform Generators. Designed for automated signal generation, stimulus configuration, and production test plans.

---

## Supported Instruments

| Model | Interface | Channels | Waveforms | Validation status |
|---|---|---|---|---|
| Keysight / Agilent 33120A | RS-232 | 1 | Sine, Square, Triangle, Ramp, Noise, DC, Sinc, Neg Ramp, Exp Rise/Fall, Cardiac | Verified |
| Tektronix AFG1022 | USB (VISA, USB-TMC) | 2 (AM, FM, FSK, Sweep and Burst on channel 1 only) | Sine, Square, Pulse, Ramp, Noise, Triangle, DC, Sinc, Neg Ramp, Exp Rise/Fall, Cardiac, Custom ARB | Simulated |
| Tektronix AFG1062 | USB (VISA, USB-TMC) | 2 | Same as AFG1022 | Simulated|

See *Validation status* below for the meaning of each status.

The two Tektronix models are defined in one file, `Tektronix_AFG1000.xml`, as two `<Awg>` entries.

Adding support for a new model requires only a new XML definition file — no C# code changes.

---

## Test Steps

The plugin exposes five test steps in the **FTS_AWG** group within the OpenTAP Editor. A typical sequence starts with **AWG Function** to configure the waveform, followed by **AWG Output** to enable the signal, and optionally **AWG Measure** to read back and validate what the instrument has accepted. **AWG Command** and **AWG Query** give direct SCPI access.

All steps use the `Basic AWG` instrument driver (see *Instrument Driver* below) through their **AWG** property.

### Channel

On models with several channels (AFG1022, AFG1062), the steps show a **Channel** drop-down in the *Hardware* group. It does not appear for single-channel models such as the 33120A. The selected channel replaces `{Channel}` in the SCPI of the XML definition (see *Channels* below).

| Rule | Detail |
|---|---|
| Default | Channel 1. TapPlans saved before multi-channel support load unchanged. |
| Range | 1 to the number of channels of the model. Steps that configure AM, FM, FSK, Sweep or Burst are limited to the channels that support them (channel 1 only on the AFG1022). |
| Invalid channel | The step fails before sending anything if the channel does not exist on the selected AWG (for example when a TapPlan is moved to a single-channel model). |
| Results | Results of channel 1 keep the plain parameter name, identical on every AWG. Other channels are suffixed, for example `Frequency CH2`. |

### `AWG Function` — Configure Waveform
Configures the waveform shape, frequency, amplitude, and DC offset. Each parameter can be individually enabled or disabled. Must precede an `AWG Output` or `AWG Measure` step.

| Property | Description |
|---|---|
| Waveform | Waveform shape (Sine, Square, Triangle, ...) — list populated from the XML definition |
| Set Frequency / Frequency (Hz) | Enable to send the frequency command (default 1000 Hz). Valid range depends on the model and the waveform (33120A: 100 µHz to 15 MHz for Sine/Square; AFG1022: 1 µHz to 25 MHz for Sine; AFG1062: 1 µHz to 60 MHz for Sine) |
| Set Amplitude / Amplitude (Vpp) | Enable to send the amplitude command (default 1.0 Vpp). Valid range into 50 Ω: 10 mVpp to 10 Vpp (33120A), 1 mVpp to 10 Vpp (AFG1000) |
| Set Offset / DC Offset (V) | Disabled by default (0.0 V). On the 33120A, Amplitude/2 + \|Offset\| must not exceed 5 V |

### `AWG Output` — Enable / Disable Output
Turns the output terminal ON or OFF. Optionally queries the instrument to verify the output state.

| Property | Description |
|---|---|
| Action | `Enable` turns the output ON, `Disable` turns it OFF |
| Verify Output State | Query the instrument after the command and set Pass or Fail |

### `AWG Measure` — Read Back and Validate
Reads back a configured parameter from the instrument and applies pass/fail limits.

| Property | Description |
|---|---|
| Measure | `Frequency` (Hz), `Amplitude` (Vpp), or `Offset` (V) |
| Low Limit | Minimum acceptable value |
| High Limit | Maximum acceptable value |
| Measured Value | Output — numeric reading returned by the instrument |
| Measured Unit | Output — engineering unit of the reading (`Hz`, `Vpp`, or `V`) |

### `AWG Command` — Send SCPI Command
Sends a SCPI command to the instrument. Three input modes:

| Mode | How to use |
|---|---|
| **Predefined** | Select from dropdown — list populated from `<Commands>` in the XML definition |
| **Custom** | Type any SCPI string directly into the command field |
| **Parameterized** | Select from `<CommandsWithParam>` — value fields appear for `{Value}` / `{Value1}` / `{Value2}` placeholders |

Optional validation: after sending the command, a follow-up query can be sent and its response compared against an expected value. The step verdict is set to `Pass` or `Fail` accordingly.

| Property | Description |
|---|---|
| Validate? | Send a follow-up query after the command |
| Predefined Query / Validation Query | Query selected from the XML definition, or a custom query |
| Expected Response | Expected string from the validation query |

The *Actual SCPI* field shows the SCPI that will really be sent, with `{Channel}` already replaced.

### `AWG Query` — Send SCPI Query
Sends a SCPI query and returns the response. Optionally validates the response.

| Property | Description |
|---|---|
| Predefined Query | Select from `<Queries>` in the XML definition |
| SCPI Query | Auto-filled from selection, or enter a custom query |
| Check Response? | Enable to compare the response against an expected substring |
| Expected Substring | Validation passes if this string is found anywhere in the response |
| Response Output | Output — the raw string returned by the instrument |

### Instrument Driver — Basic AWG

The `Basic AWG` instrument is the SCPI communication layer shared by all test steps.

| Property | Description |
|---|---|
| AWG Model | Exact model name (e.g. `33120A`, `AFG1022`, `AFG1062`) used to look up the command definitions in the XML repository |
| Send Remote on Open | Put the instrument in remote state when the connection opens (`SYST:REM` on the 33120A). Skipped when the XML defines no remote command, as on the AFG1000 |
| Send Local on Close | Return the instrument to local (front panel) control when the connection closes (`SYST:LOC` on the 33120A). Skipped when the XML defines no local command, as on the AFG1000 |

---

## Installation

To install the `FTS_AWG` plugin, two methods are available: download the TapPackage from the **Releases** section of this repository, or, if modifications are required, clone the repository and build it.

### Method 1: Download from Releases

1. **Download the Package**:
    - Go to the [Releases](https://github.com/FirstTestStation/FTS-OpenTAP-AWG-Plugin/releases) section of the repository.
    - Download the latest `FTS_AWG.<version>.TapPackage` file from the **Assets** list.

2. **Install the Package using the OpenTAP Package Manager**:
    - Launch the OpenTAP Package Manager.
    - Click on the **`+`** button to open the file explorer, navigate to the downloaded file, and select the **TapPackage** to install.
    - Once the installation is complete, close the Package Manager.

### Method 2: Clone and Build

1. **Clone the Repository**:
    ```sh
    git clone https://github.com/FirstTestStation/FTS-OpenTAP-AWG-Plugin.git
    ```

2. **Build and Pack** the project in Visual Studio (see the *Build* section).

3. **Install the Package using the OpenTAP Package Manager**:
    - Launch the OpenTAP Package Manager.
    - Click on the **`+`** button to open the file explorer, navigate to the cloned directory (`bin/release/*.TapPackage`), and select the **TapPackage** to install.
    - Once the installation is complete, close the Package Manager.

---


## Validation

The OpenTAP plugin test steps have been verified by running a validation TapPlan. No other instrument was required to perform the validation.

The validation of the test steps does not verify the functionality of the instrument; it only verifies that the test steps execute the commands and provide the expected answers.

The validation TapPlan must not be considered a selftest of the instrument.

The package ships the validation plans, the bench settings they need and the log of the validation run. They are installed under `Packages/FTS_AWG/Validation/` (the log is in the `Logs/` sub-folder).

| File | Purpose | Status |
|---|---|---|
| `Keysight_33120A_Validation.TapPlan` | Validation plan for the Keysight 33120A | Verified |
| `AWG.TapSettings` | Bench settings: the AWG instrument entry named `AWG` that the plans reference | — |
| `Logs/Keysight_33120A-<date>.txt` | Log of the validation run on the real Keysight 33120A, kept as the evidence behind the **Verified** status | — |

### Validation status

Each validation plan and each supported instrument has one of three statuses:

| Status | Meaning |
|---|---|
| **Verified** | The validation TapPlan was run against the real instrument and every step ended with a **PASS** verdict. |
| **Simulated** | The validation TapPlan was run against a simulated instrument only [FTS Simulator](https://github.com/FirstTestStation/FTS_Simulator). Not yet run against the real instrument, and a **PASS** on each step is not guaranteed. |
| **Not Tested** | No validation TapPlan has been run for this instrument. |

The status is shown in three places: the *Validation status* column of *Supported Instruments*, the *Status* column above, and the name of the root step of the TapPlan, for example `Keysight 33120A [Verified]`.

> **Note:** There is no validation plan yet for the Tektronix AFG1022 and AFG1062. Their XML definition is built from the AFG1000 Programmer Manual and has not been validated on hardware.

> **Note:** A physical or simulated AWG needs to be present to run the validation plan. With a simulated instrument, a **PASS** on each test step is not guaranteed.


### Preparation

Before running a validation plan, the instrument must be defined in **Keysight Connection Expert**:

1. Connect the AWG to the computer (RS-232).
2. Open **Keysight Connection Expert** and check that the instrument is detected under *Devices and Interfaces*, with its communication settings matching the instrument configuration.
3. Define the alias **`Awg`** for the instrument address. This is the address name already selected in the imported `AWG.TapSettings`, so the plans work without any change in the instrument settings. In Keysight Connection Expert, the alias is set in the instrument properties as the VISA alias.
4. Test the communication with **Interactive IO**: send the `*IDN?` query and check that the instrument returns its identification string.

> **Note:** Connection Expert is used here as an example. Any other tool that can define the resource and test the communication can be used instead, such as NI-MAX or a Python script (for example with PyVISA).

If the instrument is not defined, or if its name differs from the one in the bench settings, the plugin cannot open the connection and the validation plan will fail on the first step. To use another name, select it in the instrument settings after the import (see below).

### Using them

1. Import `AWG.TapSettings` from the Bench Settings window (*Settings → Bench*, **Import**), or recreate the instrument there and name it `AWG`.
2. In the instrument settings, check that the address matches the alias defined in Keysight Connection Expert, or select the model (`33120A`) and the alias of your own instrument.
3. Load the validation plan in the OpenTAP Editor: select **File → Open** (or `Ctrl+O`), go to the `Packages/FTS_AWG/Validation/` folder of the OpenTAP installation, and open `Keysight_33120A_Validation.TapPlan`.
4. Check that each step shows the `AWG` instrument without a warning icon. If a step shows a warning, the instrument was not found in the bench settings (see step 1).
5. Click **Run** to start the plan and check that every step ends with a **PASS** verdict.

---

## XML Instrument Definition

Each instrument is described by one XML file in the `AwgModels/` folder. The driver loads it at runtime, so the instrument behaviour is **configurable without touching the C# code**: edit the XML, rebuild the package, and the change is available in the test steps.

A file can contain several `<Awg>` entries, which is how `Tektronix_AFG1000.xml` describes both the AFG1022 and the AFG1062.

An XML file can define:

- **Model:** the exact model string, matched against the **AWG Model** property of the instrument driver.
- **Communication:** the prompt the instrument returns after a successful command (left empty if the model uses none) and whether `*OPC?` is used to synchronise commands (`UseOpcSync`).
- **Common commands:** output on/off and query, function, frequency, amplitude and offset commands and queries, remote/local commands, and the wait command.
- **Channels:** `ChannelCount` and `ModChannelCount` (see *Channels* below).
- **Waveforms:** the waveforms offered in `AWG Function`, each with its SCPI value, unit, and frequency and amplitude limits.
- **Commands, parameterized commands and queries:** any SCPI command or query of the instrument can be added to the XML. They then appear in the predefined lists of `AWG Command` and `AWG Query`, so new SCPI commands can be exposed without writing code.

Common commands use the placeholders `{Waveform}`, `{Value}` and `{Channel}`; parameterized commands use `{Value}`, `{Value1}` and `{Value2}` in their SCPI string. In `AWG Command`, one input field appears per placeholder.

An entry the instrument does not support is left empty (for example `SyncOnCommand` on the AFG1000), or omitted from the lists. The matching property is then hidden in the test steps.

### Aliases

Every selectable entry of the XML carries an **`Alias`**:

| Attribute | Role |
|---|---|
| `Alias` | Standard, AWG-independent name. **This is the value stored in the TapPlan.** |
| `Name` | Label of the instrument-specific entry (display only). |
| `ScpiValue` / `Scpi` | What is actually sent to the instrument. Each XML maps the alias to its own SCPI. |

Aliases are defined for waveforms, modulation sources (AM, FM, FSK), internal modulation functions, burst modes and sources, sweep spacings, trigger sources, output loads, `<Commands>`, `<CommandsWithParam>` and `<Queries>`.

The same alias can therefore hide different SCPI on each model:

```xml
<!-- Keysight_33120A.xml -->
<Waveform Name="Noise" Alias="Noise" ScpiValue="NOIS" ... />
<Waveform Name="Exp Fall" Alias="ExpFall" ScpiValue="EXP_FALL" ... />
<Source Name="Bus" Alias="Bus" ScpiValue="BUS" Description="Remote command trigger" />
<Load Name="High-Z" Alias="HighZ" ScpiValue="INF" Response="9.90000E+37" ... />
<Command Name="FREQ" Alias="Frequency" Scpi="FREQ {Value}" ... />

<!-- Tektronix_AFG1000.xml -->
<Waveform Name="Noise" Alias="Noise" ScpiValue="PRN" ... />
<Waveform Name="Exp Fall" Alias="ExpFall" ScpiValue="ExpDecay" ... />
<Source Name="Manual" Alias="Bus" ScpiValue="MAN" Description="Manual trigger, software trigger with *TRG" />
<Load Name="High-Z" Alias="HighZ" ScpiValue="INF" Response="9.9E+37" ... />
<Command Name="FREQ" Alias="Frequency" Scpi="SOUR{Channel}:FREQ {Value}" ... />
```

A TapPlan saved with one AWG can therefore run on another one without edits, as long as the alias exists in the XML of the target model. If it does not, the step fails with a clear message before sending any SCPI. Alias names must not be changed once TapPlans use them.

### Channels

`{Channel}` in a `Scpi` or `Command` template is replaced by the **Channel** selected in the test step (SCPI `SOUR{Channel}:`, `OUTP{Channel}:`). The Channel drop-down appears only if the model declares several channels in `<CommonCommands>`:

| Element | Role |
|---|---|
| `ChannelCount` | Number of output channels (default `1` when absent, e.g. 33120A). |
| `ModChannelCount` | Channels supporting AM, FM, FSK, Sweep and Burst (`0` or absent = same as `ChannelCount`). `1` on the AFG1022, `2` on the AFG1062. |

Commands that do not depend on a channel (`*RST`, `*SAV`, `*RCL`, `DATA:*` for the arbitrary waveform memory) do not use `{Channel}`.

---

## Build

### Prerequisites
- Visual Studio 2022 or later with the .NET 9 SDK (`net9.0-windows`)
- OpenTAP 9.x (restored automatically through the `OpenTAP` NuGet package)
- Git, with the full history and the tags of the repository (no shallow clone)

### Versioning

The package version is computed by OpenTAP's *Git assisted versioning*:

- `package.xml` uses `Version="$(GitVersion)"`, and the DLL receives the same version.
- The `.gitversion` file at the root of the repository sets the first three numbers:
  ```
  version = 1.0.0
  ```
- The rest comes from the Git history:

| Build from | Resulting version |
|---|---|
| Commit with an **annotated tag** `vX.Y.Z` | `X.Y.Z` (release) |
| Branch `main` / `master` / `develop`, no tag | `X.Y.Z-beta.N+<hash>` |
| Any other branch | `X.Y.Z-alpha.N.M+<hash>.<branch>` |

Only **annotated** tags are recognized.

To preview the version, run from the project output folder (`FTS_AWG\bin\Release`):

```powershell
.\tap sdk gitversion
```

### Build and Pack (Visual Studio)

1. Check the version with `.\tap sdk gitversion`.
2. Set the configuration to **Release** (the package is only created in Release).
3. In Solution Explorer, right-click the project and select **Pack**.

This produces `FTS_AWG.<version>.TapPackage` containing the DLL, the XML definition files (`AwgModels/`) and the validation files (`Validation/`: TapPlans and `AWG.TapSettings`).

### Releasing a new version

1. Update `version` in `.gitversion` if the number changes, then commit all changes.
2. Create and push an annotated tag:
   ```sh
   git tag -a v1.0.0 -m "version 1.0.0"
   git push origin v1.0.0
   ```
3. Check that `.\tap sdk gitversion` returns exactly `1.0.0`, then build in **Release** and pack.
4. Attach the `.TapPackage` to a GitHub release.

> **Warning:** Never move or reuse a tag after a package has been published. Fix the problem in a new patch version instead.

## Adding a New Instrument Model

1. Create a new XML file in `AwgModels/` following the structure above.
2. Set the `Model` attribute on the `<Awg>` element to the exact model string. Several `<Awg>` entries can share one file.
3. Define `CommonCommands`, `Waveforms`, `Commands`, `CommandsWithParam`, and `Queries`.
4. Reuse the existing **aliases** (see *Aliases*) so that TapPlans stay portable between models. Map each alias to the SCPI of the new instrument.
5. For a multi-channel instrument, write `{Channel}` in the SCPI and set `ChannelCount` (and `ModChannelCount` if some functions are limited).
6. Add the file to `package.xml` under `<Files>` if it is not already covered by a wildcard.
7. Optionally add a validation plan in `Validation/`.

No C# code changes required.

---

## License

MIT License — see [`LICENSE`](LICENSE) for details.