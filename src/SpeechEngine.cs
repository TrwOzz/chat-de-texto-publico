using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ChatDeTexto;

internal sealed class SpeechVoice(string name, string? model, int sampleRate)
{
    internal string Name { get; } = name;
    internal string? Model { get; } = model;
    internal int SampleRate { get; } = sampleRate;
}

internal static class SpeechEngine
{
    private static readonly string DirectoryPath = Path.GetDirectoryName(typeof(SpeechEngine).Assembly.Location)!;
    private static readonly string Windows = Path.Combine(DirectoryPath, "ChatDeTexto.Voz.exe");
    private static readonly string Piper = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "ChatDeTexto", "Piper", "Scripts", "python.exe");

    internal static List<SpeechVoice> Voices()
    {
        var voices = new List<SpeechVoice>();
        if (File.Exists(Windows))
        {
            var names = Encoding.UTF8.GetString(Run(Windows, "--list", ""));
            foreach (string name in names.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                voices.Add(new SpeechVoice(name, null, SpeechFormat.SampleRate));
        }
        string folder = Path.Combine(DirectoryPath, "Vozes");
        if (File.Exists(Piper) && Directory.Exists(folder))
            AddModels(voices, folder);
        return voices;
    }

    internal static void AddModels(List<SpeechVoice> voices, string folder)
    {
        foreach (string file in Directory.GetFiles(folder, "*.onnx"))
        {
            var config = new FileInfo(file + ".json");
            if (!config.Exists || config.Length > 1024 * 1024)
                continue;
            try
            {
                var audio = JObject.Parse(File.ReadAllText(config.FullName))["audio"] as JObject;
                if (int.TryParse(audio?["sample_rate"]?.ToString(), out int rate) && rate is >= 8000 and <= 48000)
                    voices.Add(new SpeechVoice("Piper · " + Path.GetFileNameWithoutExtension(file), file, rate));
            }
            catch (JsonException)
            {
                continue;
            }
        }
    }

    internal static float[] Render(SpeechVoice voice, string text, int speed, int pitch)
    {
        byte[] pcm;
        if (voice.Model == null)
            pcm = Run(Windows, "", $"{voice.Name}\n{speed}\n{text}");
        else
        {
            string scale = Math.Pow(1.1, -speed).ToString("F3", CultureInfo.InvariantCulture);
            string args = $"-I -X utf8 -m piper --output-raw -m \"{voice.Model}\" --length-scale {scale}";
            pcm = Run(Piper, args, text);
        }
        if (pcm.Length < 4 || pcm.Length % 2 != 0)
            throw new InvalidDataException("Áudio inválido.");
        return Resample(pcm, voice.SampleRate, pitch);
    }

    private static float[] Resample(byte[] pcm, int rate, int pitch)
    {
        double step = rate * Math.Pow(2, pitch / 12.0) / SpeechFormat.SampleRate;
        int count = (int)Math.Min((pcm.Length / 2 - 1) / step, SpeechFormat.MaxBytes / 2);
        var samples = new float[count];
        for (int i = 0; i < samples.Length; i++)
        {
            double position = i * step;
            int index = (int)position;
            int a = BitConverter.ToInt16(pcm, index * 2);
            int b = BitConverter.ToInt16(pcm, index * 2 + 2);
            samples[i] = (float)((a + (b - a) * (position - index)) / 32768);
        }
        return samples;
    }

    private static byte[] Run(string executable, string arguments, string input)
    {
        var start = new ProcessStartInfo(executable, arguments)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true
        };
        using var worker = Process.Start(start);
        using (var writer = new StreamWriter(worker.StandardInput.BaseStream, new UTF8Encoding(false)))
            writer.Write(input);
        return ReadOutput(worker);
    }

    private static byte[] ReadOutput(Process worker)
    {
        using var output = new MemoryStream();
        Task read = worker.StandardOutput.BaseStream.CopyToAsync(output);
        if (!worker.WaitForExit(15000))
        {
            worker.Kill();
            throw new TimeoutException("O sintetizador demorou para responder.");
        }
        read.GetAwaiter().GetResult();
        if (worker.ExitCode != 0)
            throw new InvalidDataException("O sintetizador não respondeu.");
        return output.ToArray();
    }
}
