using System;
using UnityEngine;
using static Sc;

public static partial class Scenes
{
    // ================= НИТИ И БЛОКИ =================
    static Action<double, float> Well(Sc s)
    {
        for (int i = 0; i < 4; i++) s.Box(0, .2f + i * .4f, 2.4f - i % 2 * .1f, .36f, Gray, null, .3f);
        s.Box(-1.2f, 2.8f, .2f, 3.2f, Art.Wood, null, .2f); s.Box(1.2f, 2.8f, .2f, 3.2f, Art.Wood, null, .2f);
        s.Box(0, 4.55f, 3.2f, .25f, Art.Red);
        var wheel = s.Wheel(0, 4.1f, .8f, Art.Wood);
        var a = s.Rope(Sand); var b = s.Rope(Sand);
        var bucket = s.G(-.4f, 1);
        s.Box(0, 0, .8f, .7f, Art.Wood, bucket, -.35f); s.Box(0, .3f, .85f, .1f, Dark, bucket, -.36f); s.Box(0, .38f, .65f, .06f, Art.Water, bucket, -.35f);
        var me = s.Person(3, 0, Art.Ink, 1.3f);
        var t = s.Text(3, 2.4f, "", .34f, Art.Ink);
        return (v, k) =>
        {
            float h = F(2 * (v / 6 - 10)) * k * k;
            float y = Mathf.Clamp(1.2f + h * .9f, .6f, 3.4f);
            Move(bucket, -.4f, y);
            a(-.4f, y + .45f, -.4f, 4.1f); b(.4f, 4.1f, 2.8f, .9f);
            Turn(wheel, -h * 200);
            t.text = v + " Н";
        };
    }

    static Action<double, float> Piano(Sc s)
    {
        s.Box(0, 5.6f, 10, .25f, Art.Wood);
        var piano = s.G(-1.5f, 0);
        s.Box(0, .9f, 2.6f, 1.4f, Dark, piano); s.Box(0, .75f, 2.3f, .25f, White, piano, -.3f, .1f);
        for (int i = 0; i < 10; i++) s.Box(-1 + i * .22f, .82f, .09f, .14f, Dark, piano, -.37f, .05f);
        var wheels = new Transform[6]; var ropes = new Action<float, float, float, float>[12];
        for (int i = 0; i < 6; i++) wheels[i] = s.Wheel(0, 0, .42f, Art.Red, null, -.3f);
        for (int i = 0; i < 12; i++) ropes[i] = s.Rope(Sand, .04f, -.3f);
        var pull = s.Rope(Sand, .07f);
        s.Person(4, 0, Art.Ink, 1.4f);
        var t = s.Text(4, 2.7f, "150 Н", .36f, Art.Ink);
        return (v, k) =>
        {
            int n = (int)v;
            float rise = n >= 4 ? (n == 4 ? k * 2 : k * 1) : n < 4 ? Mathf.Sin(k * 25) * .04f : 0;
            Move(piano, -1.5f, Mathf.Max(0, rise));
            float py = 2.3f + Mathf.Max(0, rise);
            for (int i = 0; i < 6; i++)
            {
                bool on = i < n;
                wheels[i].gameObject.SetActive(on);
                float x = -1.5f - (n - 1) * .25f + i * .5f;
                Move(wheels[i], x, py);
                ropes[i * 2](x - .21f, py, x - .21f, on ? 5.5f : py);
                ropes[i * 2 + 1](x + .21f, py, x + .21f, on ? 5.5f : py);
            }
            pull(-1.5f + (n - 1) * .25f + .2f, 5.5f, 3.8f, 1.2f);
            t.text = "тянешь 150 Н\nблоков: " + n;
        };
    }

    static Action<double, float> Elevator(Sc s)
    {
        s.Box(-1, 3, .18f, 6, Gray, null, .3f); s.Box(1.4f, 3, .18f, 6, Gray, null, .3f);
        for (int i = 1; i <= 3; i++) s.Box(2.6f, i * 1.5f, 2, .14f, i == 3 ? Green : Gray);
        s.Text(2.8f, 4.95f, "этаж: 4 м", .34f, Green);
        var wheel = s.Wheel(.2f, 6, .7f, Art.Wood);
        var cab = s.G(.2f, 0);
        s.Box(0, .08f, 2, .16f, Art.Red, cab); s.Box(-.95f, .8f, .1f, 1.4f, Art.Red, cab, .2f); s.Box(.95f, .8f, .1f, 1.4f, Art.Red, cab, .2f);
        s.Box(0, 1.55f, 2, .16f, Art.Red, cab);
        var w = s.G(-3, 3);
        s.Box(0, 0, 1, 1, Dark, w);
        var m = s.Text(0, 0, "", .3f, White, w, -.3f);
        var a = s.Rope(Dark); var b = s.Rope(Dark);
        return (v, k) =>
        {
            float h = F(20 * (v - 3) / (v + 3)) * k * k;
            float y = Mathf.Clamp(h * 1.12f, 0, 4.9f), wy = Mathf.Clamp(3.6f - h * .7f, .5f, 5);
            Move(cab, .2f, y); Move(w, -3, wy);
            a(.2f, y + 1.6f, .2f, 6); b(-.15f, 6, -3, wy + .5f);
            Turn(wheel, h * 150);
            m.text = v + " кг";
            s.Ride(.2f, y + .16f);
        };
    }

    static Action<double, float> Crane(Sc s)
    {
        s.Box(-4, 2.9f, .5f, 5.8f, Art.Marker, null, .2f);
        for (int i = 0; i < 9; i++) s.Bar(-4.22f, i * .6f, -3.78f, i * .6f + .6f, .06f, Dark, null, -.1f);
        s.Box(-1.2f, 5.75f, 6.4f, .35f, Art.Marker);
        var rope = s.Rope(Dark, .07f);
        var box = s.G(1, .5f);
        s.Box(0, 0, 1.2f, 1, Art.Wood, box); s.Text(0, 0, "хрупкое", .24f, White, box, -.3f);
        s.Box(3.4f, 4.4f, 2.4f, .2f, Green); s.Text(3.4f, 4.9f, "4 м за 2 с", .34f, Green);
        var t = s.Text(-1.6f, 3, "", .36f, Art.Red);
        return (v, k) =>
        {
            bool snap = v > 2.01 && k > .3f;
            float h = F(2 * v) * k * k;
            float y = snap ? Mathf.Max(.5f, .5f + F(2 * v) * .09f * .9f - (k - .3f) * 6) : .5f + h * .9f;
            Move(box, 1, y); Turn(box, snap ? (k - .3f) * 40 : 0);
            rope(1, 5.6f, 1, snap ? 3.8f : y + .5f);
            t.text = "T = " + (5 * (10 + v)).ToString("0") + " Н\nтрос: 60 Н";
        };
    }

    static Action<double, float> Scissors(Sc s)
    {
        s.Box(-1.5f, 1.5f, 9.6f, .25f, Art.Wood);
        for (int i = -1; i <= 1; i += 2) s.Box(-1.5f + i * 4.4f, .7f, .25f, 1.4f, Art.Wood, null, .2f);
        var cart = s.Cart(-5.6f, 1.2f, .7f, Art.Ink, 1.62f);
        s.Wheel(3.5f, 1.85f, .5f, Gray);
        var weight = s.Box(3.95f, 1.3f, .6f, .6f, Art.Red);
        var a = s.Rope(Sand); var b = s.Rope(Sand); var drop = s.Rope(Sand);
        var sc = s.G(0, 3.1f);
        s.Bar(-.3f, .4f, .3f, -.4f, .1f, Gray, sc); s.Bar(.3f, .4f, -.3f, -.4f, .1f, Gray, sc);
        s.Ball(-.33f, .5f, .3f, Art.Red, sc); s.Ball(.33f, .5f, .3f, Art.Red, sc);
        s.Flag(-5.6f + 6 * 1.25f, 1.62f, Green);
        s.Text(-5.6f + 6 * 1.25f, 3.7f, "6 м", .34f, Green);
        return (v, k) =>
        {
            float cut = F(v), tc = Mathf.Sqrt(2 * cut / 2.8f), vc = 2.8f * tc, T = tc + vc / 2, t = k * T;
            float d = t < tc ? 1.4f * t * t : cut + vc * (t - tc) - (t - tc) * (t - tc);
            float x = -5.6f + d * 1.25f, knot = -5.6f + cut * 1.25f + .6f;
            if (s.live) x = -5.6f + cut * 1.25f;             // игрок ловит место разреза: тележка едет за числом
            Move(cart, x, 1.62f); Move(sc, knot, 2.9f);
            bool done = t >= tc && k > 0;
            a(x + .6f, 2.1f, done ? knot : 3.5f, 2.1f);
            b(done ? knot : 3.5f, 2.1f, 3.5f, 2.1f);
            float wy = done ? Mathf.Max(.3f, 1.3f - (t - tc) * 2) : 1.4f - Mathf.Min(d, cut) * .12f;
            Move(weight, 3.95f, wy);
            drop(3.75f, 1.9f, 3.95f, wy + .3f);
        };
    }

    // ================= ЭНЕРГИЯ =================
    static Action<double, float> HighStriker(Sc s)
    {
        s.Box(0, 3, .5f, 6, Art.Red, null, .3f);
        for (int i = 0; i <= 5; i++) { s.Box(0, .6f + i * .9f, .7f, .06f, Art.Paper, null, .1f); s.Text(-.8f, .6f + i * .9f, i + " м", .26f, Art.Ink); }
        var bell = s.G(0, 5.5f);
        s.Ball(0, .15f, .9f, Models.Gold, bell); s.Box(0, -.15f, 1.1f, .2f, Models.Gold, bell);
        var puck = s.Box(0, .6f, .9f, .3f, Dark, null, -.3f);
        var me = s.Person(-2.6f, 0, Art.Ink, 1.3f);
        var ham = s.G(-2, 1);
        s.Bar(0, 0, 1.3f, 0, .12f, Art.Wood, ham); s.Box(1.4f, 0, .4f, .8f, Gray, ham);
        s.Box(-.6f, .15f, .9f, .3f, Art.Wood);
        return (v, k) =>
        {
            float u = Mathf.Clamp01((k - .25f) / .75f), h = F(v * v / 20) * (1 - (1 - u) * (1 - u));
            Turn(ham, k < .25f ? Mathf.Lerp(60, -25, k * 4) : -25);
            Move(puck, 0, Mathf.Min(.6f + h * .9f, 6.3f));
            Turn(bell, u > .9f && v >= 10 ? Mathf.Sin(Time.time * 30) * 14 : 0);
        };
    }

    static Action<double, float> Loop(Sc s)
    {
        const float R = 1.5f, cx = 1.5f, cy = 1.65f;
        for (int i = 0; i < 28; i++)
        {
            float a = i * Mathf.PI / 14, b = (i + 1) * Mathf.PI / 14;
            s.Bar(cx + Mathf.Cos(a) * R, cy + Mathf.Sin(a) * R, cx + Mathf.Cos(b) * R, cy + Mathf.Sin(b) * R, .12f, Art.Red, null, .2f);
        }
        s.Box(1, .08f, 10, .12f, Art.Red);
        var hill = s.Rope(Art.Red, .15f, .2f); var sup = s.Rope(Gray, .15f, .35f);
        var car = s.G(-5, 3.5f);
        s.Box(0, .3f, .8f, .4f, Art.Ink, car, -.2f); s.Wheel(-.25f, .1f, .25f, Dark, car, -.5f); s.Wheel(.25f, .1f, .25f, Dark, car, -.5f);
        var t = s.Text(-5, 5.4f, "", .34f, Art.Ink);
        return (v, k) =>
        {
            float h = F(v) * .72f;
            hill(-5.8f, h, -2.5f, .1f); sup(-5.8f, 0, -5.8f, h);
            float x, y, rot = 0;
            bool fail = v < 4.9;
            if (k < .3f) { float u = k / .3f; u *= u; x = Lerp(-5.6f, -2.5f, u); y = Lerp(h - .2f, .1f, u); }
            else if (k < .45f) { x = Lerp(-2.5f, cx, (k - .3f) / .15f); y = .12f; }
            else if (k < .8f)
            {
                float a = (k - .45f) / .35f * 2 * Mathf.PI - Mathf.PI / 2;
                x = cx + Mathf.Cos(a) * (R - .2f); y = cy + Mathf.Sin(a) * (R - .2f) - .2f; rot = a * Mathf.Rad2Deg + 90;
                if (fail && k > .58f) { x = cx + .5f - (k - .58f) * 3; y = Mathf.Max(.12f, 2.6f - (k - .58f) * (k - .58f) * 60); rot = k * 900; }
            }
            else { x = fail ? cx - .2f : cx + (k - .8f) * (v > 5.1 ? 40 : 22); y = .12f; }
            Move(car, Mathf.Min(x, 6.4f), y); Turn(car, rot);
            t.text = "H = " + v + " м";
            if (k < .45f) s.Ride(car.localPosition.x, y + .25f);
        };
    }

    static Action<double, float> Trampoline(Sc s)
    {
        for (int i = -1; i <= 1; i += 2) { s.Bar(i * 1.6f, 1.2f, i * 1.9f, 0, .18f, Art.Ink); }
        var a = s.Rope(Art.Red, .12f); var b = s.Rope(Art.Red, .12f);
        s.Box(-4, 2.1f, 1.8f, 4.2f, Gray, null, .2f);
        s.Text(-4, 4.9f, "2,5 м", .34f, Art.Red);
        s.Box(2.6f, .7f, .7f, .05f, Green); s.Text(3.6f, .7f, "−0,5 м", .3f, Green);
        var spring = s.Text(3.5f, 3, "", .34f, Art.Ink);
        return (v, k) =>
        {
            float dip = F((500 + Math.Sqrt(250000 + 2500 * v)) / v) * 1.4f;
            float x, y, sag = 0;
            if (k < .5f) { float u = k / .5f; x = Lerp(-3.4f, 0, Mathf.Min(1, u * 1.6f)); y = 4.2f - u * u * 3; }
            else { float u = (k - .5f) / .5f; sag = Mathf.Sin(u * Mathf.PI / 2) * dip; x = 0; y = 1.2f - sag; }
            a(-1.6f, 1.2f, x * (k < .5f ? 0 : 1), 1.2f - sag); b(0, 1.2f - sag, 1.6f, 1.2f);
            s.Ride(x, y);
            spring.text = "k = " + v + " Н/м";
        };
    }

    static Action<double, float> Bow(Sc s)
    {
        var me = s.Person(-.9f, 0, Art.Ink, 1.3f);
        s.Bar(0, .5f, .5f, .9f, .1f, Art.Wood); s.Bar(.5f, .9f, .5f, 1.5f, .1f, Art.Wood); s.Bar(.5f, 1.5f, 0, 1.9f, .1f, Art.Wood);
        var a = s.Rope(Dark, .03f); var b = s.Rope(Dark, .03f);
        var arrow = s.G(0, 1);
        s.Box(0, .5f, .07f, 1, Art.Wood, arrow, -.3f); s.Box(0, 1.05f, .2f, .2f, Gray, arrow, -.3f).localRotation = Quaternion.Euler(0, 0, 45);
        s.Box(0, .05f, .25f, .2f, Art.Red, arrow, -.3f);
        var balloon = s.Ball(0, 5.5f, .9f, Pink);
        s.Text(1.6f, 5.5f, "16 м", .34f, Art.Red);
        var t = s.Text(2.6f, 2, "", .34f, Art.Ink);
        return (v, k) =>
        {
            float draw = k < .2f ? F(v) * Mathf.Min(1, k * 8 + .99f) : 0;
            if (k <= 0) draw = F(v);
            float mx = -draw * 1.3f;
            a(0, .5f, mx, 1.2f); b(mx, 1.2f, 0, 1.9f);
            float u = Mathf.Clamp01((k - .2f) / .8f), h = F(100 * v * v) * (1 - (1 - u) * (1 - u));
            float y = k <= .2f ? 1.2f - F(v) : .8f + h * .22f;
            Move(arrow, .25f, Mathf.Min(y, 6.2f));
            balloon.localScale = Vector3.one * (v >= .4 && v < .42 && u > .97f ? 0 : .9f);
            t.text = "x = " + v.ToString("0.00") + " м";
        };
    }

    static Action<double, float> Wrecker(Sc s)
    {
        s.Box(-.5f, 5.8f, .4f, .4f, Art.Marker); s.Bar(-4.5f, 5.8f, -.5f, 5.8f, .25f, Art.Marker);
        s.Bar(-4.5f, 0, -4.5f, 5.8f, .3f, Art.Marker, null, .3f);
        var bricks = new Transform[18];
        for (int i = 0; i < 18; i++) bricks[i] = s.Box(.9f + i % 3 * .62f + i / 3 % 2 * .15f, .25f + i / 3 * .45f, .58f, .4f, i % 2 == 0 ? Art.Red : Sand);
        s.Box(5, 1, 1.6f, 2, Art.Water, null, .3f); s.Text(5, 2.6f, "дом: не задеть", .26f, Art.Ink);
        var rope = s.Rope(Dark, .08f, -.3f);
        var ball = s.Ball(0, 0, 1.1f, Dark, null, -.3f);
        var t = s.Text(-3, 4.6f, "", .34f, Art.Ink);
        return (v, k) =>
        {
            const float L = 4.8f;
            float th = Mathf.Acos(1 - Mathf.Min(.9f, F(v) / L));
            bool hit = k > .6f;
            float ang = !hit ? -th * Mathf.Cos(Mathf.Min(1, k / .6f) * Mathf.PI / 2) : v < 1.7 ? -(k - .6f) * th : 0;
            float x = -.5f + Mathf.Sin(ang) * L, y = 5.8f - Mathf.Cos(ang) * L;
            Move(ball, x, y); rope(-.5f, 5.8f, x, y);
            float boom = hit && v >= 1.7 ? (k - .6f) / .4f : 0;
            float power = v > 1.9 ? 3.2f : 1.4f;
            for (int i = 0; i < 18; i++)
            {
                float bx = .9f + i % 3 * .62f + i / 3 % 2 * .15f, by = .25f + i / 3 * .45f;
                Move(bricks[i], bx + boom * power * (1 + i % 4 * .3f), Mathf.Max(.2f, by + boom * (i % 5 - 1) - boom * boom * by * 1.3f));
                Turn(bricks[i], boom * (i * 53 % 180 - 90));
            }
            t.text = "h = " + v.ToString("0.0") + " м";
        };
    }

    // ================= ИМПУЛЬС =================
    static Action<double, float> Billiard(Sc s)
    {
        s.Box(0, 1, 12, .5f, Green); s.Box(0, .7f, 12.4f, .2f, Art.Wood);
        for (int i = -1; i <= 1; i += 2) s.Box(i * 5.4f, .35f, .4f, .7f, Art.Wood);
        float hole = -1 + 6 * .8f;
        s.Ball(hole, 1.2f, .75f, Dark, null, .1f); s.Text(hole, 2.3f, "луза: 6 м", .3f, Art.Ink);
        var cue = s.Ball(-3.5f, 1.55f, .6f, White);
        var ball = s.Ball(-1, 1.55f, .6f, Art.Red);
        var stick = s.G(-4, 1.55f);
        s.Bar(-2.5f, .25f, 0, 0, .12f, Art.Wood, stick);
        return (v, k) =>
        {
            float u = Mathf.Clamp01((k - .2f) / .8f);
            Move(stick, k < .2f ? -4.4f + k * 6 : -3.2f, 1.55f);
            Move(cue, k < .2f ? Lerp(-3.5f, -1.6f, k * 5) : -1.6f, 1.55f);
            float x = -1 + F(2 * v) * u * .8f;
            bool sunk = v > 2.8 && v < 3.2 && u >= .98f;
            Move(ball, Mathf.Min(x, 5.8f), sunk ? 1.0f : 1.55f);
        };
    }

    static Action<double, float> PirateCannon(Sc s)
    {
        s.Box(0, .5f, 12, .9f, Art.Wood);
        s.Bar(2.5f, .9f, 2.5f, 5.8f, .25f, Art.Wood, null, .3f); s.Box(2.5f, 4.2f, 2.6f, 2.2f, Art.Paper, null, .35f, .05f);
        s.Ball(2.5f, 4.3f, .9f, Dark, null, .2f);
        float stopX = -.5f - 4 * .9f;
        s.Box(stopX - 1.1f, 1.35f, .25f, .8f, Art.Red);
        s.Text(stopX - .8f, 2.3f, "упор: 4 м", .3f, Art.Red);
        var gun = s.G(-.5f, .95f);
        s.Box(.3f, .65f, 1.8f, .65f, Dark, gun); s.Wheel(-.2f, .3f, .65f, Sand, gun, -.4f); s.Wheel(.7f, .3f, .65f, Sand, gun, -.4f);
        var ball = s.Ball(.7f, 1.6f, .45f, Dark, null, -.4f);
        var smoke = s.Ball(1, 1.6f, 1, White, null, -.3f);
        return (v, k) =>
        {
            float d = F(v / 10) * 2 * k / 2;       // м: u = v/20, время 2 с
            d = F(v / 10) * k;
            Move(gun, Mathf.Max(-.5f - d * .9f, -5.3f), .95f);
            Move(ball, .7f + F(v) * k * .2f, 1.6f);
            ball.localScale = Vector3.one * (k > 0 ? .45f : 0);
            smoke.localScale = Vector3.one * (k > 0 && k < .5f ? k * 4 : 0);
        };
    }

    static Action<double, float> BoatJump(Sc s)
    {
        s.Box(1.6f, .25f, 9, .5f, Art.Water);
        s.Box(-5, .65f, 2.6f, 1.3f, Art.Wood); s.Text(-5, .65f, "берег", .34f, White);
        float dock = -.8f + 4 * 1.1f;
        s.Flag(dock + 1.5f, .4f, Green); s.Text(dock + .6f, 2.6f, "отплыть на 4 м", .3f, Green);
        var boat = s.G(-.8f, .5f);
        s.Box(0, .3f, 2.8f, .5f, Art.Red, boat); s.Box(0, .6f, 3.1f, .12f, Art.Wood, boat);
        var t = s.Text(0, 3.6f, "", .34f, Art.Ink);
        return (v, k) =>
        {
            float u = Mathf.Min(1, k * 3);
            float x = -.8f + F(2 * v) * k * 1.1f;
            Move(boat, Mathf.Min(x, 4.8f), .5f);
            s.Ride(Lerp(-.8f, -.8f - F(v) * 1.9f - .4f, u), Lerp(1.16f, 1.3f, u) + Mathf.Sin(u * Mathf.PI) * 1.4f - (u >= 1 && v < 1.4 ? .8f : 0));
            t.text = "прыжок " + v + " м/с";
        };
    }

    static Action<double, float> Skaters(Sc s)
    {
        s.Box(0, .1f, 13, .2f, Ice);
        Transform Skater(Color c, float x)
        {
            var g = s.G(x, .2f);
            s.Person(0, .05f, c, 1.7f, g);
            s.Box(0, .02f, .7f, .06f, Gray, g, -.3f);
            return g;
        }
        var me = Skater(Art.Ink, -.6f); var partner = Skater(Art.Red, .6f);
        var m = s.Text(0, 2.6f, "", .34f, Art.Red, partner);
        s.Text(0, 2.6f, "60 кг", .34f, Art.Ink, me);
        s.Flag(.6f + 3 * 1.6f, .2f, Green); s.Text(.6f + 3 * 1.6f, 2.4f, "3 м за 1 с", .28f, Green);
        return (v, k) =>
        {
            Move(me, -.6f - 2 * k * 1.6f, .2f);
            Move(partner, Mathf.Min(.6f + F(120 / v) * k * 1.6f, 6.2f), .2f);
            partner.localScale = Vector3.one * (.7f + F(v) / 130);
            Turn(me, k > 0 ? 10 : 0);
            m.text = v + " кг";
        };
    }

    static Action<double, float> SandWagon(Sc s)
    {
        s.Box(0, .05f, 13, .1f, Gray);
        s.Box(0, 5.2f, 1.6f, 1, Gray); s.Box(0, 4.5f, .7f, .5f, Gray);
        var bag = s.Box(0, 4, .9f, .6f, Sand);
        var wagon = s.Cart(-5, 2, .8f, Art.Red, .1f);
        var fill = s.Box(0, 1.2f, 1.7f, .1f, Sand, wagon);
        var sp = s.Text(3.5f, 3.2f, "", .4f, Art.Ink);
        s.Text(-3.5f, 2.4f, "6 м/с", .34f, Art.Red);
        s.Text(4, 2.3f, "поворот: 4 м/с", .3f, Green);
        return (v, k) =>
        {
            float u = 600 / F(100 + v), x = k < .5f ? Lerp(-5, 0, k * 2) : (k - .5f) * u * 2;
            bool derail = k > .85f && u > 4.1f;
            Move(wagon, x, derail ? (k - .85f) * 8 : .1f);
            Turn(wagon, derail ? -(k - .85f) * 300 : 0);
            float drop = Mathf.Clamp01((k - .38f) * 8);
            Move(bag, 0, Lerp(4, 1.3f, drop));
            bag.localScale = k < .5f ? new Vector3(.4f + F(v) / 100, .3f + F(v) / 150, .5f) : Vector3.zero;
            fill.localScale = new Vector3(1.7f, k < .5f ? 0 : F(v) / 120, .45f);
            sp.text = v + " кг песка\nv = " + (k < .5f ? 6 : u).ToString("0.0") + " м/с";
        };
    }
}
