using System.Diagnostics;
using System.Text;
using Whisper.net;

internal static class Program
{
    private const string ModelFileName = "ggml-base-q5_1.bin";
    private const int TargetSampleRate = 16_000;

    private static async Task<int> Main(string[] args)
    {
        var positionalArguments = new List<string>();
        var modelPath = Path.Combine(AppContext.BaseDirectory, "models", ModelFileName);
        var ffmpegPath = Path.Combine(AppContext.BaseDirectory, "tools", "ffmpeg", "bin", "ffmpeg.exe");
        var language = "auto";

        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--help":
                case "-h":
                    PrintUsage();
                    return 0;
                case "--model":
                case "--language":
                case "--ffmpeg":
                    if (index + 1 >= args.Length)
                    {
                        Console.Error.WriteLine($"Missing value for {args[index]}.");
                        PrintUsage();
                        return 2;
                    }

                    var option = args[index++];
                    if (option == "--model")
                    {
                        modelPath = args[index];
                    }
                    else if (option == "--language")
                    {
                        language = args[index];
                    }
                    else
                    {
                        ffmpegPath = args[index];
                    }
                    break;
                default:
                    if (args[index].StartsWith("-", StringComparison.Ordinal))
                    {
                        Console.Error.WriteLine($"Unknown option: {args[index]}");
                        PrintUsage();
                        return 2;
                    }

                    positionalArguments.Add(args[index]);
                    break;
            }
        }

        if (positionalArguments.Count == 0 || positionalArguments.Count > 2)
        {
            Console.Error.WriteLine(positionalArguments.Count == 0 ? "An audio file is required." : "Too many positional arguments.");
            PrintUsage();
            return 2;
        }

        var inputPath = Path.GetFullPath(positionalArguments[0]);
        if (!File.Exists(inputPath))
        {
            Console.Error.WriteLine($"Audio file not found: {inputPath}");
            return 2;
        }

        var outputPath = Path.GetFullPath(positionalArguments.Count == 2 ? positionalArguments[1] : Path.ChangeExtension(inputPath, ".txt"));
        if (inputPath.Equals(outputPath, StringComparison.OrdinalIgnoreCase))
        {
            Console.Error.WriteLine("The output text file must be different from the input audio file.");
            return 2;
        }

        modelPath = Path.GetFullPath(modelPath);
        if (!File.Exists(modelPath))
        {
            Console.Error.WriteLine($"Whisper model not found: {modelPath}");
            Console.Error.WriteLine($"Place {ModelFileName} in the app's models folder or pass its local path with --model.");
            Console.Error.WriteLine("The app does not download the model; provide it before running for offline use.");
            return 2;
        }

        var convertedAudioPath = Path.Combine(Path.GetTempPath(), $"speechtotext-{Guid.NewGuid():N}.wav");
        try
        {
            if (!await ValidateFfmpegBuildAsync(ffmpegPath) ||
                !await ConvertAudioAsync(inputPath, convertedAudioPath, ffmpegPath))
            {
                return 1;
            }

            await TranscribeAsync(convertedAudioPath, outputPath, modelPath, language);
            Console.WriteLine($"Transcript saved to: {outputPath}");
            return 0;
        }
        finally
        {
            if (File.Exists(convertedAudioPath))
            {
                File.Delete(convertedAudioPath);
            }
        }
    }

    private static async Task<bool> ValidateFfmpegBuildAsync(string ffmpegPath)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = ffmpegPath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("-version");

        using var process = new Process { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            Console.Error.WriteLine($"FFmpeg executable not found: {ffmpegPath}");
            Console.Error.WriteLine("Install an LGPL-compatible FFmpeg build or pass its executable path with --ffmpeg.");
            return false;
        }

        var standardOutputTask = process.StandardOutput.ReadToEndAsync();
        var standardErrorTask = process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        var versionOutput = await standardOutputTask;
        var errorOutput = await standardErrorTask;
        if (process.ExitCode != 0)
        {
            Console.Error.WriteLine("Could not inspect the FFmpeg build configuration.");
            if (!string.IsNullOrWhiteSpace(errorOutput))
            {
                Console.Error.WriteLine(errorOutput.Trim());
            }
            return false;
        }

        var configurationMarker = "configuration:";
        var configurationStart = versionOutput.IndexOf(configurationMarker, StringComparison.OrdinalIgnoreCase);
        if (configurationStart < 0)
        {
            Console.Error.WriteLine("FFmpeg did not report its build configuration; refusing to use an unverified build.");
            return false;
        }

        var configurationLine = versionOutput[(configurationStart + configurationMarker.Length)..]
            .Split(new[] { '\r', '\n' }, 2)[0];
        if (System.Text.RegularExpressions.Regex.IsMatch(
                configurationLine,
                @"(?:^|\s)--enable-(?:gpl|nonfree)(?:=|\s|$)",
                System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.CultureInvariant))
        {
            Console.Error.WriteLine("This FFmpeg build enables GPL or non-free components and is not allowed by this app's LGPL-only policy.");
            Console.Error.WriteLine("Use an FFmpeg build configured without --enable-gpl and --enable-nonfree.");
            return false;
        }

        return true;
    }

    private static async Task<bool> ConvertAudioAsync(string inputPath, string outputPath, string ffmpegPath)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = ffmpegPath,
            UseShellExecute = false,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.ArgumentList.Add("-nostdin");
        startInfo.ArgumentList.Add("-hide_banner");
        startInfo.ArgumentList.Add("-loglevel");
        startInfo.ArgumentList.Add("error");
        startInfo.ArgumentList.Add("-y");
        startInfo.ArgumentList.Add("-i");
        startInfo.ArgumentList.Add(inputPath);
        startInfo.ArgumentList.Add("-map");
        startInfo.ArgumentList.Add("0:a:0");
        startInfo.ArgumentList.Add("-vn");
        startInfo.ArgumentList.Add("-ac");
        startInfo.ArgumentList.Add("1");
        startInfo.ArgumentList.Add("-ar");
        startInfo.ArgumentList.Add(TargetSampleRate.ToString());
        startInfo.ArgumentList.Add("-c:a");
        startInfo.ArgumentList.Add("pcm_s16le");
        startInfo.ArgumentList.Add(outputPath);

        using var process = new Process { StartInfo = startInfo };
        try
        {
            process.Start();
        }
        catch (System.ComponentModel.Win32Exception)
        {
            Console.Error.WriteLine($"FFmpeg executable not found: {ffmpegPath}");
            Console.Error.WriteLine("Install an LGPL-compatible FFmpeg build or pass its executable path with --ffmpeg.");
            return false;
        }

        var errorOutput = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        if (process.ExitCode == 0)
        {
            return true;
        }

        Console.Error.WriteLine("FFmpeg could not decode/convert the input. Ensure it contains an audio stream and uses a format supported by your FFmpeg build.");
        if (!string.IsNullOrWhiteSpace(errorOutput))
        {
            Console.Error.WriteLine(errorOutput.Trim());
        }

        return false;
    }

    private static async Task TranscribeAsync(string inputPath, string outputPath, string modelPath, string language)
    {
        using var whisperFactory = WhisperFactory.FromPath(modelPath);
        using var processor = whisperFactory.CreateBuilder()
            .WithLanguage(language)
            .Build();

        await using var audioStream = File.OpenRead(inputPath);

        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (!string.IsNullOrEmpty(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        await using var transcriptFile = new StreamWriter(outputPath, false, new UTF8Encoding(false));
        await foreach (var segment in processor.ProcessAsync(audioStream))
        {
            var text = segment.Text;
            if (string.IsNullOrWhiteSpace(text))
            {
                continue;
            }

            Console.Write(text);
            await transcriptFile.WriteAsync(text);
        }

        Console.WriteLine();
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Transcribe an audio file locally with a quantized Whisper model.");
        Console.WriteLine();
        Console.WriteLine("Usage: Speechtotext <audio-or-video-file> [output.txt] [--language auto|en] [--model path] [--ffmpeg path]");
        Console.WriteLine("Example: Speechtotext recording.m4a transcript.txt --language en");
        Console.WriteLine($"Default model path: models\\{ModelFileName} next to the app.");
        Console.WriteLine("Requires a local FFmpeg build without GPL/non-free components; the app never downloads it or the model.");
    }
}
