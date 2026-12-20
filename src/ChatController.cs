using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using UnityEngine.InputSystem;
using Zorro.Core.CLI;
using RoomPlayer = Photon.Realtime.Player;

namespace ChatDeTexto;

internal sealed class ChatController : MonoBehaviour, IOnEventCallback
{
    private readonly ChatKeyboard keys = new(Input.GetKeyDown,
        key => Keyboard.current?[key].wasPressedThisFrame == true,
        () => Input.GetKey(KeyCode.T) || Keyboard.current?.tKey.isPressed == true);
    private ChatOverlay? overlay;
    private ChatSession? session;
    private VoiceChannel? channel;
    private double hintUntil;

    internal bool BlocksGameInput => session != null && keys.CapturesGameInput(session) && CanShow;

    internal static bool CanChat => Player.localPlayer != null && PlayerVoiceHandler.Instance != null
        && PlayerVoiceHandler.Instance.AllowedToCommunicate;

    private static bool CanShow => CanChat && Application.isFocused && !Player.localPlayer.HasLockedInput()
        && (Modal.Instance == null || !Modal.Instance.Open)
        && (EscapeMenu.Instance == null || !EscapeMenu.Instance.Open)
        && (DebugUIHandler.Instance == null || !DebugUIHandler.Instance.IsOpen);

    private ChatSession? CurrentSession =>
        ReferenceEquals(session?.Room, PhotonNetwork.CurrentRoom) ? session : null;

    private void OnEnable() => PhotonNetwork.AddCallbackTarget(this);

    private void OnDisable()
    {
        PhotonNetwork.RemoveCallbackTarget(this);
        channel?.Dispose();
        channel = null;
        session = null;
    }

    private void Update()
    {
        var room = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
        if (!ReferenceEquals(session?.Room, room))
        {
            channel?.Dispose();
            session = room == null ? null : new ChatSession(room, VoiceSettings.Load());
            channel = session == null ? null : new VoiceChannel(session);
            hintUntil = 0;
        }
        if (session == null)
            return;
        if (!CanShow)
            session.Close();
        else if (hintUntil == 0)
            hintUntil = Time.unscaledTimeAsDouble + 6;
    }

    private void LateUpdate()
    {
        channel?.LateUpdate();
        if (CurrentSession is not { } chat || channel == null || !CanShow)
            return;

        bool wasInMenu = chat.InMenu;
        keys.Read(chat, channel.Menu, Submit, channel.Preview);
        if (chat.InMenu && !wasInMenu)
            channel.Menu.Refresh();

        if (chat.UsesKeyboard)
            hintUntil = -1;
    }

    private void OnGUI()
    {
        if (CurrentSession is { } chat && channel != null && CanShow)
        {
            var input = Event.current;
            if (chat.IsOpen && input.type == EventType.KeyDown && keys.IsOpeningKey(input.keyCode, input.character))
                input.Use();
            overlay ??= new ChatOverlay();
            overlay.Draw(chat, channel.Menu, hintUntil);
        }
        if (session is not { IsOpen: true, InMenu: false })
            overlay?.ReleaseFocus();
    }

    private static void Submit(ChatSession chat) =>
        chat.Submit(PhotonNetwork.LocalPlayer.ActorNumber, Time.unscaledTimeAsDouble, Send);

    private static bool Send(string payload) =>
        PhotonNetwork.RaiseEvent(ChatPacket.Code, payload, RaiseEventOptions.Default, SendOptions.SendReliable);

    public void OnEvent(EventData packet)
    {
        if (packet.Code == ChatPacket.Code && CanChat)
            CurrentSession?.Receive(packet, Time.unscaledTimeAsDouble, CanReceiveFrom);
    }

    internal static bool CanReceiveFrom(RoomPlayer sender) =>
        GlobalPlayerData.TryGetPlayerData(sender, out var preferences) && preferences != null
        && preferences.canCommunicateWith && !preferences.isBlocked && !preferences.isMuted;
}
