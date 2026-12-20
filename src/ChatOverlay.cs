using UnityEngine;

namespace ChatDeTexto;

internal sealed class ChatOverlay
{
    private const string Field = "ChatDeTexto.Draft";
    private static readonly Color Panel = new Color32(16, 18, 20, 225);
    private static readonly Color Accent = new Color32(255, 178, 74, 255);
    private int fieldId;
    private readonly GUIStyle message = new()
    {
        fontSize = 19, wordWrap = true, richText = false,
        normal = { textColor = Color.white }
    };
    private readonly GUIStyle label = new()
    {
        fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft,
        normal = { textColor = Accent }, clipping = TextClipping.Clip, richText = false
    };
    private readonly GUIStyle input = new()
    {
        fontSize = 20, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip, richText = false,
        normal = { textColor = Color.white }, focused = { textColor = Color.white }
    };

    internal void Draw(ChatSession chat, VoiceMenu menu, double hintUntil)
    {
        double now = Time.unscaledTimeAsDouble;
        var lines = chat.History.Lines;
        string notice = menu.Notice;
        if (notice.Length == 0 && now < hintUntil)
            notice = "Enter   Chat da sala      F9   Vozes";
        if (!chat.InMenu && !chat.IsOpen && notice.Length == 0
            && (lines.Count == 0 || !lines[^1].IsRecent(now)))
            return;

        var previous = GUI.matrix;
        float scale = Mathf.Max(0.75f, Screen.height / 1080f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        try
        {
            if (chat.InMenu)
                DrawMenu(menu, Screen.width / scale, Screen.height / scale);
            else
                DrawPanel(chat, scale, now, notice);
        }
        finally
        {
            GUI.matrix = previous;
        }
    }

    private void DrawPanel(ChatSession chat, float scale, double now, string notice)
    {
        float width = Mathf.Min(530, Screen.width / scale - 48);
        float bottom = Screen.height * 0.72f / scale;
        if (chat.IsOpen)
            DrawEditor(chat, new Rect(24, bottom - 110, width, 106));
        else if (notice.Length > 0)
            DrawHint(bottom, notice);
        DrawHistory(chat, new Rect(24, 48, width, bottom - 164), now);
    }

    private void DrawMenu(VoiceMenu menu, float width, float height)
    {
        float w = Mathf.Min(width - 30, 606);
        float x = (width - w) / 2;
        float y = (height - 410) / 2;
        Fill(new Rect(x, y, w, 410), Panel);
        Fill(new Rect(x, y, w, 4), Accent);
        GUI.Label(new Rect(x + 20, y + 12, w - 40, 36), "VOZ DO CHAT", label);
        for (int i = 0; i < VoiceMenu.Count; i++)
        {
            var row = menu.Describe(i);
            float top = y + 52 + i * 39;
            if (i == menu.Selection)
                Fill(new Rect(x + 10, top, w - 20, 38), new Color(1, 0.65f, 0.22f, 0.22f));
            GUI.Label(new Rect(x + 22, top, 190, 38), row.Label, label);
            GUI.Label(new Rect(x + 218, top, w - 240, 38), row.Choice, input);
        }
        string hint = menu.Status.Length == 0 ? "Setas para escolher e ajustar" : menu.Status;
        GUI.Label(new Rect(x + 22, y + 334, w - 40, 28), hint, input);
        GUI.Label(new Rect(x + 22, y + 366, w - 40, 28), "Enter   Ouvir prévia       Esc   Voltar       Ajustes salvos", label);
    }

    private void DrawEditor(ChatSession chat, Rect box)
    {
        Fill(box, Panel);
        Fill(new Rect(box.x, box.y, 4, box.height), Accent);
        string hint = chat.Notice.Length > 0 ? chat.Notice : "SALA     Enter envia     Esc cancela";
        GUI.Label(new Rect(box.x + 16, box.y + 4, box.width - 110, 26), hint, label);
        GUI.Label(new Rect(box.xMax - 87, box.y + 4, 86, 26), $"{chat.Draft.Length}/{ChatPacket.Limit}", label);
        var field = new Rect(box.x + 16, box.y + 32, box.width - 32, 36);
        GUI.SetNextControlName(Field);
        chat.Draft = GUI.TextField(field, chat.Draft, ChatPacket.Limit, input);
        GUI.FocusControl(Field);
        fieldId = GUIUtility.keyboardControl;
        string speak = chat.Settings.Speak ? "sim" : "não";
        string listen = chat.Settings.Listen ? "sim" : "não";
        string controls = $"F7  Falar  {speak}     F8  Ouvir outros  {listen}     F9 ou Tab  Vozes";
        GUI.Label(new Rect(box.x + 16, box.y + 70, box.width - 32, 30), controls, label);
    }

    internal void ReleaseFocus()
    {
        if (fieldId != 0 && GUIUtility.keyboardControl == fieldId)
            GUIUtility.keyboardControl = 0;
        fieldId = 0;
    }

    private void DrawHint(float bottom, string notice)
    {
        float width = label.CalcSize(new GUIContent(notice)).x;
        Fill(new Rect(24, bottom - 42, width + 30, 38), Panel);
        GUI.Label(new Rect(38, bottom - 42, width + 1, 38), notice, label);
    }

    private void DrawHistory(ChatSession chat, Rect area, double now)
    {
        if (Event.current.type != EventType.Repaint)
            return;

        var lines = chat.History.Lines;
        float bottom = area.yMax;
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            var line = lines[i];
            if (!chat.IsOpen && !line.IsRecent(now))
                break;
            var content = new GUIContent(line.Text);
            float height = message.CalcHeight(content, area.width - 32) + 16;
            if (bottom - height < area.y)
                break;
            Fill(new Rect(area.x, bottom - height, area.width, height), Panel);
            GUI.Label(new Rect(area.x + 16, bottom - height + 8, area.width - 32, height), content, message);
            bottom -= height + 3;
        }
    }

    private static void Fill(Rect box, Color tint)
    {
        GUI.DrawTexture(box, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, tint, 0, 0);
    }
}
