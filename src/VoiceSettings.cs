using System;
using UnityEngine;

namespace ChatDeTexto;

internal sealed class VoiceSettings
{
    private const string Key = "br.chatdetexto.";
    internal string Voice = "";
    internal bool Speak;
    internal bool Listen = true;
    internal bool HearSelf = true;
    private int speed;
    private int pitch;
    private int volume = 100;

    internal int Speed { get => speed; set => speed = Math.Clamp(value, -4, 4); }
    internal int Pitch { get => pitch; set => pitch = Math.Clamp(value, -6, 6); }
    internal int Volume { get => volume; set => volume = Math.Clamp(value, 0, 100); }

    internal static VoiceSettings Load() => new()
    {
        Voice = PlayerPrefs.GetString(Key + "voice", ""),
        Speak = PlayerPrefs.GetInt(Key + "speak", 0) == 1,
        Listen = PlayerPrefs.GetInt(Key + "listen", 1) == 1,
        HearSelf = PlayerPrefs.GetInt(Key + "self", 1) == 1,
        Speed = PlayerPrefs.GetInt(Key + "speed", 0),
        Pitch = PlayerPrefs.GetInt(Key + "pitch", 0),
        Volume = PlayerPrefs.GetInt(Key + "volume", 100)
    };

    internal void Save()
    {
        PlayerPrefs.SetString(Key + "voice", Voice);
        PlayerPrefs.SetInt(Key + "speak", Speak ? 1 : 0);
        PlayerPrefs.SetInt(Key + "listen", Listen ? 1 : 0);
        PlayerPrefs.SetInt(Key + "self", HearSelf ? 1 : 0);
        PlayerPrefs.SetInt(Key + "speed", Speed);
        PlayerPrefs.SetInt(Key + "pitch", Pitch);
        PlayerPrefs.SetInt(Key + "volume", Volume);
        PlayerPrefs.Save();
    }
}
