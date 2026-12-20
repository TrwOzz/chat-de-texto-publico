using System.Collections.Generic;

namespace ChatDeTexto;

internal sealed class ChatHistory
{
    private const int Capacity = 8;
    private readonly List<Line> lines = new(Capacity);

    internal readonly struct Line(int actor, string text, double time)
    {
        internal readonly int Actor = actor;
        internal readonly string Text = text;
        internal readonly double Time = time;
        internal bool IsRecent(double now) => now - Time < 10;
    }

    internal IReadOnlyList<Line> Lines => lines;

    internal bool CanPost(int actor, double now)
    {
        foreach (var line in lines)
            if (line.Actor == actor && now - line.Time < 0.5)
                return false;
        return true;
    }

    internal void Add(int actor, string author, string message, double now)
    {
        if (lines.Count == Capacity)
            lines.RemoveAt(0);
        lines.Add(new Line(actor, $"{author}: {message}", now));
    }
}
