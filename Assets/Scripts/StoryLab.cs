using System;
using System.Collections.Generic;
using UnityEngine;

// Сцена, собранная под конкретную задачу: свои участники, метки, стрелки сил и столбики энергии.
// Весь опыт всегда показывается за 3 секунды: долгие процессы ускоряются, мгновенные замедляются.
public class Scene2D
{
    public class Actor
    {
        public string look, name;
        public Func<double, double> x, y;           // метры; y — высота
        public readonly List<(string label, float dx, float dy)> forces = new List<(string, float, float)>();
    }
    public class Mark { public double a, b; public string label; public bool up; }

    public double T;                                // сколько длится на самом деле
    public string tu = "с", du = "м";
    public bool vertical;                           // есть движение по высоте
    public bool oneLane;                            // участники на одной дорожке
    public Scene2D Flat() { oneLane = true; return this; }
    public readonly List<Actor> actors = new List<Actor>();
    public readonly List<Mark> marks = new List<Mark>();
    public readonly List<(string name, Func<double, double> value, string unit)> bars = new List<(string, Func<double, double>, string)>();

    public Scene2D(double time) { T = double.IsNaN(time) || time <= 0 || double.IsInfinity(time) ? 1 : time; }
    public Scene2D U(string distance, string time) { du = distance; tu = time; return this; }
    // участник на земле
    public Scene2D A(string look, string name, Func<double, double> x) => A(look, name, x, t => 0);
    public Scene2D A(string look, string name, Func<double, double> x, Func<double, double> y)
    {
        actors.Add(new Actor { look = look, name = name, x = x, y = y });
        return this;
    }
    public Scene2D F(string label, float dx, float dy) { actors[actors.Count - 1].forces.Add((label, dx, dy)); return this; }
    public Scene2D M(double at, string label) { marks.Add(new Mark { a = at, b = at, label = label }); return this; }
    public Scene2D Z(double from, double to, string label) { marks.Add(new Mark { a = from, b = to, label = label }); return this; }
    public Scene2D H(double height, string label) { marks.Add(new Mark { a = height, label = label, up = true }); vertical = true; return this; }
    public Scene2D Up() { vertical = true; return this; }
    public Scene2D B(string name, Func<double, double> value, string unit) { bars.Add((name, value, unit)); return this; }
}

public class StoryLab : Lab
{
    public const double Seconds = 3;
    readonly Func<double[], Scene2D> make;

    public StoryLab(Stories.Story story)
    {
        title = story.title; make = story.scene;
        foreach (var x in story.vars)
        {
            double step = x.v == 0 ? 1 : Math.Pow(10, Math.Floor(Math.Log10(Math.Abs(x.v))) - 1);
            Add(x.name, x.unit, x.v, x.v > 0 ? step : Math.Min(0, x.v * 2), Math.Max(Math.Abs(x.v) * 2, 1), step);
        }
        // При любой комбинации ползунков общая масса должна оставаться больше массы части.
        if (story.id == "7.66") vars[0].min = vars[1].max + vars[0].step;
    }

    public Scene2D Current
    {
        get
        {
            var v = new double[vars.Count];
            for (int i = 0; i < v.Length; i++) v[i] = vars[i].v;
            return make(v);
        }
    }

    public override void Reset() { base.Reset(); }
    public override void Tick(float dt)
    {
        if (!running) return;
        var s = Current;
        t += dt * s.T / Seconds;
        if (t >= s.T) { t = s.T; End(false, $"Прошло {Short(s.T)} {s.tu} (показано за {N(Seconds)} секунды)."); }
    }
    protected override void Step(double dt) { }

    static string Short(double v) => Math.Abs(v) >= 100 ? Math.Round(v).ToString("0") : Math.Abs(v) >= 1 ? N(Math.Round(v, 2)) : v.ToString("0.#####").Replace('.', ',');

    public override void Draw(Rect r)
    {
        var s = Current;
        double now = running || over ? Math.Min(t, s.T) : 0;
        float ground = r.yMax - 48;
        Sky(r, ground);

        // подбор масштаба по всему пути
        double minX = 0, maxX = 1e-9, maxY = 1e-9;
        foreach (var a in s.actors)
            for (int i = 0; i <= 40; i++)
            {
                double at = s.T * i / 40, x = a.x(at), y = a.y(at);
                minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); maxY = Math.Max(maxY, y);
            }
        foreach (var m in s.marks) if (m.up) maxY = Math.Max(maxY, m.a); else { minX = Math.Min(minX, m.a); maxX = Math.Max(maxX, m.b); }
        if (maxX - minX < 1e-6) maxX = minX + 1;

        float left = r.x + 190, width = r.width - 340 - (s.bars.Count > 0 ? 170 : 0);
        double Safe(double v) => double.IsNaN(v) || double.IsInfinity(v) ? 0 : v;
        float X(double x) => left + (float)((x - minX) / (maxX - minX)) * width;
        float Y(double y) => ground - (s.vertical ? (float)(y / maxY) * (ground - r.y - 90) : 0);

        foreach (var m in s.marks)
        {
            if (m.up) { if (m.label == "") continue; Fill(new Rect(r.x + 60, Y(m.a), r.width - 120, 2), Art.Ink); Text(r.x + 100, Y(m.a) - 10, m.label, Art.Ink, 13); }
            else if (m.b > m.a) { Fill(new Rect(X(m.a), ground - 6, X(m.b) - X(m.a), 10), Art.Ink); Text((X(m.a) + X(m.b)) / 2, ground + 16, m.label, Color.white, 14); }
            else { Flag(X(m.a), ground, ""); Text(X(m.a), ground + 16, m.label, Color.white, 14); }
        }

        for (int i = 0; i < s.actors.Count; i++)
        {
            var a = s.actors[i];
            double x = Safe(a.x(now)), y = Safe(a.y(now));
            // участники на одной высоте расходятся по дорожкам, чтобы не слипались
            int lane = 0;
            for (int j = 0; j < i; j++) if (!s.vertical && !s.oneLane) lane++;
            float px = X(x), py = Y(y) - lane * 72;
            if (lane > 0) Fill(new Rect(r.x, py, r.width, 3), Art.Wood);
            if (s.vertical) for (int k = 1; k < 24; k++) { double at = now * k / 24; Disc(X(Safe(a.x(at))), Y(Safe(a.y(at))) - 16, 4, Art.Line); }
            Sprite(a.look, px, py, (float)x, i);
            Text(px, py - 74, a.name, Art.Ink, 13);
            foreach (var f in a.forces) Force(px + Mathf.Sign(f.dx) * 30, py - 24 + Mathf.Sign(f.dy) * 14, f.dx, f.dy, f.dy > 0 ? Art.Ink : f.dy < 0 ? Sc.Green : f.dx < 0 ? Art.Ink : Art.Red, f.label);
        }

        for (int i = 0; i < s.bars.Count; i++)
        {
            var b = s.bars[i];
            double max = 1e-9;
            for (int k = 0; k <= 20; k++) max = Math.Max(max, Math.Abs(b.value(s.T * k / 20)));
            double val = b.value(now);
            float bx = r.xMax - 160 + i * 52, h = (float)(Math.Abs(val) / max) * (r.height - 150);
            Fill(new Rect(bx, ground - 20 - h, 34, h), i % 2 == 0 ? Art.Marker : Art.Water);
            Text(bx + 17, ground - 30 - h, running || over ? Short(val) : "?", Art.Ink, 13);
            Text(bx + 17, ground + 16, $"{b.name}", Color.white, 13);
        }

        string rate = s.T > Seconds * 1.2 ? $"   ·   ускорено ×{Short(s.T / Seconds)}" : s.T < Seconds / 1.2 ? $"   ·   замедлено ×{Short(Seconds / s.T)}" : "";
        Text(r.center.x, r.y + 16, $"t = {Short(now)} {s.tu}{rate}", Art.Ink, 18);
    }

    // Рисунки участников: каждый узнаётся с одного взгляда.
    static void Sprite(string look, float x, float y, float travelled, int index)
    {
        var colors = new[] { Art.Red, Art.Water, Sc.Green, Art.Marker };
        var c = colors[index % 4];
        void Wheels(float d, params float[] at) { foreach (var w in at) { Disc(x + w, y - d / 2, d, Color.black); Disc(x + w, y - d / 2, d * .4f, Art.Line); } }
        void Box(float dx, float dy, float w, float h, Color col) => Fill(new Rect(x + dx, y + dy, w, h), col);
        float swing = Mathf.Sin(Time.time * 10) * 8;
        switch (look)
        {
            case "car": case "police":
                Box(-38, -36, 76, 20, c); Box(-20, -54, 38, 20, c); Box(-14, -50, 12, 12, Color.white); Box(3, -50, 12, 12, Color.white);
                if (look == "police") { Box(-10, -62, 9, 8, Art.Red); Box(1, -62, 9, 8, Art.Water); }
                Wheels(24, -22, 22); break;
            case "bus":
                Box(-52, -62, 104, 48, c); for (int i = 0; i < 5; i++) Box(-46 + i * 20, -54, 14, 16, Color.white);
                Wheels(22, -32, 32); break;
            case "truck":
                Box(-54, -52, 70, 36, Art.Wood); Box(20, -44, 34, 28, c); Box(34, -40, 14, 12, Color.white);
                Wheels(24, -40, -10, 36); break;
            case "train":
                for (int i = 0; i < 3; i++) { Box(-78 + i * 54, -46, 48, 32, c); Box(-70 + i * 54, -40, 12, 12, Color.white); Box(-50 + i * 54, -40, 12, 12, Color.white); Disc(x - 68 + i * 54, y - 9, 18, Color.black); Disc(x - 40 + i * 54, y - 9, 18, Color.black); }
                Box(62, -60, 10, 16, Art.Ink); break;
            case "man": case "child":
                float k = look == "child" ? .75f : 1;
                Disc(x, y - 52 * k, 20 * k, Art.Ink); Line(x, y - 44 * k, x, y - 20 * k, 6, Art.Ink);
                Line(x, y - 20 * k, x - 10 - swing, y, 5, Art.Ink); Line(x, y - 20 * k, x + 10 + swing, y, 5, Art.Ink);
                Line(x, y - 38 * k, x - 16, y - 26 * k + swing / 2, 5, c); Line(x, y - 38 * k, x + 16, y - 26 * k - swing / 2, 5, c); break;
            case "bike":
                Wheels(30, -22, 22); Line(x - 22, y - 15, x, y - 34, 4, c); Line(x, y - 34, x + 22, y - 15, 4, c); Disc(x, y - 60, 18, Art.Ink); Line(x, y - 52, x, y - 34, 6, Art.Ink); break;
            case "cheetah":
                Box(-30, -34, 56, 18, Art.Marker); Disc(x + 32, y - 36, 22, Art.Marker);
                for (int i = 0; i < 4; i++) Line(x - 24 + i * 16, y - 18, x - 24 + i * 16 + (i % 2 == 0 ? swing : -swing), y, 4, Art.Wood);
                Line(x - 30, y - 30, x - 52, y - 46, 4, Art.Wood); break;
            case "plane":
                Box(-44, -34, 80, 18, c); Disc(x + 36, y - 25, 18, c); Box(-44, -52, 12, 20, c); Line(x - 4, y - 25, x - 26, y - 2, 9, Art.Ink); break;
            case "boat":
                Box(-40, -26, 80, 20, c); Line(x - 40, y - 26, x - 52, y - 36, 6, c); Line(x, y - 26, x, y - 66, 4, Art.Wood); Box(2, -64, 26, 24, Art.Paper); break;
            case "bullet":
                Box(-12, -34, 20, 12, Art.Ink); Disc(x + 8, y - 28, 12, Art.Ink); for (int i = 1; i < 4; i++) Box(-14 - i * 14, -29, 8, 2, Art.Red); break;
            case "ball": Disc(x, y - 17, 34, c); Disc(x - 6, y - 23, 8, Color.white); break;
            case "stone": Disc(x, y - 16, 32, Sc.Gray); Disc(x + 8, y - 24, 14, Sc.Gray); break;
            case "rocket":
                Box(-30, -40, 56, 24, c); Disc(x + 26, y - 28, 24, c); Box(-30, -52, 18, 12, Art.Ink); Box(-30, -16, 18, 10, Art.Ink);
                Box(-42 - Mathf.PingPong(Time.time * 50, 10), -35, 14 + Mathf.PingPong(Time.time * 50, 10), 14, Art.Marker); break;
            case "lift": Box(-30, -58, 60, 58, c); Box(-24, -50, 48, 46, Art.Paper); Line(x, y - 58, x, y - 300, 3, Art.Ink); break;
            case "planet": Disc(x, y - 30, 66, c); Disc(x - 14, y - 40, 18, Sc.Green); break;
            default: Box(-26, -44, 52, 44, look == "crate" ? Art.Wood : c); Line(x - 26, y - 44, x + 26, y, 3, Art.Ink); break;
        }
    }
}
