using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChatDeTexto;

internal sealed class ChatKeyboard(Func<KeyCode, bool> legacy, Func<Key, bool> modern, Func<bool> openKeyHeld)
{
    private bool suppressOpeningKey;

    private bool Pressed(KeyCode code, Key key) => legacy(code) || modern(key);

    private bool OpenPressed => Pressed(KeyCode.T, Key.T);
    private bool Enter => Pressed(KeyCode.Return, Key.Enter) || Pressed(KeyCode.KeypadEnter, Key.NumpadEnter);

    internal bool CapturesGameInput(ChatSession chat) => chat.UsesKeyboard || OpenPressed;

    internal bool IsOpeningKey(KeyCode code, char character) =>
        suppressOpeningKey && (code == KeyCode.T || character is 't' or 'T');

    internal void Read(ChatSession chat, VoiceMenu menu, Action<ChatSession> submit, Action preview)
    {
        if (suppressOpeningKey && (!openKeyHeld() || OpenPressed))
            suppressOpeningKey = false;

        if (Pressed(KeyCode.F9, Key.F9) || (chat.IsOpen && Pressed(KeyCode.Tab, Key.Tab)))
            chat.InMenu = !chat.InMenu;
        else if (Pressed(KeyCode.F7, Key.F7))
            menu.ToggleSpeak();
        else if (Pressed(KeyCode.F8, Key.F8))
            menu.ToggleListen();
        else if (chat.InMenu)
            ReadMenu(chat, menu, preview);
        else
            ReadEditor(chat, submit);
    }

    private void ReadEditor(ChatSession chat, Action<ChatSession> submit)
    {
        if (!chat.IsOpen && OpenPressed)
        {
            suppressOpeningKey = true;
            chat.Open();
        }
        else if (chat.IsOpen && Pressed(KeyCode.Escape, Key.Escape))
            chat.Close();
        else if (chat.IsOpen && Enter)
            submit(chat);
    }

    private void ReadMenu(ChatSession chat, VoiceMenu menu, Action preview)
    {
        if (Pressed(KeyCode.Escape, Key.Escape))
            chat.InMenu = false;
        else if (Pressed(KeyCode.UpArrow, Key.UpArrow))
            menu.Move(-1);
        else if (Pressed(KeyCode.DownArrow, Key.DownArrow))
            menu.Move(1);
        else if (Pressed(KeyCode.LeftArrow, Key.LeftArrow))
            menu.Change(-1);
        else if (Pressed(KeyCode.RightArrow, Key.RightArrow))
            menu.Change(1);
        else if (Enter)
            preview();
    }
}
