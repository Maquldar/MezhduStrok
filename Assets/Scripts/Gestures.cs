using System;
using System.Collections.Generic;
using UnityEngine;

// 20 жестов.

// 1. Перенести предмет и отпустить.
class Carry : Gizmo
{
    public Vector2 a, b; public string hint = "неси";
    Transform ring;
    Vector2 Spot(double v) => Vector2.Lerp(a, b, Part(v));
    protected override void Build()
    {
        for (int i = 0; i <= 8; i++) { var q = Vector2.Lerp(a, b, i / 8f); sc.Ball(q.x, q.y, .12f, Art.Red); }
        ring = sc.G(a.x, a.y);
        for (int i = 0; i < 12; i++) { float an = i * Mathf.PI / 6; sc.Ball(Mathf.Cos(an) * .55f, Mathf.Sin(an) * .55f, .16f, Art.Red, ring); }
        Label(Vector2.Lerp(a, b, .5f) + new Vector2(1.1f, 0), hint);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down && Near(m.pos, Spot(v), .9f)) grab = true;
        if (!grab) return false;
        var ab = b - a;
        v = Snap(Vector2.Dot(m.pos - a, ab) / ab.sqrMagnitude);
        if (m.up || !m.held) { grab = false; return true; }
        return false;
    }
    public override void Draw(double v) { var q = Spot(v); Sc.Move(ring, q.x, q.y); ring.localScale = Vector3.one * (grab ? 1.2f : Pulse); }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        yield return Down(Spot(now())); yield return Hold(Spot(target)); yield return Up(Spot(target));
    }
}

// 2. Оттянуть как рогатку и отпустить.
class Sling : Gizmo
{
    public Vector2 anchor; public float length = 2.6f;
    Transform knob; Action<float, float, float, float> band;
    Vector2 Spot(double v) => anchor + Vector2.left * (.4f + Part(v) * length);
    protected override void Build()
    {
        sc.Ball(anchor.x, anchor.y, .28f, Sc.Dark);
        band = sc.Rope(Art.Red, .09f, -.3f);
        knob = Disc(anchor, .6f, Art.Red);
        Label(anchor + new Vector2(-length / 2, .75f), "◄ оттяни и отпусти");
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down && Near(m.pos, Spot(v), .8f)) grab = true;
        if (!grab) return false;
        v = Snap((anchor.x - m.pos.x - .4f) / length);
        if (m.up || !m.held) { grab = false; return true; }
        return false;
    }
    public override void Draw(double v) { var q = Spot(v); Sc.Move(knob, q.x, q.y); band(anchor.x, anchor.y, q.x, q.y); }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        yield return Down(Spot(now())); yield return Hold(Spot(target)); yield return Up(Spot(target));
    }
}

// 3. Поймать плавающий пузырь с нужным числом.
class Bubbles : Gizmo
{
    public Vector2 center; public double[] values; public Color color = Art.Water;
    Transform[] b;
    float time;
    Vector2 Spot(int i) => center + new Vector2((i - (values.Length - 1) / 2f) * 1.25f + Mathf.Sin(time * 1.3f + i * 2) * .25f, Mathf.Sin(time * 1.9f + i * 1.7f) * .55f);
    protected override void Build()
    {
        b = new Transform[values.Length];
        for (int i = 0; i < values.Length; i++) b[i] = Disc(Spot(i), .95f, color == Art.Water ? Art.Ink : color, N(values[i]));
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        time += dt;
        if (m.down)
            for (int i = 0; i < values.Length; i++)
                if (Near(m.pos, Spot(i), .55f)) { v = values[i]; return true; }
        return false;
    }
    public override void Draw(double v) { for (int i = 0; i < b.Length; i++) { var q = Spot(i); Sc.Move(b[i], q.x, q.y); } }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now) { yield return Down(Spot(Array.IndexOf(values, target))); }
}

// 4. Остановить маятник над нужным делением.
class Pendulum : Gizmo
{
    public Vector2 pivot;
    Transform arm; TextMesh read;
    float t; bool running;
    public override bool Live => running;
    Vector2 Button => pivot + new Vector2(0, -2.1f);
    protected override void Build()
    {
        for (int i = 0; i <= Count; i++) { var d = Dir(i / (float)Count) * 1.55f; sc.Ball(pivot.x + d.x, pivot.y + d.y, .1f, Sc.Dark); }
        arm = sc.G(pivot.x, pivot.y);
        sc.Box(0, -.7f, .08f, 1.4f, Sc.Dark, arm);
        sc.Ball(0, -1.45f, .42f, Art.Red, arm, -.2f);
        Tile(Button, 1.3f, .55f, Art.Red, "СТОП");
        read = Label(pivot + new Vector2(0, .35f), "", .34f, Art.Ink);
    }
    static Vector2 Dir(float k) { float a = Mathf.Lerp(-60, 60, k) * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), -Mathf.Cos(a)); }
    public override void Reset() { running = false; t = 0; }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        bool over = Near(m.pos, Button, .7f) || Near(m.pos, pivot + Vector2.down, 1.6f);
        if (m.down && over && running) { running = false; return true; }
        if (over) running = true;          // качается, пока курсор рядом
        if (running) { t += dt; int n = Count, i = (int)(t / .3f) % (2 * n); v = Value(i <= n ? i : 2 * n - i); }
        return false;
    }
    public override void Draw(double v) { Sc.Turn(arm, Mathf.Lerp(-60, 60, Part(v))); read.text = N(v); }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        var away = new Pointer2 { pos = Button };
        while (Math.Abs(now() - target) > 1e-6) yield return away;
        yield return Down(Button);
    }
}

// 5. Старт — счёт идёт сам — стоп.
class CountStop : Gizmo
{
    public Vector2 at; public string start = "СТАРТ", stop = "СТОП";
    TextMesh tip; Transform knob;
    float t; bool running;
    public override bool Live => running;
    protected override void Build()
    {
        knob = Disc(at, 1.25f, Art.Red);
        tip = Label(at, start, .21f, Sc.White);
    }
    public override void Reset() { running = false; }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down && Near(m.pos, at, .8f))
        {
            if (running) { running = false; return true; }
            running = true; t = 0; v = p.min;
            return false;
        }
        if (running) { t += dt; { int n = Count, i = (int)(t / .6f) % (2 * n); v = Value(i <= n ? i : 2 * n - i); } }   // туда и обратно
        return false;
    }
    public override void Draw(double v) { tip.text = running ? stop : start; knob.localScale = Vector3.one * (running ? .9f : Pulse); }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        yield return Down(at);
        while (Math.Abs(now() - target) > 1e-6) yield return Away;
        yield return Down(at);
    }
}

// 6. Добавлять щелчками по одному.
class Taps : Gizmo
{
    public Vector2 at; public string word; public Color color = Sc.Dark;
    Transform knob; Transform[] pile;
    protected override void Build()
    {
        needsButton = true; fix = -1;
        knob = Disc(at, 1.1f, color, "+1", .4f);
        Label(at + new Vector2(0, -.85f), word);
        pile = new Transform[21];
        for (int i = 0; i < pile.Length; i++) pile[i] = sc.Ball(at.x - 1.0f + i % 7 * .33f, at.y + .75f + i / 7 * .33f, .3f, color);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down && Near(m.pos, at, .65f)) v = Value(Index(v) + 1);
        return false;
    }
    public override void Draw(double v)
    {
        for (int i = 0; i < pile.Length; i++) pile[i].gameObject.SetActive(i < Index(v));
        knob.localScale = Vector3.one * Pulse;
    }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now) { while (Math.Abs(now() - target) > 1e-6) yield return Down(at); }
}

// 7. Перетаскивать предметы со склада в цель.
class DragIn : Gizmo
{
    public Vector2 shelf, zone; public string what; public Color color = Art.Wood;
    Transform ghost;
    bool fromShelf;
    protected override void Build()
    {
        needsButton = true;
        Tile(shelf, 1.3f, .7f, color, what, .26f);
        Label(shelf + new Vector2(0, -.75f), "тащи отсюда");
        for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; sc.Ball(zone.x + Mathf.Cos(a) * 1.2f, zone.y + Mathf.Sin(a) * .9f, .1f, Sc.Green); }
        ghost = Tile(shelf, .9f, .45f, color);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down && Near(m.pos, shelf, .75f)) { grab = true; fromShelf = true; }
        else if (m.down && Near(m.pos, zone, 1.1f)) { grab = true; fromShelf = false; }
        if (!grab) return false;
        Sc.Move(ghost, m.pos.x, m.pos.y);
        if (m.up || !m.held)
        {
            grab = false;
            bool inside = Near(m.pos, zone, 1.3f);
            if (fromShelf && inside) v = Value(Index(v) + 1);
            else if (!fromShelf && !inside) v = Value(Index(v) - 1);
        }
        return false;
    }
    public override void Draw(double v) => ghost.gameObject.SetActive(grab);
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        while (Math.Abs(now() - target) > 1e-6)
        {
            bool add = now() < target;
            yield return Down(add ? shelf : zone); yield return Up(add ? zone : shelf);
        }
    }
}

// 8. Сначала всего слишком много — лишнее выбрасывать.
class Unload : Gizmo
{
    public Vector2 at; public string word; public Color color = Sc.Dark;
    Transform[] items;
    public override double Start0 => p.max;
    Vector2 Spot(int i) => at + new Vector2(i % 4 * .62f, i / 4 * .5f);
    protected override void Build()
    {
        needsButton = true; fix = 1;
        items = new Transform[Count];
        for (int i = 0; i < items.Length; i++) items[i] = Tile(Spot(i), .56f, .44f, color);
        Label(at + new Vector2(.9f, -.55f), word);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (!m.down) return false;
        for (int i = 0; i < items.Length; i++)
            if (Near(m.pos, Spot(i), .3f)) { v = Value(Index(v) - 1); break; }
        return false;
    }
    public override void Draw(double v) { for (int i = 0; i < items.Length; i++) items[i].gameObject.SetActive(i < Index(v)); }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now) { while (Math.Abs(now() - target) > 1e-6) yield return Down(Spot(0)); }
}

// 9. Крутить ручку по кругу.
class Crank : Gizmo
{
    public Vector2 at; public string word = "крути";
    Transform knob;
    float last, turned;
    protected override void Build()
    {
        needsButton = true;
        for (int i = 0; i < 24; i++) { float a = i * Mathf.PI / 12; sc.Ball(at.x + Mathf.Cos(a) * .85f, at.y + Mathf.Sin(a) * .85f, .17f, Art.Wood); }
        knob = sc.G(at.x, at.y);
        sc.Box(0, .42f, .16f, .85f, Sc.Dark, knob);
        sc.Ball(0, .85f, .48f, Art.Red, knob, -.2f);
        sc.Ball(0, 0, .36f, Models.Gold, knob, -.3f);
        Label(at + new Vector2(0, -1.25f), word);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        var d = m.pos - at;
        float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        if (m.down && d.magnitude < 1.5f) { grab = true; last = angle; turned = 0; }
        if (!m.held) grab = false;
        if (!grab) return false;
        turned -= Mathf.DeltaAngle(last, angle);
        last = angle;
        while (turned >= 30) { turned -= 30; v = Value(Index(v) + 1); }
        while (turned <= -30) { turned += 30; v = Value(Index(v) - 1); }
        return false;
    }
    public override void Draw(double v) => Sc.Turn(knob, -30 * Index(v));
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        float a = 90;
        Vector2 P() => at + new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * .85f;
        yield return Down(P());
        while (Math.Abs(now() - target) > 1e-6) { a += now() < target ? -31 : 31; yield return Hold(P()); }
        yield return Away;
    }
}

// 10. Качать: водить вверх-вниз, каждый взмах — порция.
class Pump : Gizmo
{
    public Vector2 at; public string word;
    Transform handle;
    float y; bool up;
    protected override void Build()
    {
        needsButton = true; fix = -1;
        sc.Box(at.x, at.y - .6f, .8f, 1.3f, Sc.Gray, null, .2f);
        handle = sc.G(at.x, at.y + .5f);
        sc.Box(0, -.45f, .12f, .9f, Sc.Dark, handle);
        sc.Box(0, 0, 1.3f, .25f, Art.Red, handle, -.2f);
        Label(at + new Vector2(0, -1.55f), word);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down && Near(m.pos, at, 1.4f)) { grab = true; up = false; }
        if (!m.held) grab = false;
        if (!grab) return false;
        y = Mathf.Clamp(m.pos.y - at.y, -.4f, 1f);
        if (!up && y > .6f) up = true;
        else if (up && y < .1f) { up = false; v = Value(Index(v) + 1); }
        return false;
    }
    public override void Draw(double v) => Sc.Move(handle, at.x, at.y + (grab ? y : .5f));
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        yield return Down(at);
        while (Math.Abs(now() - target) > 1e-6) { yield return Hold(at + Vector2.up * .8f); yield return Hold(at); }
        yield return Away;
    }
}

// 11. Две педали по очереди: дважды одну — не считается.
class Pedals : Gizmo
{
    public Vector2 at; public string left = "Л", right = "П";
    Transform l, r;
    int next;
    Vector2 L => at + Vector2.left * .65f;
    Vector2 R => at + Vector2.right * .65f;
    protected override void Build()
    {
        needsButton = true; fix = -1;
        l = Tile(L, 1.1f, .6f, Sc.Dark, left);
        r = Tile(R, 1.1f, .6f, Sc.Dark, right);
        Label(at + new Vector2(0, -.65f), "по очереди!");
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down && Near(m.pos, next == 0 ? L : R, .55f)) { next = 1 - next; v = Value(Index(v) + 1); }
        return false;
    }
    public override void Draw(double v)
    {
        l.localScale = Vector3.one * (next == 0 ? Pulse * 1.1f : .85f);
        r.localScale = Vector3.one * (next == 1 ? Pulse * 1.1f : .85f);
    }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now) { while (Math.Abs(now() - target) > 1e-6) yield return Down(next == 0 ? L : R); }
}

// 12. Щёлкнуть точное место на линейке.
class Ruler : Gizmo
{
    public Vector2 a, b; public string word;
    Transform flag;
    Vector2 Spot(double v) => Vector2.Lerp(a, b, Part(v));
    bool Vertical => Mathf.Abs(b.y - a.y) > Mathf.Abs(b.x - a.x);
    protected override void Build()
    {
        sc.Bar(a.x, a.y, b.x, b.y, .08f, Art.Wood, null, -.2f);
        for (int i = 0; i <= Count; i++) { var q = Spot(Value(i)); sc.Box(q.x, q.y, Vertical ? .3f : .05f, Vertical ? .05f : .3f, Sc.Dark, null, -.3f); }
        flag = Disc(a, .36f, Art.Red);
        Label((Vertical ? b : (a + b) / 2) + new Vector2(0, .55f), word);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        var ab = b - a;
        float k = Vector2.Dot(m.pos - a, ab) / ab.sqrMagnitude;
        if (k < -.08f || k > 1.08f || !Near(m.pos, a + ab * k, .6f)) return false;
        v = Snap(k);                              // флажок идёт за курсором
        return m.down;
    }
    public override void Draw(double v) { var q = Spot(v); Sc.Move(flag, q.x, q.y); }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now) { yield return Down(Spot(target)); }
}

// 13. Крутить колесо мыши (или тачпад) над предметом.
class Scroll : Gizmo
{
    public Vector2 at; public string word;
    Transform drum;
    float sum;
    protected override void Build()
    {
        needsButton = true;
        drum = sc.Wheel(at.x, at.y, 1.3f, Sc.Dark);
        Label(at + new Vector2(0, -.95f), word);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (!Near(m.pos, at, 1.2f)) return false;
        sum += m.scroll;
        if (Mathf.Abs(sum) >= .9f) { v = Value(Index(v) + (sum > 0 ? 1 : -1)); sum = 0; }
        return false;
    }
    public override void Draw(double v) => Sc.Turn(drum, -25 * Index(v));
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        while (Math.Abs(now() - target) > 1e-6) yield return new Pointer2 { pos = at, scroll = now() < target ? 1 : -1 };
    }
}

// 14. Растянуть предмет за края.
class Stretch : Gizmo
{
    public Vector2 at; public string word;
    Transform l, r; Action<float, float, float, float> line;
    float Half(double v) => .5f + Part(v) * 1.7f;
    protected override void Build()
    {
        needsButton = true;
        line = sc.Rope(Art.Red, .14f, -.3f);
        l = Disc(at, .55f, Art.Red, "◄", .26f);
        r = Disc(at, .55f, Art.Red, "►", .26f);
        Label(at + new Vector2(0, .6f), word);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        float h = Half(v);
        if (m.down && (Near(m.pos, at + Vector2.left * h, .55f) || Near(m.pos, at + Vector2.right * h, .55f))) grab = true;
        if (!m.held) grab = false;
        if (grab) v = Snap((Mathf.Abs(m.pos.x - at.x) - .5f) / 1.7f);
        return false;
    }
    public override void Draw(double v)
    {
        float h = Half(v);
        Sc.Move(l, at.x - h, at.y); Sc.Move(r, at.x + h, at.y);
        line(at.x - h, at.y, at.x + h, at.y);
    }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        yield return Down(at + Vector2.right * Half(now())); yield return Hold(at + Vector2.right * Half(target)); yield return Away;
    }
}

// 15. Повернуть стрелку прибора.
class Dial : Gizmo
{
    public Vector2 at; public string word;
    Transform needle;
    static Vector2 Dir(float k) { float a = (1 - k) * Mathf.PI; return new Vector2(Mathf.Cos(a), Mathf.Sin(a)); }
    protected override void Build()
    {
        needsButton = true;
        for (int i = 0; i <= Count; i++)
        {
            var d = Dir(i / (float)Count);
            sc.Ball(at.x + d.x * 1.35f, at.y + d.y * 1.35f, .11f, Sc.Dark);
            if (i % 2 == 0) sc.Text(at.x + d.x * 1.75f, at.y + d.y * 1.75f, N(Value(i)), .19f, Art.Ink, null, -.6f);
        }
        needle = sc.G(at.x, at.y);
        sc.Box(.6f, 0, 1.2f, .1f, Art.Red, needle, -.3f);
        sc.Ball(0, 0, .35f, Sc.Dark, needle, -.3f);
        Label(at + new Vector2(0, -.5f), word);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        var d = m.pos - at;
        if (m.down && d.magnitude < 1.8f && d.y > -.3f) grab = true;
        if (!m.held) grab = false;
        if (grab) v = Snap(1 - Mathf.Atan2(Mathf.Max(0, d.y), d.x) / Mathf.PI);
        return false;
    }
    public override void Draw(double v) => Sc.Turn(needle, 180 * (1 - Part(v)));
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        var to = at + Dir(Part(target)) * 1.2f;
        yield return Down(at + Vector2.up); yield return Hold(to); yield return Away;
    }
}

// 16. Нарисовать высоту одним движением снизу вверх.
class SwipeUp : Gizmo
{
    public Vector2 at; public float length = 3; public string word;
    Transform line, top;
    protected override void Build()
    {
        sc.Ball(at.x, at.y, .45f, Art.Red, null, -.3f);
        line = sc.Box(at.x, at.y, .16f, .1f, Art.Red, null, -.3f, .1f);
        top = Disc(at, .3f, Art.Marker);
        Label(at + new Vector2(0, length + .4f), word);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down && Near(m.pos, at, .7f)) grab = true;
        if (!grab) return false;
        v = Snap((m.pos.y - at.y) / length);
        if (m.up || !m.held) { grab = false; return true; }
        return false;
    }
    public override void Draw(double v)
    {
        float h = grab ? Part(v) * length : 0;
        line.localScale = new Vector3(.16f, h, .1f);
        Sc.Move(line, at.x, at.y + h / 2); Sc.Move(top, at.x, at.y + h);
    }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        var to = at + Vector2.up * (Part(target) * length);
        yield return Down(at); yield return Hold(to); yield return Up(to);
    }
}

// 17. Набрать ответ на калькуляторе.
class Keypad : Gizmo
{
    public Vector2 at;
    static readonly string[] Keys = { "7", "8", "9", "4", "5", "6", "1", "2", "3", "C", "0", "OK" };
    TextMesh screen;
    string typed = "";
    Vector2 Spot(int i) => at + new Vector2((i % 3 - 1) * .62f, -(i / 3) * .52f);
    protected override void Build()
    {
        Tile(at + new Vector2(0, -.5f), 2.05f, 2.85f, Art.Ink);
        for (int i = 0; i < 12; i++) Tile(Spot(i), .55f, .45f, i == 11 ? Sc.Green : i == 9 ? Art.Red : Sc.Gray, Keys[i], .26f);
        sc.Box(at.x, at.y + .6f, 1.8f, .5f, Sc.White, null, -.3f, .1f);
        screen = Label(at + new Vector2(0, .6f), "", .32f, Art.Ink);
        Label(at + new Vector2(0, 1.15f), "набери ответ");
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (!m.down) return false;
        for (int i = 0; i < 12; i++)
        {
            if (!Near(m.pos, Spot(i), .29f)) continue;
            if (i == 9) typed = "";
            else if (i == 11)
            {
                if (typed == "") return false;
                v = double.Parse(typed); typed = ""; return true;
            }
            else if (typed.Length < 4) typed += Keys[i];
        }
        return false;
    }
    public override void Draw(double v) => screen.text = typed == "" ? "_" : typed;
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        foreach (char c in target.ToString("0")) yield return Down(Spot(Array.IndexOf(Keys, c.ToString())));
        yield return Down(Spot(11));
    }
}

// 18. Собрать нужную сумму из гирь разного веса.
class Chips : Gizmo
{
    public Vector2 at; public string unit;
    static readonly int[] Mult = { 1, 2, 5 };
    Vector2 Spot(int i) => at + new Vector2(i * .95f, 0);
    protected override void Build()
    {
        needsButton = true; fix = -1;
        for (int i = 0; i < 3; i++) Disc(Spot(i), .6f + i * .13f, Sc.Dark, "+" + N(p.step * Mult[i]), .2f);
        Disc(Spot(3), .65f, Art.Red, "сброс", .18f);
        Label(at + new Vector2(1.4f, -.7f), "сложи из гирь, " + unit);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (!m.down) return false;
        for (int i = 0; i < 3; i++) if (Near(m.pos, Spot(i), .45f)) v = Value(Index(v) + Mult[i]);
        if (Near(m.pos, Spot(3), .4f)) v = p.min;
        return false;
    }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        yield return Down(Spot(3));
        while (Math.Abs(now() - target) > 1e-6)
        {
            int left = Index(target) - Index(now());
            yield return Down(Spot(left >= 5 ? 2 : left >= 2 ? 1 : 0));
        }
    }
}

// 19. Выбрать предмет из ряда.
class Choose : Gizmo
{
    public Vector2 at; public double[] values; public string[] names; public float[] sizes; public Color color = Art.Ink;
    Vector2 Spot(int i) => at + new Vector2((i - (values.Length - 1) / 2f) * 1.15f, 0);
    protected override void Build()
    {
        for (int i = 0; i < values.Length; i++)
        {
            float d = sizes != null ? sizes[i] : 1;
            if (names == null) Disc(Spot(i), d, color, N(values[i]));
            else Tile(Spot(i), 1.05f, .85f, color, names[i] + "\n" + N(values[i]), .24f);
        }
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down)
            for (int i = 0; i < values.Length; i++)
                if (Near(m.pos, Spot(i), .57f)) { v = values[i]; return true; }
        return false;
    }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now) { yield return Down(Spot(Array.IndexOf(values, target))); }
}

// 20. Зажать и отпустить, пока сила растёт и падает.
class Charge : Gizmo
{
    public Vector2 at; public string word = "ДЕРЖИ";
    Transform knob, fill;
    float t;
    protected override void Build()
    {
        knob = Disc(at, 1.15f, Art.Red);
        Label(at, word, .21f, Sc.White);
        sc.Box(at.x + .95f, at.y, .3f, 1.5f, Sc.Dark);
        fill = sc.Box(at.x + .95f, at.y - .7f, .22f, .1f, Art.Marker, null, -.3f);
    }
    public override bool Tick(Pointer2 m, ref double v, float dt)
    {
        if (m.down && Near(m.pos, at, .8f)) { grab = true; t = 0; v = p.min; }
        if (!grab) return false;
        if (m.up || !m.held) { grab = false; return true; }
        t += dt;
        int n = Count, i = (int)(t / .28f) % (2 * n);
        v = Value(i <= n ? i : 2 * n - i);
        return false;
    }
    public override void Draw(double v)
    {
        knob.localScale = Vector3.one * (grab ? .9f : Pulse);
        float h = .05f + 1.4f * Part(v);
        fill.localScale = new Vector3(.22f, h, .5f);
        Sc.Move(fill, at.x + .95f, at.y - .72f + h / 2);
    }
    public override IEnumerable<Pointer2> Bot(double target, Func<double> now)
    {
        yield return Down(at);
        while (Math.Abs(now() - target) > 1e-6) yield return Hold(at);
        yield return Up(at);
    }
}
