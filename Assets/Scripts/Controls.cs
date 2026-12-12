using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// У каждой задачи своё действие. Что получилось по физике — решает Levels.cs, здесь только руки игрока.
public struct Pointer2
{
    public Vector2 pos;                 // в координатах сцены задачи
    public bool down, held, up;
    public float scroll;
}

public abstract partial class Gizmo
{
    public string verb, how;            // что написано в панели именно на этом уровне
    public bool needsButton;            // запуск отдельной кнопкой ПУСК, а не самим действием
    public Transform root;
    public int fix;                     // кнопка на табло для хода в обратную сторону: −1, +1 или нет
    protected Sc sc;
    protected Problem p;
    protected bool grab;

    public virtual bool Live => grab;
    public virtual double Start0 => p.start;
    public virtual void Reset() => grab = false;
    public abstract bool Tick(Pointer2 m, ref double v, float dt);     // true — запускай опыт
    public virtual void Draw(double v) { }
    // Как это действие выполнил бы игрок — по этому кадр за кадром проверяется управление.
    public abstract IEnumerable<Pointer2> Bot(double target, Func<double> now);
    protected virtual void Build() { }

    protected int Count => (int)Math.Round((p.max - p.min) / p.step);
    protected int Index(double v) => (int)Math.Round((v - p.min) / p.step);
    protected double Value(int i) => Math.Round(p.min + Mathf.Clamp(i, 0, Count) * p.step, 3);
    protected double Snap(float t) => Value((int)Math.Round(Mathf.Clamp01(t) * Count));
    protected float Part(double v) => (float)((v - p.min) / (p.max - p.min));
    protected static string N(double v) => v.ToString("0.##", new CultureInfo("ru-RU"));
    protected static bool Near(Vector2 a, Vector2 b, float r) => (a - b).sqrMagnitude < r * r;
    protected static float Pulse => 1 + Mathf.Sin(Time.time * 5) * .08f;

    protected static Pointer2 Away => new Pointer2 { pos = new Vector2(99, 99) };
    protected static Pointer2 Down(Vector2 at) => new Pointer2 { pos = at, down = true, held = true };
    protected static Pointer2 Hold(Vector2 at) => new Pointer2 { pos = at, held = true };
    protected static Pointer2 Up(Vector2 at) => new Pointer2 { pos = at, up = true };

    protected TextMesh Label(Vector2 at, string s, float size = .3f, Color? c = null) => sc.Text(at.x, at.y, s, size, c ?? Art.Red, null, -.9f);
    protected Transform Disc(Vector2 at, float d, Color c, string s = null, float size = .3f)
    {
        var g = sc.G(at.x, at.y);
        sc.Ball(0, 0, d, c, g);
        if (s != null) sc.Text(0, 0, s, size, Sc.White, g, -.56f);
        return g;
    }
    protected Transform Tile(Vector2 at, float w, float h, Color c, string s = null, float size = .3f)
    {
        var g = sc.G(at.x, at.y);
        sc.Box(0, 0, w, h, c, g);
        if (s != null) sc.Text(0, 0, s, size, Sc.White, g, -.3f);
        return g;
    }

    public static Gizmo Create(int section, int index, Transform parent, Problem problem)
    {
        var g = Make(section, index);
        g.p = problem;
        g.root = Art.Group(parent, "Gizmo");
        g.sc = new Sc(g.root);
        g.Build();
        return g;
    }
}
