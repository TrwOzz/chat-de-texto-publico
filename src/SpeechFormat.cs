namespace ChatDeTexto;

internal static class SpeechFormat
{
    internal const int SampleRate = 24000;
    internal const int MaxBytes = SampleRate * sizeof(short) * 30;
}
