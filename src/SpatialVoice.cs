using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ChatDeTexto;

internal sealed class SpatialVoice : IDisposable
{
    private readonly PlayerVoiceHandler speaker;
    private readonly AudioSource output;
    private readonly AudioClip clip;
    internal int Actor { get; }

    internal SpatialVoice(int actor, PlayerVoiceHandler speaker, float[] samples)
    {
        Actor = actor;
        this.speaker = speaker;
        var source = speaker.audioSource;
        var host = new GameObject("Chat de texto · TTS");
        host.transform.SetParent(source.transform, false);
        output = host.AddComponent<AudioSource>();
        CopyDistance(source);
        clip = AudioClip.Create("TTS", samples.Length, 1, SpeechFormat.SampleRate, false);
        clip.SetData(samples, 0);
        output.clip = clip;
    }

    private void CopyDistance(AudioSource source)
    {
        output.minDistance = source.minDistance;
        output.maxDistance = source.maxDistance;
        output.dopplerLevel = source.dopplerLevel;
        output.rolloffMode = source.rolloffMode;
        if (source.rolloffMode == AudioRolloffMode.Custom)
            output.SetCustomCurve(AudioSourceCurveType.CustomRolloff, source.GetCustomCurve(AudioSourceCurveType.CustomRolloff));
    }

    internal bool Playing => output != null && output.isPlaying && speaker != null && speaker.audioSource != null;

    internal void Play(VoiceSettings settings)
    {
        FollowSpeaker(settings);
        output.Play();
    }

    internal void FollowSpeaker(VoiceSettings settings)
    {
        var source = speaker.audioSource;
        bool local = speaker == PlayerVoiceHandler.Instance;
        output.outputAudioMixerGroup = source.outputAudioMixerGroup;
        output.spatialBlend = source.spatialBlend;
        output.spread = source.spread;
        output.pitch = source.pitch;
        output.mute = !local && (source.mute || !speaker.AllowedToCommunicate
            || (speaker.player.data.dead && !Player.localPlayer.data.dead));
        output.volume = source.volume * settings.Volume / 100f;
    }

    public void Dispose()
    {
        if (output != null)
        {
            output.Stop();
            Object.Destroy(output.gameObject);
        }
        Object.Destroy(clip);
    }
}
