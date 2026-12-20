using System;
using HarmonyLib;
using UnityEngine;

namespace ChatDeTexto;

[ContentWarningPlugin(Id, "1.0.3", true)]
internal static class ChatPlugin
{
    private const string Id = "br.chatdetexto";
    private static readonly ChatController Controller;

    static ChatPlugin()
    {
        var host = new GameObject("Chat de texto");
        UnityEngine.Object.DontDestroyOnLoad(host);
        Controller = host.AddComponent<ChatController>();

        var harmony = new Harmony(Id);
        var input = new HarmonyMethod(typeof(ChatPlugin), nameof(AllowGameInput));
        harmony.Patch(AccessTools.Method(typeof(GlobalInputHandler), nameof(GlobalInputHandler.CanTakeInput)), input);
        harmony.Patch(AccessTools.Method(typeof(EscapeMenu), nameof(EscapeMenu.Toggle), Type.EmptyTypes), input);
        harmony.Patch(AccessTools.Method(typeof(CursorClicker), "LateUpdate"), input);
    }

    private static bool AllowGameInput() => !Controller.BlocksGameInput;
}
