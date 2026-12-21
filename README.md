# Hasher

A fast, portable Windows hash calculator — the functional equivalent of the
classic SlavaSoft **HashCalc**, rebuilt for modern Windows as a single-file
executable.

Hash text, raw hex bytes, or any file with multiple algorithms in a single
pass, with optional HMAC support. No installer, no dependencies, no .NET
runtime required.

---

## Features

- **Three input modes** — Text (UTF-8), Hex bytes, or File
- **Nine algorithms** — MD5, SHA-1, SHA-256, SHA-384, SHA-512, SHA3-256,
  SHA3-512, CRC32, Adler32
- **Multi-algorithm in one pass** — check as many algorithms as you like;
  a file is read **once** and every selected hash is computed simultaneously
- **HMAC** — keyed hashing for MD5, SHA-1, SHA-256, SHA-384, SHA-512
- **Drag and drop** — drop a file anywhere on the window
- **One-click copy** — double-click any result to copy it, or "Copy All"
  to copy every algorithm's digest
- **Portable** — one `Hasher.exe`, no installation, no runtime dependency
- **Native Windows UI** — WinForms, DPI-aware, resizable

---

## Screenshots


![Hasher main window](docs/screenshot.png)


---

## Download

Grab the latest `Hasher.exe` from the
[**Releases**](../../releases/latest) page.

| Platform | File | Size |
|---|---|---|
| Windows 10/11, x64 | `Hasher.exe` | ~70 MB |

The executable is **self-contained** — copy it anywhere and double-click.
No installer, no Visual C++ redistributable, no .NET Desktop Runtime needed.

> **First launch note:** Windows may extract the bundled native libraries to
> `%TEMP%\.net\Hasher\` once. This is normal for self-contained .NET
> single-file apps; subsequent launches are fast.

---

## Usage

1. **Choose a data format** at the top:
   - **Text** — type or paste text; hashed as UTF-8
   - **Hex** — enter hex bytes, e.g. `48 65 6C 6C 6F` or `48656c6c6f`
   - **File** — click *Browse…* or drag a file onto the window
2. **Check the hash functions** you want (multi-select supported)
3. Optionally enable **HMAC** and enter a key
4. Click **Calculate** (or press **Enter**)
5. Results appear in the grid below:
   - **Double-click** a row to copy its hash
   - **Copy All** copies every result as `Algorithm: hash` lines
   - **Clear** empties the results

### HMAC notes

- The key is used as raw UTF-8 bytes.
- HMAC is **not available** for CRC32, Adler32, or the SHA-3 variants —
  those rows show `(unavailable: HMAC not supported)` instead of failing.

### Text encoding

Text mode hashes as **UTF-8**. For byte-exact control over non-ASCII input
use **Hex** mode, or use **File** mode on a file containing those bytes.

---

## Algorithms

| Algorithm | Digest size | HMAC | Notes |
|---|---|---|---|
| MD5 | 128-bit | ✅ | Legacy — do not use for security |
| SHA-1 | 160-bit | ✅ | Legacy — do not use for security |
| SHA-256 | 256-bit | ✅ | Recommended default |
| SHA-384 | 384-bit | ✅ | |
| SHA-512 | 512-bit | ✅ | |
| SHA3-256 | 256-bit | ❌ | Requires CNG SHA-3 support (Windows 11 / Server 2022+) |
| SHA3-512 | 512-bit | ❌ | Same as above |
| CRC32 | 32-bit | ❌ | Checksum, not cryptographic |
| Adler32 | 32-bit | ❌ | Checksum, not cryptographic |

> On older Windows builds (pre-Windows 11) the SHA-3 rows may report
> `(unavailable: not supported on this system)`. Choose a SHA-2 algorithm
> in that case.

---

## Self-test vectors

Set **Data Format → Text**, enter `123456789`, check all algorithms and
click Calculate:

| Algorithm | Expected output |
|---|---|
| MD5 | `25f9e794323b453885f5181f1b624d0b` |
| SHA-1 | `f7c3bc1d808e04732adf679965ccc34ca7ae3441` |
| SHA-256 | `15e2b0d3c33891ebb0f1ef609ec419420c20e320ce94c65fbc8c3312448eb225` |
| CRC32 | `cbf43926` |
| Adler32 | `091e01de` |

HMAC check: enable **HMAC**, key `key`, text `The quick brown fox jumps
over the lazy dog`, select **SHA-256**:

```
f7bc83f430538424b13298e6aa6fb143ef4d59a14946175997479dbc2d1a3cd8
```

---

## Build from source

### Prerequisites

- [.NET SDK](https://dotnet.microsoft.com/download) (project targets
  `net11.0-windows`; stable `net8.0-windows` also works — see below)
- Windows 10/11 x64
- No Visual Studio required — VS Code + the C# Dev Kit extension is enough

### Build and run

```powershell
dotnet run
```

### Publish a portable single-file exe

```powershell
dotnet publish -c Release
```

Output:

```
bin\Release\net11.0-windows\win-x64\publish\Hasher.exe
```

That single file is the whole application — copy it anywhere.

### Retarget to stable LTS

The project currently targets the .NET 11 preview. If you hit missing
runtime-pack errors during publish, switch to .NET 8 LTS:

```powershell
(Get-Content HashCalculator.csproj) -replace 'net11.0-windows','net8.0-windows' | Set-Content HashCalculator.csproj
Remove-Item -Recurse -Force bin, obj
dotnet publish -c Release
```

The publish path becomes `bin\Release\net8.0-windows\win-x64\publish\Hasher.exe`.

### Project layout

```
Hasher/
├── Form1.cs                 # All UI + hashing logic (single file)
├── Program.cs               # Entry point
├── HashCalculator.csproj    # Project definition, publish settings, icon embed
├── icon.ico                 # App icon (multi-size ICO)
├── .gitignore
├── README.md
├── docs/screenshot.png
└── bin/ obj/                # Build output (not committed)
```

### Publish settings (in the `.csproj`)

| Setting | Value | Purpose |
|---|---|---|
| `AssemblyName` | `Hasher` | Output file is `Hasher.exe` |
| `ApplicationIcon` | `icon.ico` | Icon embedded in the exe |
| `RuntimeIdentifier` | `win-x64` | 64-bit Windows target |
| `SelfContained` | `true` | Bundle the runtime — no prerequisite |
| `PublishSingleFile` | `true` | One exe instead of a folder of DLLs |
| `IncludeNativeLibrariesForSelfExtract` | `true` | Pack native DLLs inside the exe |
| `PublishReadyToRun` | `true` | Faster cold start |
| `DebugType` | `none` | No `.pdb` next to the exe |

---

## Tech stack

- **Language:** C# 13
- **Framework:** .NET 11 (Windows Forms), retargetable to .NET 8 LTS
- **Hashing:** `System.Security.Cryptography` (MD5 / SHA-1 / SHA-2 / SHA-3,
  HMAC variants) plus inline implementations of CRC32 and Adler32
- **No NuGet dependencies** — uses only the base class library

---

## Known limitations

- **Not a security audit tool.** MD5 and SHA-1 are broken for collision
  resistance; CRC32 and Adler32 are checksums, not cryptographic hashes.
  Use SHA-256 or SHA-512 for integrity verification.
- **Single file at a time.** Batch-folder hashing isn't implemented yet.
- **No verification mode.** Pasting an expected hash to get a ✔/✖ match
  indicator isn't implemented yet.
- **UTF-8 only for text input.** For non-ASCII byte-exact parity with
  legacy tools like HashCalc (which used the ANSI code page), use Hex or
  File mode.
- **x64 only** as published. `win-arm64` and `win-x86` are buildable by
  changing `<RuntimeIdentifier>`.
- **SHA-3 depends on Windows CNG.** Unavailable on older Windows builds.
- **Unsigned binary.** Windows SmartScreen may warn on first launch.
  Right-click the exe → Properties → check *Unblock* if needed.

---

## Roadmap

- [ ] Verify mode — paste an expected hash, get match/mismatch
- [ ] Batch mode — hash every file in a folder, export CSV
- [ ] Base64 encode / decode
- [ ] Additional algorithms via `HashifyNET` (MD4, RIPEMD-160, Whirlpool,
      BLAKE2, xxHash)
- [ ] Explorer context-menu integration
- [ ] Dark theme


---

## Contributing

Issues and pull requests are welcome. Please run `dotnet build` and confirm
the [self-test vectors](#self-test-vectors) still pass before submitting.