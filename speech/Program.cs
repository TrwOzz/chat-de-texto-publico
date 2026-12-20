using System;
using System.IO;
using System.Linq;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;
using System.Text;
using ChatDeTexto;

internal static class Program
{
    private static int Main(string[] args)
    {
        try
        {
            using var speaker = new SpeechSynthesizer();
            if (args.Length == 1 && args[0] == "--list")
                ListVoices(speaker);
            else
                Render(speaker);
            return 0;
        }
        catch (Exception exception) when (exception is InvalidOperationException or ArgumentException or IOException)
        {
            return 1;
        }
    }

    private static void ListVoices(SpeechSynthesizer speaker)
    {
        using var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
        var voices = speaker.GetInstalledVoices().Where(v => v.Enabled).Select(v => v.VoiceInfo);
        foreach (var voice in voices.OrderByDescending(v => v.Culture.Name == "pt-BR"))
            output.WriteLine(voice.Name);
    }

    private static void Render(SpeechSynthesizer speaker)
    {
        using var input = new StreamReader(Console.OpenStandardInput());
        string? name = input.ReadLine();
        if (string.IsNullOrWhiteSpace(name) || !int.TryParse(input.ReadLine(), out int rate))
            throw new InvalidDataException();
        speaker.SelectVoice(name);
        speaker.Rate = rate;
        using var audio = new MemoryStream();
        var format = new SpeechAudioFormatInfo(SpeechFormat.SampleRate, AudioBitsPerSample.Sixteen, AudioChannel.Mono);
        speaker.SetOutputToAudioStream(audio, format);
        speaker.Speak(input.ReadToEnd());
        speaker.SetOutputToNull();
        if (audio.Length > SpeechFormat.MaxBytes)
            audio.SetLength(SpeechFormat.MaxBytes);
        using var output = Console.OpenStandardOutput();
        audio.WriteTo(output);
    }
}
