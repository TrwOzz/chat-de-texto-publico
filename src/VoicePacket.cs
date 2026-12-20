using System;
using System.IO;
using System.Threading.Tasks;
using Photon.Voice;
using POpusCodec;
using POpusCodec.Enums;

namespace ChatDeTexto;

internal static class VoicePacket
{
    private const int Signature = 0x01545743;
    private const int Header = 8;
    private const int ByteLimit = 60000;
    private const int FrameSize = SpeechFormat.SampleRate / 50;
    private const int MaxFrames = SpeechFormat.MaxBytes / sizeof(short) / FrameSize;
    private const SamplingRate Rate = (SamplingRate)SpeechFormat.SampleRate;

    internal static async Task<byte[]> EncodeAsync(int id, float[] samples)
    {
        using var encoder = new OpusEncoder(Rate, Channels.Mono, 12000, OpusApplicationType.Voip, Delay.Delay20ms);
        return await Task.Run(() => Encode(encoder, id, samples));
    }

    private static byte[] Encode(OpusEncoder encoder, int id, float[] samples)
    {
        using var audio = new MemoryStream();
        using var writer = new BinaryWriter(audio);
        writer.Write(Signature);
        writer.Write(id);
        encoder.Output = (frame, _) =>
        {
            writer.Write(checked((byte)frame.Count));
            writer.Write(frame.Array!, frame.Offset, frame.Count);
        };
        var block = new float[FrameSize];
        for (int i = 0; i < samples.Length; i += FrameSize)
        {
            Array.Clear(block, 0, block.Length);
            Array.Copy(samples, i, block, 0, Math.Min(FrameSize, samples.Length - i));
            encoder.Encode(block);
        }
        if (audio.Length is <= Header or > ByteLimit)
            throw new InvalidDataException("Tamanho de áudio inválido.");
        return audio.ToArray();
    }

    internal static int MessageId(byte[] audio) =>
        audio.Length is > Header and <= ByteLimit && BitConverter.ToInt32(audio, 0) == Signature
            ? BitConverter.ToInt32(audio, 4) : 0;

    private static int FrameCount(byte[] audio)
    {
        int count = 0;
        for (int i = Header; i < audio.Length;)
        {
            int length = audio[i++];
            if (length < 2 || i + length > audio.Length || ++count > MaxFrames)
                return 0;
            i += length;
        }
        return count;
    }

    internal static float[] Decode(byte[] audio)
    {
        int count = FrameCount(audio);
        if (count == 0 || MessageId(audio) <= 0)
            throw new InvalidDataException("Pacote de voz inválido.");
        var samples = new float[count * FrameSize];
        int offset = 0;
        using var decoder = new OpusDecoder<float>(frame =>
        {
            foreach (float sample in frame.Buf)
                samples[offset++] = Math.Clamp(sample, -1f, 1f);
        }, Rate, Channels.Mono, FrameSize);
        for (int i = Header; i < audio.Length;)
        {
            int size = audio[i++];
            DecodeFrame(decoder, audio, i, size);
            i += size;
        }
        if (offset != samples.Length)
            throw new InvalidDataException("Áudio incompleto.");
        return samples;
    }

    private static void DecodeFrame(OpusDecoder<float> decoder, byte[] audio, int offset, int size)
    {
        var frame = new FrameBuffer(audio, offset, size, 0, 0, null);
        try
        {
            decoder.DecodePacket(ref frame, false);
        }
        finally
        {
            frame.Release();
        }
    }
}
