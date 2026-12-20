using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;

namespace ChatDeTexto;

internal sealed class VoiceMenu(VoiceSettings settings)
{
    private enum Row { Voice, Speed, Pitch, Volume, Speak, Listen, HearSelf }

    private readonly List<SpeechVoice> voices = new();
    private Task? loading;
    private int index;
    private Row selected;
    private double noticeUntil;
    internal string Status { get; private set; } = "";
    internal string Notice => Time.unscaledTimeAsDouble < noticeUntil ? Status : "";
    internal const int Count = (int)Row.HearSelf + 1;
    internal int Selection => (int)selected;
    internal event Action<string>? Changed;

    internal void Refresh()
    {
        if (loading == null || loading.IsCompleted)
            loading = LoadAsync();
    }

    private async Task LoadAsync()
    {
        Status = "Buscando vozes...";
        try
        {
            var installed = await Task.Run(SpeechEngine.Voices);
            voices.Clear();
            voices.AddRange(installed);
            index = Math.Max(0, voices.FindIndex(v => v.Name == settings.Voice));
            Status = voices.Count == 0 ? "Nenhuma voz disponível." : "";
        }
        catch (Exception error) when (error is IOException or Win32Exception or UnauthorizedAccessException
            or TimeoutException or InvalidDataException)
        {
            ReportError("Não foi possível listar as vozes.", error);
        }
    }

    internal async Task<SpeechVoice?> SelectedVoiceAsync()
    {
        loading ??= LoadAsync();
        await loading;
        return voices.Count == 0 ? null : voices[index];
    }

    internal void ReportError(string message, Exception error)
    {
        Notify(message);
        Debug.LogWarning($"Chat de texto · {message} {error.GetType().Name}");
    }

    internal void Notify(string message)
    {
        Status = message;
        noticeUntil = Time.unscaledTimeAsDouble + 5;
    }

    internal void Move(int direction) => selected = (Row)((Selection + direction + Count) % Count);

    internal void ToggleSpeak() => Change(Row.Speak, 1);

    internal void ToggleListen() => Change(Row.Listen, 1);

    internal void Change(int direction) => Change(selected, direction);

    private void Change(Row row, int direction)
    {
        switch (row)
        {
            case Row.Voice:
                if (voices.Count == 0)
                    return;
                index = (index + direction + voices.Count) % voices.Count;
                settings.Voice = voices[index].Name;
                break;
            case Row.Speed: settings.Speed += direction; break;
            case Row.Pitch: settings.Pitch += direction; break;
            case Row.Volume: settings.Volume += direction * 10; break;
            case Row.Speak: settings.Speak = !settings.Speak; break;
            case Row.Listen: settings.Listen = !settings.Listen; break;
            case Row.HearSelf: settings.HearSelf = !settings.HearSelf; break;
        }
        Status = "";
        Changed?.Invoke(ShortcutNotice(row));
    }

    private string ShortcutNotice(Row row) => row switch
    {
        Row.Speak => settings.Speak ? "F7   Envio com voz ligado" : "F7   Envio com voz desligado",
        Row.Listen => settings.Listen ? "F8   TTS dos outros ligado" : "F8   TTS dos outros desligado",
        _ => ""
    };

    internal (string Label, string Choice) Describe(int row) => (Row)row switch
    {
        Row.Voice => ("Voz", voices.Count == 0 ? "..." : voices[index].Name),
        Row.Speed => ("Velocidade", settings.Speed.ToString("+0;-0;Normal")),
        Row.Pitch => ("Tom", settings.Pitch.ToString("+0;-0;Normal")),
        Row.Volume => ("Volume local", $"{settings.Volume}%"),
        Row.Speak => ("Enviar com voz", settings.Speak ? "Sim" : "Não"),
        Row.Listen => ("Ouvir os outros", settings.Listen ? "Sim" : "Não"),
        Row.HearSelf => ("Ouvir minha voz", settings.HearSelf ? "Sim" : "Não"),
        _ => throw new ArgumentOutOfRangeException(nameof(row))
    };
}
