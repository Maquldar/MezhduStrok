using System;
using UnityEngine;
using static Sc;

public static partial class Scenes
{
    // ================= РЫЧАГИ =================
    static float Tilt(double diff, double scale, float k) => Mathf.Clamp(F(diff / scale) * 40, -18, 18) * k;

    static Action<double, float> Seesaw(Sc s)
    {
        s.Box(0, .6f, 1, 1, Art.Wood, null, .1f).localRotation = Quaternion.Euler(0, 0, 45);
        var beam = s.G(0, 1.6f);
        s.Box(0, 0, 10, .2f, Art.Red, beam);
        s.Person(-2.25f, .1f, Art.Ink, 1.2f, beam); s.Text(-2.25f, -.5f, "40 кг, 1,5 м", .28f, Art.Ink, beam);
        var friend = s.Person(.8f, .1f, Green, 1, beam);
        var t = s.Text(1, -.5f, "", .28f, Green, beam);
        return (v, k) =>
        {
            float x = F(v) * 1.5f;
            Move(friend, x, .1f); Move(t.transform, x, -.5f); t.text = $"30 кг, {v} м";
            Turn(beam, Tilt(40 * 1.5 - 30 * v, 60, k));
        };
    }

    static Action<double, float> Boulder(Sc s)
    {
        s.Box(-2.4f, .25f, .7f, .5f, Gray, null, .1f).localRotation = Quaternion.Euler(0, 0, 0);
        var bar = s.G(-2.4f, .65f);
        s.Bar(-1, 0, 6, 0, .16f, Dark, bar);
        var rock = s.G(-3.6f, 1.6f);
        s.Ball(0, 0, 1.9f, Gray, rock); s.Ball(.4f, .5f, 1.1f, Gray, rock); s.Text(0, 0, "200 кг", .34f, White, rock, -1);
        var me = s.Person(3.4f, .8f, Art.Ink, 1.3f);
        var arrow = s.Text(3.4f, 3.2f, "", .4f, Art.Red);
        s.Text(.4f, .2f, "2 м", .28f, Art.Ink); s.Text(-3.3f, .2f, "0,25 м", .26f, Art.Ink);
        return (v, k) =>
        {
            float lift = v >= 250 ? k * (v > 250 ? 30 : 9) : Mathf.Sin(k * 30) * .6f;
            Turn(bar, -lift);
            Move(rock, -3.6f - (v > 250 ? k * k * 2.2f : 0), 1.6f + Mathf.Max(0, lift) * .022f);
            Turn(rock, v > 250 ? k * 120 : 0);
            Move(me, 3.4f, .8f - Mathf.Max(0, lift) * .08f * (v > 250 ? .4f : 1));
            arrow.text = "↓ " + v + " Н";
        };
    }

    static Action<double, float> Wheelbarrow(Sc s)
    {
        s.Box(0, .04f, 13, .08f, Art.Wood);
        var cart = s.G(-2, .45f);
        s.Wheel(0, 0, .85f, Dark, cart, -.4f);
        var body = s.G(0, 0, cart);
        s.Bar(0, 0, 3.6f, .35f, .14f, Art.Wood, body);
        s.Box(1.1f, .75f, 1.9f, .7f, Green, body);
        s.Ball(.9f, 1.3f, .8f, Sand, body); s.Ball(1.4f, 1.2f, .65f, Sand, body);
        s.Text(1.1f, .75f, "60 кг", .3f, White, body, -.3f);
        s.Bar(2.4f, .3f, 2.6f, -.4f, .1f, Art.Wood, body);
        var me = s.Person(2.1f, -.4f, Art.Ink, 1.3f);
        var t = s.Text(1.8f, 3, "", .4f, Art.Red);
        return (v, k) =>
        {
            float up = v >= 200 ? k * (v > 200 ? 45 : 11) : 0;
            Turn(body, up);
            Move(cart, -2 + (v == 200 ? k * 2.5f : 0), .45f);
            Move(me, cart.localPosition.x + 4.1f, 0);
            t.text = "↑ " + v + " Н";
        };
    }

    static Action<double, float> Steelyard(Sc s)
    {
        s.Bar(0, 6, 0, 4.6f, .1f, Dark);
        var beam = s.G(0, 4.6f);
        s.Bar(-1.4f, 0, 5.6f, 0, .18f, Models.Gold, beam);
        for (int i = 1; i <= 10; i++) { s.Box(i * .5f, .2f, .05f, .2f, Dark, beam); }
        s.Bar(-.6f, 0, -.6f, -1.2f, .05f, Dark, beam);
        s.Ball(-.6f, -2.1f, 1.8f, Green, beam); s.Text(-.6f, -2.1f, "арбуз 6 кг", .26f, White, beam, -1);
        var w = s.G(1, 0, beam);
        s.Bar(0, 0, 0, -.9f, .05f, Dark, w); s.Box(0, -1.2f, .6f, .6f, Dark, w); s.Text(0, -1.2f, "1 кг", .24f, White, w, -.3f);
        var t = s.Text(3, 5.4f, "", .34f, Art.Ink);
        return (v, k) =>
        {
            Move(w, F(v) * 5, 0);
            Turn(beam, Tilt(.6 - v, .6, k));
            t.text = "плечо " + v.ToString("0.0") + " м";
        };
    }

    static Action<double, float> TowerCrane(Sc s)
    {
        var all = s.G(0, 0);
        s.Box(0, 2.3f, .6f, 4.6f, Art.Marker, all, .2f);
        for (int i = 0; i < 7; i++) s.Bar(-.28f, i * .65f, .28f, i * .65f + .65f, .06f, Dark, all, -.1f);
        s.Box(.9f, 4.75f, 7.4f, .28f, Art.Marker, all);
        s.Bar(4.4f, 4.75f, 4.4f, 2.6f, .05f, Dark, all); s.Box(4.4f, 2.2f, 1.2f, .9f, Art.Wood, all); s.Text(4.4f, 2.2f, "2 т", .34f, White, all, -.3f);
        var weight = s.Box(-2.2f, 4.2f, 1, 1, Dark, all);
        var t = s.Text(-2.2f, 3, "", .34f, Art.Ink, all);
        s.Text(2.2f, 5.3f, "6 м", .3f, Art.Ink, all); s.Text(-1.3f, 5.3f, "3 м", .3f, Art.Ink, all);
        s.Box(0, .12f, 2.4f, .24f, Gray);
        return (v, k) =>
        {
            weight.localScale = new Vector3(.5f + F(v) * .17f, .4f + F(v) * .12f, .5f);
            t.text = v + " т";
            Turn(all, -Tilt(3 * v - 12, 12, k * k));
        };
    }

    // ================= АРХИМЕД =================
    static Action<double, float> Submarine(Sc s)
    {
        s.Box(0, 3, 13.4f, 6, Art.Water, null, .45f, .1f);
        s.Box(2.5f, 5.1f, 1.6f, 1.8f, Gray); s.Box(2.5f, .7f, 1.6f, 1.4f, Gray);
        s.Text(2.5f, 5.1f, "арка", .3f, White);
        var sub = s.G(-4, 2.8f);
        s.Box(0, 0, 1.8f, .9f, Art.Marker, sub); s.Ball(.9f, 0, .9f, Art.Marker, sub); s.Ball(-.9f, 0, .9f, Art.Marker, sub);
        s.Box(0, .65f, .6f, .45f, Art.Marker, sub); s.Box(0, 1.05f, .1f, .5f, Dark, sub);
        s.Ball(-.3f, 0, .4f, Ice, sub, -.35f); s.Ball(.4f, 0, .4f, Ice, sub, -.35f);
        var t = s.Text(-4, 5.4f, "", .34f, Art.Ink);
        return (v, k) =>
        {
            float dy = F(8 - 5 - v) * 1.1f;
            float x = -4 + k * 9;
            if (dy != 0) x = Mathf.Min(x, .4f);
            Move(sub, x, Mathf.Clamp(2.8f + dy * Mathf.Min(1, k * 2), .5f, 5.4f));
            t.text = $"балласт {v} кг";
        };
    }

    static Action<double, float> Balloon(Sc s)
    {
        s.Box(0, .05f, 13, .1f, Green);
        var all = s.G(0, .1f);
        var env = s.G(0, 3, all);
        s.Ball(0, 0, 2.4f, Art.Red, env); s.Ball(0, 0, 2.42f, Art.Marker, env).localScale = new Vector3(1, 2.42f, 2.45f);
        s.Box(0, .4f, 1.2f, .5f, Art.Wood, all);
        var a = s.Rope(Dark, .04f); var b = s.Rope(Dark, .04f);
        var t = s.Text(3.6f, 3, "", .36f, Art.Ink);
        s.Box(-3.5f, 4.3f, 2.4f, .2f, Gray); s.Text(-3.5f, 4.8f, "гнездо аиста", .28f, Art.Ink);
        return (v, k) =>
        {
            float size = .35f + F(v) / 650;
            env.localScale = Vector3.one * size;
            float y = .1f + (v > 505 ? k * 4 : v > 495 ? k * 1.8f : 0);
            Move(all, 0, y); Move(env, 0, 1.6f + size * 1.3f);
            a(-.5f, y + .65f, -size, y + 1.7f); b(.5f, y + .65f, size, y + 1.7f);
            s.Ride(0, y + .25f);
            t.text = $"V = {v} м³";
        };
    }

    static Action<double, float> Crown(Sc s)
    {
        s.Box(0, .2f, 4.4f, .4f, Art.Wood);
        for (int i = -1; i <= 1; i += 2) s.Box(i * 2, 1.4f, .2f, 2, Art.Ink);
        var water = s.Box(0, 1, 3.8f, 1.2f, Art.Water, null, .2f);
        var crown = s.G(0, 4.6f);
        s.Box(0, 0, 1.4f, .3f, Models.Gold, crown, -.2f);
        for (int i = -2; i <= 2; i++) { s.Box(i * .32f, .35f, .18f, .5f, Models.Gold, crown, -.2f); s.Ball(i * .32f, .65f, .22f, i % 2 == 0 ? Art.Red : Art.Water, crown, -.2f); }
        var mark = s.Box(2.6f, 1.6f, .7f, .08f, Art.Red);
        var t = s.Text(3.9f, 1.6f, "", .34f, Art.Red);
        var verdict = s.Text(0, 5.6f, "", .42f, Art.Red);
        s.Person(-3.6f, 0, Art.Ink, 1.5f);
        return (v, k) =>
        {
            Move(crown, 0, Lerp(4.6f, 1, k));
            float real = Mathf.Clamp01((k - .6f) * 2.5f) * 60;            // корона вытесняет 60 см³
            water.localScale = new Vector3(3.8f, 1.2f + real * .012f, .5f);
            Move(water, 0, .4f + (1.2f + real * .012f) / 2);
            float line = 1.6f + F(v) * .012f;
            Move(mark, 2.4f, line); Move(t.transform, 3.9f, line);
            t.text = $"честная: {v} см³";
            verdict.text = k >= 1 && Math.Abs(v - 50) < 1 ? "Вытеснено 60, а не 50 — в короне подмешано серебро!" : "";
        };
    }

    static Action<double, float> Raft(Sc s)
    {
        s.Box(0, .4f, 10, .8f, Art.Water);
        s.Box(-5.8f, .7f, 1.6f, 1.4f, Sand); s.Box(5.8f, .7f, 1.6f, 1.4f, Sand);
        var raft = s.G(-3.4f, .8f);
        var logs = new Transform[8];
        for (int i = 0; i < 8; i++) logs[i] = s.Wheel(-1.05f + i * .3f, 0, .34f, Art.Wood, raft, -.4f - i % 2 * .05f);
        var load = s.G(0, .2f, raft);
        s.Box(0, .5f, .9f, .9f, Art.Red, load); s.Text(0, .5f, "80 кг", .28f, White, load, -.3f);
        var t = s.Text(0, 3.2f, "", .36f, Art.Ink);
        return (v, k) =>
        {
            int n = (int)v;
            for (int i = 0; i < 8; i++) logs[i].gameObject.SetActive(i < n);
            float sink = n < 4 ? Mathf.Clamp01(k * 2) * (4 - n) * .35f : n == 4 ? .08f : -.05f;
            float x = -3.4f + (n == 4 ? k * 6.8f : n > 4 ? k * 2 : k * 1.5f);
            Move(raft, x, .85f - sink);
            t.text = "брёвен: " + n;
        };
    }

    static Action<double, float> Egg(Sc s)
    {
        s.Box(0, .2f, 7, .4f, Art.Wood);
        var water = s.Box(0, 2.3f, 3, 3.6f, Art.Water, null, .3f, .2f);
        for (int i = -1; i <= 1; i += 2) s.Box(i * 1.62f, 2.5f, .12f, 4.2f, White, null, .1f);
        var egg = s.Ball(0, .9f, .9f, Art.Paper);
        egg.localScale = new Vector3(.8f, 1.05f, .8f);
        var spoon = s.G(2.8f, 5);
        s.Bar(0, 0, 1.3f, .4f, .12f, Gray, spoon); s.Ball(0, 0, .5f, Gray, spoon); s.Ball(0, .2f, .3f, White, spoon);
        var salt = new Transform[10];
        for (int i = 0; i < 10; i++) salt[i] = s.Ball(-1.2f + i * .27f, .52f, .2f, White, null, -.1f);
        var t = s.Text(-3.4f, 3, "", .36f, Art.Ink);
        return (v, k) =>
        {
            float target = v < 4 ? .95f : v > 4 ? 4 : 2.3f;
            Move(egg, 0, Lerp(.95f, target, Mathf.SmoothStep(0, 1, k)));
            Move(spoon, Lerp(2.8f, .8f, Mathf.Sin(Mathf.Min(1, k * 2) * Mathf.PI)), 5);
            for (int i = 0; i < 10; i++) salt[i].gameObject.SetActive(i < v);
            t.text = $"соли, ложек: {v}\nρ = {1 + .02 * v:0.00}";
        };
    }
}
