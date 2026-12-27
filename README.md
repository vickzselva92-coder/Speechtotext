# Speechtotext

A Windows-first .NET 10 console application that converts local audio or video into text using Whisper.NET and the `ggml-base-q5_1.bin` Whisper model.

The application is designed for offline transcription after dependencies and assets are built or distributed:

- No model or FFmpeg download occurs at runtime.
- The project-local Whisper model is copied to build output.
- An LGPL FFmpeg build, installed once by `setup-ffmpeg.ps1`, decodes media and creates a 16 kHz mono WAV stream.
- Whisper.NET transcribes the converted audio locally.
- Runtime transcription does not send media or text to a network service.

## Repository layout

```text
Speechtotext/
|-- README.md
|-- THIRD-PARTY-NOTICES.md
|-- Speechtotext.slnx
|-- setup-ffmpeg.ps1              # Downloads and verifies FFmpeg
`-- Speechtotext/
    |-- Program.cs                 # CLI, validation, FFmpeg conversion, transcription
    |-- Speechtotext.csproj        # .NET 10 project and asset copy rules
    |-- models/
    |   `-- ggml-base-q5_1.bin     # Multilingual base Whisper model
    `-- tools/ffmpeg/              # Created by setup-ffmpeg.ps1; not in Git
        |-- LICENSE.txt
        `-- bin/
            |-- ffmpeg.exe
            `-- required FFmpeg DLLs
```

## Requirements

- Windows x64 for the FFmpeg build and native Whisper runtime.
- .NET 10 SDK for building.
- Microsoft Visual C++ 2022 Redistributable (x64) for Whisper.NET's native runtime.
- Disk space for the source assets and build output:
  - Whisper model: approximately 57 MB.
  - FFmpeg binaries and DLLs: approximately 179 MB.

You can develop in Visual Studio 2026 or with the .NET CLI.

## Quick start

From the repository root, install FFmpeg once (about an 85 MB download, checked against the published SHA-256):

```powershell
powershell -ExecutionPolicy Bypass -File .\setup-ffmpeg.ps1
```

Then build and run:

```powershell
dotnet restore .\Speechtotext.slnx
dotnet build .\Speechtotext.slnx -c Debug
dotnet run --project .\Speechtotext\Speechtotext.csproj -- ".\recording.mp3"
```

The default transcript is written next to the input using the `.txt` extension:

```text
C:\media\recording.mp3 -> C:\media\recording.txt
```

To choose the output file and language explicitly:

```powershell
dotnet run --project .\Speechtotext\Speechtotext.csproj -- `
  ".\recording.m4a" `
  ".\output\transcript.txt" `
  --language en
```

In Visual Studio, set `Speechtotext` as the startup project, open **Project Properties > Debug > Application arguments**, and enter:

```text
recording.mp3 transcript.txt --language en
```

Then start the project without debugging or press F5.

## Command-line interface

```text
Speechtotext <audio-or-video-file> [output.txt] [--language auto|en] [--model path] [--ffmpeg path]
```

| Argument or option | Required | Description |
|---|---:|---|
| `<audio-or-video-file>` | Yes | Input media containing at least one audio stream. |
| `[output.txt]` | No | UTF-8 transcript path. Defaults to the input path with its extension changed to `.txt`. |
| `--language auto\|en` | No | Whisper language. The default is `auto`; use `en` for English. |
| `--model path` | No | Override the local Whisper model path. |
| `--ffmpeg path` | No | Override the local FFmpeg executable path. |
| `--help`, `-h` | No | Print usage and exit successfully. |

Examples:

```powershell
# Automatic language detection; default output next to the source
Speechtotext.exe ".\meeting.mp4"

# Specify an English transcript
Speechtotext.exe ".\meeting.mp4" ".\meeting.txt" --language en

# Use another local model
Speechtotext.exe ".\meeting.mp4" --model "C:\models\ggml-small.bin"

# Use an explicitly selected local LGPL-compatible FFmpeg executable
Speechtotext.exe ".\meeting.mp4" --ffmpeg "C:\tools\ffmpeg\bin\ffmpeg.exe"
```

### Exit codes

| Code | Meaning |
|---:|---|
| `0` | Transcription completed and the transcript was saved. |
| `1` | FFmpeg validation or conversion failed. |
| `2` | Invalid command-line arguments or missing input/model assets. |

## End-to-end processing flow

1. **Parse arguments**
   - Reads one or two positional paths and optional `--language`, `--model`, and `--ffmpeg` values.
   - Rejects unknown options, missing option values, missing input, too many positional arguments, and an output path identical to the input path.

2. **Resolve assets**
   - Default model: `<app-folder>\models\ggml-base-q5_1.bin`.
   - Default FFmpeg: `<app-folder>\tools\ffmpeg\bin\ffmpeg.exe`.
   - Both paths are converted to absolute paths and checked before conversion.

3. **Validate FFmpeg**
   - Runs `ffmpeg.exe -version`.
   - Refuses an executable that cannot run, reports a non-zero exit code, does not include build configuration metadata, or reports `--enable-gpl` or `--enable-nonfree`.

4. **Convert media**
   - Runs FFmpeg with `-nostdin`, `-hide_banner`, and `-loglevel error`.
   - Selects the first audio stream with `-map 0:a:0`.
   - Removes video and writes mono signed 16-bit PCM WAV at 16 kHz.
   - Stores the temporary WAV in the system temporary directory and deletes it after the operation.

5. **Load Whisper**
   - Loads the model with `WhisperFactory.FromPath(...)`.
   - Creates a processor with `WithLanguage(...)` and `Build()`.

6. **Stream transcription**
   - Opens the converted WAV as a stream.
   - Processes it asynchronously and writes non-empty segments to standard output and the output file.
   - Writes the transcript as UTF-8 without a byte-order mark.

The output directory is created automatically if it does not already exist.

## Model setup and offline use

The multilingual quantized model is stored at:

```text
Speechtotext\models\ggml-base-q5_1.bin
```

The project file copies it, preserving newer files, to the build output:

```text
bin\Debug\net10.0\models\ggml-base-q5_1.bin
bin\Release\net10.0\models\ggml-base-q5_1.bin
```

The model is not downloaded or updated by the application. When moving the executable to another machine, include:

- `Speechtotext.exe`
- `models\ggml-base-q5_1.bin`
- `tools\ffmpeg\bin\` and all included DLLs
- `tools\ffmpeg\LICENSE.txt`
- The other files produced in the publish/build directory

To use a different model, obtain a GGML/GGUF-compatible Whisper model supported by the installed Whisper.NET version and pass its local path with `--model`. Replacing the default model is a local asset change and does not change the CLI behavior.

## Build and publish

### Debug build

```powershell
dotnet restore .\Speechtotext.slnx
dotnet build .\Speechtotext.slnx -c Debug
```

The executable is written under:

```text
Speechtotext\bin\Debug\net10.0\Speechtotext.exe
```

### Release build

```powershell
dotnet build .\Speechtotext.slnx -c Release
```

### Framework-dependent publish for Windows x64

```powershell
dotnet publish .\Speechtotext\Speechtotext.csproj `
  -c Release `
  -r win-x64 `
  --self-contained false `
  -o .\publish\win-x64
```

Run the published executable from the publish directory:

```powershell
.\publish\win-x64\Speechtotext.exe ".\recording.mp3" ".\transcript.txt" --language auto
```

Do not publish only `Speechtotext.exe`; publish output must retain the models, FFmpeg directory, native runtime files, and license information.

## FFmpeg policy

FFmpeg is not stored in this repository. `setup-ffmpeg.ps1` installs the current `win64-lgpl-shared` build from [FFmpeg-Builds](https://github.com/FFmpeg-Builds/FFmpeg-Builds). The app was developed with version `N-129501-g48f73e9288-20261204`, whose configuration does not report `--enable-gpl` or `--enable-nonfree`.

The application always verifies the selected FFmpeg build before conversion. The validation is a guard against explicitly reported GPL/non-free flags; it does not itself establish legal compliance, verify every linked component, or replace license/source review.

If an external FFmpeg executable is used, it must:

- Report a configuration line from `ffmpeg -version`.
- Not report `--enable-gpl`.
- Not report `--enable-nonfree`.
- Support the input media format and contain an audio stream.

See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for included components and licensing details.

## Supported input media

Any media format that the selected FFmpeg build can decode may be accepted, including common local audio and video containers such as MP3, M4A, MP4, WAV, FLAC, and MKV. Codec support depends on the FFmpeg build and is not guaranteed by file extension.

The app uses only the first audio stream. If the input has no audio stream or FFmpeg cannot decode it, conversion fails with FFmpeg error details.

## Troubleshooting

### `FFmpeg executable not found`

Run `setup-ffmpeg.ps1`, rebuild, and verify that this file exists:

```text
Speechtotext\tools\ffmpeg\bin\ffmpeg.exe
```

For a custom executable, pass the exact path:

```powershell
Speechtotext.exe "input.mp4" --ffmpeg "C:\Tools\ffmpeg.exe"
```

### `FFmpeg did not report its build configuration`

The selected build does not expose the configuration format expected by the guard. Use the LGPL FFmpeg build installed by `setup-ffmpeg.ps1` or a compatible build that reports `ffmpeg -version` configuration metadata.

### `enables GPL or non-free components`

The selected executable explicitly reported `--enable-gpl` or `--enable-nonfree`. Replace it with an LGPL-compatible build.

### `Whisper model not found`

Verify:

```text
Speechtotext\models\ggml-base-q5_1.bin
```

Builds copy this file to `bin\<Configuration>\net10.0\models\`. For a custom model:

```powershell
Speechtotext.exe "input.wav" --model "C:\models\ggml-base-q5_1.bin"
```

### Native library or Visual C++ errors

Install the Microsoft Visual C++ 2022 x64 Redistributable. Keep the native Whisper runtime files and FFmpeg DLLs in their published relative directories rather than copying only the console executable.

### Output file is missing

Check whether FFmpeg found an audio stream and whether the destination directory is writable. The app creates output directories but does not overwrite a different input file or destination directory that cannot be written.

## Development notes

- The application entry point is `Program.Main` in `Speechtotext/Program.cs`.
- `Speechtotext.csproj` uses the Microsoft.NET.Sdk and targets `net10.0`.
- NuGet dependencies:
  - `Whisper.net` 1.9.1
  - `Whisper.net.Runtime` 1.9.1
- The model is included in the repository. FFmpeg is installed by `setup-ffmpeg.ps1`. Both are copied to the build output.
- `bin/` and `obj/` contain generated build artifacts and should not be edited as source.
- There is currently no separate unit-test or integration-test project.

## Licensing and redistribution

Open-source software remains subject to copyright and license terms. The project includes Whisper.NET/whisper.cpp under MIT terms and relies on a separately downloaded LGPL FFmpeg build. Model weights and media codecs can carry separate terms.

Before redistribution or commercial use, review:

- [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)
- `Speechtotext/tools/ffmpeg/LICENSE.txt` (installed with FFmpeg)
- The exact license and use terms of the selected Whisper model
- Any patents or codecs relevant to the input media and deployment jurisdiction

The application's FFmpeg flag check is a best-effort technical guard, not legal advice or a legal-compliance guarantee.
