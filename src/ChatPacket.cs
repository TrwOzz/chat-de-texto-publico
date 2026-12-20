using System;
using System.Globalization;
using System.Text;
using ExitGames.Client.Photon;

namespace ChatDeTexto;

internal sealed class ChatPacket(string text, int voiceId)
{
    internal const byte Code = 176;
    internal const int Limit = 180;
    private const string Prefix = "cw.chat/1:";
    internal string Text { get; } = text;
    internal int VoiceId { get; } = voiceId;

    internal string Encode() => Prefix + VoiceId.ToString("X8") + Text;

    internal static ChatPacket? Decode(EventData packet)
    {
        if (packet.Code != Code || packet.Sender <= 0 || packet.CustomData is not string payload)
            return null;
        int start = Prefix.Length + 8;
        if (payload.Length <= start || payload.Length > start + Limit || !payload.StartsWith(Prefix, StringComparison.Ordinal))
            return null;

        if (!int.TryParse(payload.Substring(Prefix.Length, 8), NumberStyles.AllowHexSpecifier,
            CultureInfo.InvariantCulture, out int id) || id < 0)
            return null;
        string message = Clean(payload.Substring(start));
        return message.Length == 0 ? null : new ChatPacket(message, id);
    }

    internal static string Clean(string text) => SingleLine(text, Limit);

    private static string SingleLine(string text, int limit)
    {
        var line = new StringBuilder();
        int length = Math.Min(limit, text.Length);
        for (int i = 0; i < length; i++)
        {
            char c = text[i];
            if (i + 1 < length && char.IsSurrogatePair(text, i))
                line.Append(c).Append(text[++i]);
            else if (char.IsWhiteSpace(c))
                line.Append(' ');
            else if (!char.IsSurrogate(c) && !char.IsControl(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format)
                line.Append(c);
        }
        return line.ToString().Trim();
    }

    internal static string SenderName(string? nickname, int actor)
    {
        string name = SingleLine(nickname ?? string.Empty, 32);
        return name.Length == 0 ? $"Jogador #{actor}" : $"{name} #{actor}";
    }
}
