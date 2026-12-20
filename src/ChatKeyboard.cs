using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ChatDeTexto;

internal sealed class ChatKeyboard(Func<KeyCode, bool> legacy, Func<Key, bool> modern)
{
    private bool Pressed(KeyCode code, Key key) => legacy(code) || modern(key);

    private bool Enter => Pressed(KeyCode.Return, Key.Enter) || Pressed(KeyCode.KeypadEnter, Key.NumpadEnter);

    internal void Read(ChatSession chat, VoiceMenu menu, Action<ChatSession> submit, Action preview)
    {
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
        if (chat.IsOpen && Pressed(KeyCode.Escape, Key.Escape))
            chat.Close();
        else if (Enter)
        {
            if (chat.IsOpen)
                submit(chat);
            else
                chat.Open();
        }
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
