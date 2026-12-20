using System;
using System.Collections.Generic;
using ExitGames.Client.Photon;
using PhotonRoom = Photon.Realtime.Room;
using RoomPlayer = Photon.Realtime.Player;

namespace ChatDeTexto;

internal sealed class ChatSession(PhotonRoom room, VoiceSettings settings)
{
    private readonly Dictionary<int, (int Id, double Expires)> pending = new();
    private int serial;
    internal PhotonRoom Room { get; } = room;
    internal VoiceSettings Settings { get; } = settings;
    internal ChatHistory History { get; } = new();
    internal bool IsOpen { get; private set; }
    internal bool InMenu { get; set; }
    internal bool UsesKeyboard => IsOpen || InMenu;
    internal string Draft { get; set; } = string.Empty;
    internal string Notice { get; private set; } = string.Empty;
    internal event Action<int, string>? SpeechRequested;
    internal event Action<int, byte[]>? SpeechReceived;

    internal void Open() => IsOpen = true;

    internal void Close()
    {
        IsOpen = false;
        InMenu = false;
        Draft = string.Empty;
        Notice = string.Empty;
    }

    internal void Submit(int actor, double now, Func<string, bool> send)
    {
        var message = new ChatPacket(ChatPacket.Clean(Draft), Settings.Speak ? ++serial : 0);
        if (message.Text.Length == 0)
            Close();
        else if (!History.CanPost(actor, now))
            Notice = "Aguarde um instante.";
        else if (!send(message.Encode()))
            Notice = "Falha no envio. Enter para reenviar.";
        else
        {
            History.Add(actor, "Você", message.Text, now);
            Close();
            if (message.VoiceId != 0)
                SpeechRequested?.Invoke(message.VoiceId, message.Text);
        }
    }

    internal void Receive(EventData packet, double now, Func<RoomPlayer, bool> canReceiveFrom)
    {
        if (packet.Code != ChatPacket.Code || packet.Sender <= 0)
            return;
        var sender = Room.GetPlayer(packet.Sender);
        if (sender == null || sender.IsInactive || sender.IsLocal || !canReceiveFrom(sender))
            return;
        if (packet.CustomData is byte[] audio)
        {
            ReceiveSpeech(packet.Sender, audio, now);
            return;
        }
        var message = ChatPacket.Decode(packet);
        if (message == null || !History.CanPost(packet.Sender, now))
            return;
        History.Add(packet.Sender, ChatPacket.SenderName(sender.NickName, packet.Sender), message.Text, now);
        if (Settings.Listen && message.VoiceId > 0)
            pending[packet.Sender] = (message.VoiceId, now + 20);
    }

    private void ReceiveSpeech(int actor, byte[] audio, double now)
    {
        if (!Settings.Listen || !pending.TryGetValue(actor, out var request)
            || request.Expires < now || request.Id != VoicePacket.MessageId(audio))
            return;
        pending.Remove(actor);
        SpeechReceived?.Invoke(actor, audio);
    }
}
