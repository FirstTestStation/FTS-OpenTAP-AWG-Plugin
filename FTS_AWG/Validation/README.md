# FTS_AWG Validation — ARB Waveform Files

These files are used by the **FTS_AWG Full Validation TapPlan** (Section 7 — ARB Write and Execute).

## File Summary

| File | Format | Points | Shape | DAC Range | Notes |
|------|--------|--------|-------|-----------|-------|
| `arb_sine_32pt.csv` | ASCII CSV, one value per line | 32 | Sine | ±2047 (12-bit) | Inline ASCII source |
| `arb_sine_128pt.csv` | ASCII CSV, one value per line | 128 | Sine | ±2047 (12-bit) | CSV file ASCII source |
| `arb_triangle_32pt.csv` | ASCII CSV, one value per line | 32 | Triangle | ±2047 (12-bit) | Binary-from-CSV source |
| `arb_square_32pt.csv` | ASCII CSV, one value per line | 32 | Square | ±2047 (12-bit) | Reference / spare |
| `arb_sine_32pt.bin` | IEEE 488.2 binary block, little-endian | 32 | Sine | ±2047 (12-bit) | Pre-built `.bin` file |
| `arb_triangle_32pt.bin` | IEEE 488.2 binary block, little-endian | 32 | Triangle | ±2047 (12-bit) | Pre-built `.bin` file |

## DAC Specification (Keysight 33120A)

| Parameter | Value |
|-----------|-------|
| DAC bits | 12 |
| DAC min | -2047 |
| DAC max | +2047 |
| Min points | 8 |
| Max points | 16384 |
| Byte order (default) | Little-Endian (NORM) |

## CSV Format

One integer DAC value per line. Blank lines and `#`-prefixed comments are ignored.

```
# Sine wave, 32 points, 12-bit DAC
0
399
783
...
```

## IEEE 488.2 Binary Block Format

```
#<n><bytecount><16-bit signed integers>
```

- `#` — literal header byte
- `<n>` — number of digits in `<bytecount>`
- `<bytecount>` — total number of data bytes (points × 2)
- Data — 16-bit signed integers, LSB first (little-endian for 33120A)

Example for 32 points → 64 bytes:
```
#264<64 bytes of 16-bit signed ints>
```

## Deployment

Copy all files to:
```
<OpenTAP install>\Packages\FTS_AWG\Validation\
```

Then open `FTS_AWG_Validation.TapPlan` in the OpenTAP Editor.

## Regenerating Files

```python
import math, struct

def gen_sine(n, dac_max=2047):
    return [round(dac_max * math.sin(2 * math.pi * i / n)) for i in range(n)]

def write_csv(pts, path):
    with open(path, "w") as f:
        for p in pts: f.write(f"{p}\n")

def write_bin_le(pts, path):
    data = b"".join(struct.pack("<h", p) for p in pts)
    header = f"#{len(str(len(data)))}{len(data)}".encode()
    with open(path, "wb") as f: f.write(header + data)

pts = gen_sine(32)
write_csv(pts, "arb_sine_32pt.csv")
write_bin_le(pts, "arb_sine_32pt.bin")
```
