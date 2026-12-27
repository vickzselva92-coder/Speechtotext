# Third-party notices

This application uses or references the following third-party software and model. Keep applicable copyright and license notices when redistributing these components. The project’s resolved NuGet dependencies were reviewed for this version; repeat that review when packages change.

## Whisper.net 1.9.1 and Whisper.net.Runtime 1.9.1

MIT License. Copyright (c) 2024 sandrohanea.

Source and license: https://github.com/sandrohanea/Whisper.net

## Other resolved NuGet dependencies

- `Whisper.net.Runtime.Metal` 1.9.1 — MIT; source: https://github.com/sandrohanea/Whisper.net
- `Microsoft.Extensions.AI.Abstractions` 10.2.0 — MIT; source: https://github.com/dotnet/extensions

## whisper.cpp native runtime

MIT License. Copyright (c) 2023-2026 The ggml authors.

Source and license: https://github.com/ggerganov/whisper.cpp

## Quantized model file

The `ggml-base-q5_1.bin` model used by this application is available from the `ggerganov/whisper.cpp` Hugging Face repository, which declares the MIT license in its repository metadata: https://huggingface.co/ggerganov/whisper.cpp

Verify the license and any use conditions for the exact model artifact before redistributing it.

## FFmpeg (downloaded separately)

FFmpeg is not distributed in this repository. `setup-ffmpeg.ps1` downloads the Windows x64 `win64-lgpl-shared` build from FFmpeg-Builds into `Speechtotext/tools/ffmpeg`, together with its upstream `LICENSE.txt`. The app was developed with FFmpeg version `N-129501-g48f73e9288-20261204`. The app rejects reported `--enable-gpl` and `--enable-nonfree` build flags, but this check is not a substitute for reviewing the exact build, its linked libraries, and notices. If you redistribute FFmpeg, comply with applicable license and source-code requirements: https://ffmpeg.org/legal.html

Upstream build source: https://github.com/FFmpeg-Builds/FFmpeg-Builds/releases/tag/latest

## MIT License text

Copyright notices above identify the respective upstream projects. The MIT license terms are:

> Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:
>
> The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.
>
> THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.
