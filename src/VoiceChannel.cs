using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using POpusCodec;
using UnityEngine;

namespace ChatDeTexto;

internal sealed class VoiceChannel : IDisposable
{
    private readonly ChatSession chat;
    private readonly List<SpatialVoice> playing = new();
    private readonly HashSet<int> decoding = new();
    private readonly VoiceSettings settings;
    private bool disposed;
    private bool rendering;
    private (int Id, string Text)? next;
    internal VoiceMenu Menu { get; }
    internal Action Preview { get; }

    internal VoiceChannel(ChatSession chat)
    {
        this.chat = chat;
        settings = chat.Settings;
        Menu = new VoiceMenu(settings);
        Menu.Changed += SaveSettings;
        Preview = () => Speak(0, "Olá! Esta é a minha voz no jogo.");
        chat.SpeechRequested += Speak;
        chat.SpeechReceived += Receive;
    }

    private void SaveSettings(string notice)
    {
        settings.Save();
        if (!chat.IsOpen && !chat.InMenu && notice.Length > 0)
            Menu.Notify(notice);
    }

    private void Speak(int id, string text)
    {
        if (rendering)
        {
            next = (id, text);
            return;
        }
        _ = RenderAsync(id, text);
    }

    private async Task RenderAsync(int id, string text)
    {
        rendering = true;
        try
        {
            var voice = await Menu.SelectedVoiceAsync();
            if (!Active)
                return;
            if (voice == null)
            {
                Menu.Notify("Nenhuma voz disponível. Confira o F9.");
                return;
            }
            var speed = settings.Speed;
            var pitch = settings.Pitch;
            var samples = await Task.Run(() => SpeechEngine.Render(voice, text, speed, pitch));
            await PublishAsync(id, samples);
        }
        catch (Exception error) when (error is IOException or TimeoutException or Win32Exception
            or System.IO.InvalidDataException or OpusException or OverflowException or UnauthorizedAccessException)
        {
            Menu.ReportError("Falha na voz. Tente outra no F9.", error);
        }
        finally
        {
            FinishRender();
        }
    }

    private void FinishRender()
    {
        rendering = false;
        var queued = next;
        next = null;
        if (Active && queued is { } request)
            Speak(request.Id, request.Text);
    }

    private bool Active => !disposed && ReferenceEquals(chat.Room, PhotonNetwork.CurrentRoom) && ChatController.CanChat;

    private async Task PublishAsync(int id, float[] samples)
    {
        if (!Active)
            return;
        if (id == 0)
        {
            if (chat.InMenu)
                Play(0, samples);
            return;
        }
        if (!settings.Speak)
            return;
        var audio = await VoicePacket.EncodeAsync(id, samples);
        if (!Active || !settings.Speak)
            return;
        if (!PhotonNetwork.RaiseEvent(ChatPacket.Code, audio, RaiseEventOptions.Default, SendOptions.SendReliable))
            Menu.Notify("Falha ao enviar a voz.");
        else if (settings.HearSelf)
            Play(PhotonNetwork.LocalPlayer.ActorNumber, samples);
    }

    private void Receive(int actor, byte[] audio)
    {
        if (decoding.Add(actor))
            _ = DecodeAsync(actor, audio);
    }

    private async Task DecodeAsync(int actor, byte[] audio)
    {
        try
        {
            var samples = await Task.Run(() => VoicePacket.Decode(audio));
            if (Active && CanPlay(actor))
                Play(actor, samples);
        }
        catch (Exception error) when (error is OpusException or System.IO.InvalidDataException)
        {
            Debug.LogWarning($"Chat de texto · Áudio inválido de #{actor}. {error.GetType().Name}");
        }
        finally
        {
            decoding.Remove(actor);
        }
    }

    private bool CanPlay(int actor)
    {
        if (actor == 0)
            return chat.InMenu;
        if (actor == PhotonNetwork.LocalPlayer.ActorNumber)
            return settings.HearSelf;
        var sender = chat.Room.GetPlayer(actor);
        return settings.Listen && sender != null && !sender.IsInactive && ChatController.CanReceiveFrom(sender);
    }

    private static PlayerVoiceHandler? Speaker(int actor)
    {
        if (actor == 0 || actor == PhotonNetwork.LocalPlayer.ActorNumber)
            return PlayerVoiceHandler.Instance;
        if (PlayerHandler.instance == null || !PlayerHandler.instance.TryGetPlayerFromOwnerID(actor, out var player))
            return null;
        return player.GetComponentInChildren<PlayerVoiceHandler>(true);
    }

    private void Play(int actor, float[] samples)
    {
        var speaker = Speaker(actor);
        if (speaker == null || speaker.audioSource == null)
            return;
        for (int i = playing.Count - 1; i >= 0; i--)
            if (playing[i].Actor == actor)
                Stop(i);
        var voice = new SpatialVoice(actor, speaker, samples);
        voice.Play(settings);
        playing.Add(voice);
    }

    internal void LateUpdate()
    {
        for (int i = playing.Count - 1; i >= 0; i--)
        {
            var voice = playing[i];
            if (!Active || !voice.Playing || !CanPlay(voice.Actor))
                Stop(i);
            else
                voice.FollowSpeaker(settings);
        }
    }

    private void Stop(int index)
    {
        playing[index].Dispose();
        playing.RemoveAt(index);
    }

    public void Dispose()
    {
        disposed = true;
        chat.SpeechRequested -= Speak;
        chat.SpeechReceived -= Receive;
        Menu.Changed -= SaveSettings;
        while (playing.Count > 0)
            Stop(playing.Count - 1);
    }
}
