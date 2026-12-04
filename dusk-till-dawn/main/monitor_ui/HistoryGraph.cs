using System;
using System.Collections.Generic;
using Godot;

// A value's recent history as a small line: higher is closer to its limit, so a rising line is trouble coming.
public partial class HistoryGraph : Control
{
    private static readonly Color Track = new(1f, 1f, 1f, 0.08f);
    private const float LineWidth = 2f;

    private float[] _dangers = [];
    private Func<float, Color> _colorFor = _ => Colors.White;

    public void SetDangers(IReadOnlyList<float> dangers, Func<float, Color> colorFor)
    {
        if (_dangers.Length != dangers.Count)
        {
            _dangers = new float[dangers.Count];
        }

        for (var i = 0; i < dangers.Count; i++)
        {
            _dangers[i] = Mathf.Clamp(dangers[i], 0f, 1f);
        }

        _colorFor = colorFor;
        QueueRedraw();
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Track);
        if (_dangers.Length < 2)
        {
            return;
        }

        float step = Size.X / (_dangers.Length - 1);
        for (var i = 1; i < _dangers.Length; i++)
        {
            DrawLine(PointAt(i - 1, step), PointAt(i, step), _colorFor(_dangers[i]), LineWidth);
        }
    }

    private Vector2 PointAt(int index, float step)
    {
        float usable = Size.Y - LineWidth;
        return new Vector2(index * step, LineWidth / 2f + usable * (1f - _dangers[index]));
    }
}
