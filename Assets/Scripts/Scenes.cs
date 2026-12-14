using System;
using UnityEngine;
using static Sc;

// 40 разных сцен. Каждая строит свою картинку и возвращает кадр: (значение игрока, k от 0 до 1).
public static partial class Scenes
{
    public delegate Action<double, float> Scene(Sc s);
    public static Scene Get(int section, int index) => All[section][index];
    static readonly Scene[][] All =
    {
        new Scene[] { Trains, Cat, Apple, Cannon, Bus },
        new Scene[] { Rocket, Bowling, Tug, Parachute, Airlock },
        new Scene[] { Curling, Wardrobe, Sled, Picture, Tractor },
        new Scene[] { Well, Piano, Elevator, Crane, Scissors },
        new Scene[] { HighStriker, Loop, Trampoline, Bow, Wrecker },
        new Scene[] { Billiard, PirateCannon, BoatJump, Skaters, SandWagon },
        new Scene[] { Seesaw, Boulder, Wheelbarrow, Steelyard, TowerCrane },
        new Scene[] { Submarine, Balloon, Crown, Raft, Egg },
    };

    static float F(double v) => (float)v;
    static float Lerp(float a, float b, float k) => Mathf.LerpUnclamped(a, b, k);

    // ================= КИНЕМАТИКА =================
    static Action<double, float> Trains(Sc s) => AtlasTrains(s, null);

    public static Action<double, float> AtlasTrains(Sc s, Game.AtlasRequest lesson)
    {
        int redDistance = lesson?.redD ?? 6;
        int blueDistance = lesson?.blueD ?? 10;
        int redSpeed = lesson?.redV ?? 3;
        int wait = lesson?.delay ?? 0;
        float scale = 5.1f / Mathf.Max(redDistance, blueDistance);
        float redTime = (float)redDistance / redSpeed;
        s.Box(0, .06f, 13, .12f, Art.Wood);
        s.Flag(0);
        Transform Train(Color c, float x)
        {
            var g = s.Cart(x, 1.7f, .8f, c, .1f);
            s.Box(-.4f, 1.35f, .35f, .5f, Dark, g);
            s.Box(.35f, .75f, .5f, .35f, Ice, g, -.28f, .02f);
            return g;
        }
        float redX = -redDistance * scale - 0.92f;
        float blueX = blueDistance * scale + 0.92f;
        var red = Train(Art.Red, redX);
        var blue = Train(Art.Ink, blueX);
        blue.localScale = new Vector3(-1, 1, 1);
        s.Text(redX, 2.3f, $"{redDistance} м, {redSpeed} м/с", .3f, Art.Red);
        s.Text(4.8f, 2.3f, $"{blueDistance} м", .3f, Art.Ink);
        return (v, k) =>
        {
            float time = k * redTime;
            float blueTravel = Mathf.Min(blueDistance, Mathf.Max(0, time - wait) * F(v));
            Move(red, redX + time * redSpeed * scale, .1f);
            Move(blue, blueX - blueTravel * scale, .1f);
        };
    }

    static Action<double, float> Cat(Sc s)
    {
        s.Box(0, .03f, 13, .06f, Gray);
        var cat = s.G(2.2f, 0);
        s.Ball(0, .35f, .6f, Sand, cat); s.Ball(-.3f, .75f, .42f, Sand, cat);
        s.Box(-.45f, 1.0f, .12f, .2f, Sand, cat); s.Box(-.15f, 1.0f, .12f, .2f, Sand, cat);
        s.Bar(.25f, .35f, .6f, .85f, .09f, Sand, cat);
        var sc = s.G(-4.5f, 0);
        s.Wheel(-.4f, .25f, .45f, Dark, sc); s.Wheel(.5f, .25f, .45f, Dark, sc);
        s.Box(.05f, .35f, 1.1f, .12f, Art.Red, sc); s.Bar(.5f, .35f, .35f, 1.45f, .08f, Art.Red, sc);
        s.Person(-.05f, .4f, Art.Ink, 1, sc);
        s.Text(-1.1f, 1.9f, "8 м", .32f, Art.Red);
        return (v, k) =>
        {
            float stop = F(32 / v);                       // метры
            float t = k * F(8 / v), d = 8 * t - F(v) * t * t / 2;
            Move(sc, -4.5f + Mathf.Min(d, stop) * .72f, 0);
            Move(cat, 2.2f, k >= 1 && stop > 8.4f ? 1.6f : 0);   // кот отпрыгивает
        };
    }

    static Action<double, float> Apple(Sc s)
    {
        s.Box(-2.6f, 2.6f, .45f, 5.2f, Art.Wood, null, .3f);
        foreach (var p in new[] { new Vector2(-3.2f, 5), new Vector2(-2, 5.2f), new Vector2(-2.6f, 5.6f), new Vector2(-1.6f, 4.8f) })
            s.Ball(p.x, p.y, 1.4f, Green, null, .4f);
        var apple = s.Ball(-1.4f, 3, .4f, Art.Red);
        var line = s.Rope(Art.Wood, .04f);
        var cart = s.Cart(2.2f, 1.3f, .35f, Art.Marker);
        s.Box(-.6f, .8f, .12f, .4f, Art.Wood, cart); s.Box(.6f, .8f, .12f, .4f, Art.Wood, cart);
        var h = s.Text(-.4f, 3, "", .34f, Art.Ink);
        return (v, k) =>
        {
            float top = .7f + F(v) * .45f, fall = Mathf.Sqrt(F(v) / 5), t = k * fall;
            Move(apple, -1.4f, top - (top - .7f) * k * k);
            line(-1.4f, top + .2f, -2.4f, top + .6f);
            Move(cart, -1.4f + Mathf.Max(-1.2f, 3 - 3 * t) * 1.2f, 0);
            h.text = "h = " + v + " м";
        };
    }

    static Action<double, float> Cannon(Sc s)
    {
        s.Box(-5, 1.25f, 1.8f, 2.5f, Gray);
        for (int i = -1; i <= 1; i++) s.Box(-5 + i * .65f, 2.65f, .4f, .3f, Gray);
        var gun = s.G(-4.6f, 2.95f);
        s.Box(.2f, 0, 1.1f, .4f, Dark, gun); s.Wheel(-.1f, -.15f, .5f, Art.Wood, gun);
        var ball = s.Ball(-3.9f, 2.95f, .42f, Dark, null, -.3f);
        float tx = -3.9f + 8 * 1.1f;
        for (int i = 0; i < 3; i++) s.Wheel(tx, .12f, 1.4f - i * .45f, i == 1 ? Art.Paper : Art.Red, null, -.1f * i);
        s.Text(tx, 1.2f, "8 м", .34f, Art.Red);
        return (v, k) => Move(ball, -3.9f + F(v) * k * 1.1f * (v * 1.1 > 9.5 ? F(9.5 / (v * 1.1)) : 1), Mathf.Max(.3f, 2.95f - 2.65f * k * k));
    }

    static Action<double, float> Bus(Sc s)
    {
        s.Box(0, .03f, 13, .06f, Gray);
        var bus = s.Cart(-1, 2.6f, 1.3f, Art.Marker);
        for (int i = -1; i <= 1; i++) s.Box(i * .75f, 1.1f, .5f, .5f, Ice, bus, -.28f, .02f);
        var bike = s.G(-5, 0);
        s.Wheel(-.45f, .35f, .65f, Dark, bike); s.Wheel(.45f, .35f, .65f, Dark, bike);
        s.Bar(-.45f, .35f, .45f, .35f, .08f, Art.Red, bike); s.Bar(0, .35f, 0, .75f, .08f, Art.Red, bike);
        var gap = s.Text(0, 2.8f, "", .34f, Art.Ink);
        return (v, k) =>
        {
            float t = 4 * k, me = F(v) * t * t / 2, b = 8 + 4 * t;
            float cam = Mathf.Max(0, b * .25f - 4);
            float bx = -5 + me * .25f, ux = -5 + b * .25f - .1f;
            Move(bike, bx - Mathf.Max(0, Mathf.Max(bx, ux) - 5), 0);
            Move(bus, ux - Mathf.Max(0, Mathf.Max(bx, ux) - 5), 0);
            s.Ride(bike.localPosition.x, .6f);
            gap.text = $"t = {t:0.0} с   разрыв {b - me:0.0} м";
        };
    }

    // ================= ДИНАМИКА =================
    static Action<double, float> Rocket(Sc s)
    {
        s.Box(0, .15f, 2.4f, .3f, Gray);
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8, b = a + Mathf.PI / 8;
            s.Bar(Mathf.Cos(a) * .9f, 5.3f + Mathf.Sin(a) * .25f, Mathf.Cos(b) * .9f, 5.3f + Mathf.Sin(b) * .25f, .12f, Models.Gold);
        }
        var r = s.G(0, .3f);
        s.Box(0, .6f, .6f, 1.1f, White, r); s.Box(0, 1.3f, .42f, .42f, Art.Red, r).localRotation = Quaternion.Euler(0, 0, 45);
        s.Ball(0, .75f, .3f, Art.Water, r, -.3f);
        s.Box(-.42f, .2f, .25f, .5f, Art.Red, r); s.Box(.42f, .2f, .25f, .5f, Art.Red, r);
        var fire = s.Ball(0, -.15f, .4f, Art.Marker, r);
        s.Text(2.2f, 5.3f, "кольцо 9 м", .3f, Art.Red);
        return (v, k) =>
        {
            float h = F(4.5 * (v / 2 - 10)) * k * k;
            Move(r, 0, Mathf.Clamp(.3f + h * .5f, .3f, 6.2f));
            fire.localScale = new Vector3(.4f, k > 0 ? .5f + F(v) / 30 + Mathf.Sin(Time.time * 30) * .15f : 0, .4f);
        };
    }

    static Action<double, float> Bowling(Sc s)
    {
        s.Box(0, .08f, 13, .16f, Art.Wood);
        var ball = s.Ball(-4.5f, .6f, 1, Art.Ink);
        var mass = s.Text(0, 0, "", .3f, White, ball, -.55f);
        var pins = new Transform[6];
        for (int i = 0; i < 6; i++)
        {
            var p = s.G(2.6f + i * .38f, .16f);
            s.Ball(0, .4f, .34f, White, p, i % 2 * .3f); s.Ball(0, .85f, .22f, White, p, i % 2 * .3f);
            s.Box(0, .68f, .14f, .1f, Art.Red, p, i % 2 * .3f, .15f);
            pins[i] = p;
        }
        return (v, k) =>
        {
            float speed = F(12 / v);
            float size = .55f + F(v) * .09f;
            ball.localScale = Vector3.one * size;
            mass.text = v + " кг";
            bool over = speed > 4.2f, weak = speed < 3.8f;
            float end = weak ? -4.5f + speed * 1.5f : over ? 6.5f : 2.4f;
            float x = Lerp(-4.5f, end, Mathf.Clamp01(k * 1.4f));
            float y = .16f + size / 2 + (over ? Mathf.Sin(Mathf.Clamp01((k - .3f) * 2) * Mathf.PI) * 2 : 0);
            Move(ball, x, y);
            float fall = !weak && !over ? Mathf.Clamp01((k - .72f) * 4) : 0;
            for (int i = 0; i < 6; i++) Turn(pins[i], -fall * (70 + i * 6));
        };
    }

    static Action<double, float> Tug(Sc s)
    {
        var all = s.G(0, 0);
        s.Bar(-4, 1, 4, 1, .1f, Art.Wood, all);
        s.Box(0, 1.25f, .12f, .5f, Art.Red, all);
        var foe = new[] { s.Person(-4, .15f, Art.Red, 1.3f, all), s.Person(-3, .15f, Art.Red, 1.3f, all) };
        var me = s.Person(3.4f, .15f, Art.Ink, 1.4f, all);
        s.Flag(2, 0, Green); s.Box(0, .02f, .1f, .04f, Dark);
        var f = s.Text(3.6f, 3, "", .36f, Art.Ink);
        s.Text(-3.5f, 3, "300 Н", .36f, Art.Red);
        s.Text(2, 2.1f, "2 м", .3f, Green);
        return (v, k) =>
        {
            Move(all, Mathf.Clamp(F((v - 300) / 25) * k * k, -2, 3), 0);
            foreach (var p in foe) Turn(p, 18);
            Turn(me, -8 - F(v - 250) * .1f);
            f.text = v + " Н";
        };
    }

    static Action<double, float> Parachute(Sc s)
    {
        var chute = s.G(0, 4);
        for (int i = -3; i <= 3; i++) s.Ball(i * .45f, 1.5f - i * i * .06f, .7f, i % 2 == 0 ? Art.Red : Art.Paper, chute);
        s.Bar(-1.3f, 1.1f, -.3f, .2f, .04f, Dark, chute); s.Bar(1.3f, 1.1f, .3f, .2f, .04f, Dark, chute);
        var box = s.Box(0, 4, .8f, .8f, Art.Wood);
        var t = s.Text(3, 3, "", .34f, Art.Ink);
        s.Text(-2.4f, 2.6f, "8 м", .34f, Art.Red);
        s.Bar(-1.8f, 0, -1.8f, 4, .05f, Art.Red);
        return (v, k) =>
        {
            float y = 4.4f - 4 * k * k;
            Move(box, 0, y); Move(chute, 0, y);
            chute.localScale = Vector3.one * (.35f + F(v) / 100);
            t.text = k > 0 ? $"t = {k * Math.Sqrt(160 / (100 - v)):0.00} с" : "";
        };
    }

    static Action<double, float> Airlock(Sc s)
    {
        s.Box(0, 3, 13.4f, 5.8f, Night, null, .45f, .1f);
        for (int i = 0; i < 40; i++) s.Ball(i * 5.3f % 12.6f - 6.3f, .4f + i * 2.9f % 5.2f, .06f, White, null, .35f);
        var ship = s.G(3.6f, 3);
        s.Box(1, 0, 2.2f, 2.4f, Gray, ship); s.Box(-.12f, 0, .2f, 1.2f, Art.Marker, ship, -.2f);
        s.Text(-.1f, 1.6f, "люк 12 м", .3f, Art.Marker, ship);
        var man = s.G(-4.8f, 2.6f);
        s.Ball(0, .9f, .7f, White, man); s.Ball(.1f, .9f, .42f, Art.Water, man, -.3f);
        s.Box(0, .25f, .6f, .8f, White, man); s.Box(-.45f, .35f, .3f, .6f, Art.Red, man);
        var jet = s.Ball(-.8f, .25f, .35f, Art.Marker, man);
        var t = s.Text(-2, 5.2f, "", .34f, White);
        return (v, k) =>
        {
            float time = 4 * k, a = F(v) / 80;
            float x = time <= 2 ? a * time * time / 2 : a * 2 + a * 2 * (time - 2);
            Move(man, Mathf.Min(-4.8f + x * .7f, 5), 2.6f + Mathf.Sin(Time.time * 2) * .12f);
            jet.localScale = Vector3.one * (k > 0 && time <= 2 ? .35f + Mathf.Sin(Time.time * 30) * .1f : 0);
            t.text = k > 0 ? $"t = {time:0.0} с   {x:0.0} м" : "";
        };
    }

    // ================= ТРЕНИЕ =================
    static Action<double, float> Curling(Sc s)
    {
        s.Box(0, .12f, 13, .24f, Ice);
        float hx = -4.8f + 8 * 1.05f;
        for (int i = 0; i < 4; i++) s.Box(hx, .25f + i * .004f, 2.4f - i * .6f, .02f, i % 2 == 0 ? Art.Red : Art.Ink, null, -.02f * i, .6f);
        s.Flag(hx, .25f);
        var stone = s.G(-4.8f, .25f);
        s.Box(0, .3f, .9f, .5f, Gray, stone); s.Box(0, .65f, .5f, .2f, Art.Red, stone); s.Bar(0, .75f, .45f, .95f, .12f, Art.Red, stone);
        s.Person(-6, .25f, Art.Ink);
        return (v, k) =>
        {
            float t = k * F(v), d = F(v) * t - t * t / 2;
            Move(stone, Mathf.Min(-4.8f + d * 1.05f, 6.3f), .25f);
        };
    }

    static Action<double, float> Wardrobe(Sc s)
    {
        s.Box(0, .03f, 13, .06f, Art.Wood);
        var w = s.G(-2, 0);
        s.Box(0, 1.7f, 2, 3.3f, Art.Wood, w); s.Box(0, 1.7f, .06f, 3, Dark, w, -.28f);
        s.Ball(-.2f, 1.7f, .18f, Models.Gold, w, -.3f); s.Ball(.2f, 1.7f, .18f, Models.Gold, w, -.3f);
        s.Text(0, 3, "40 кг", .34f, Art.Paper, w);
        var me = s.Person(-1.55f, 0, Art.Ink, 1.5f, w);
        var sp = s.Text(3, 3.4f, "", .42f, Art.Red);
        return (v, k) =>
        {
            double a = (v - 200) / 20;                        // м/с за 2 с
            float t = 2 * k, stop = a < -.5 ? F(-2 / a) : 2;
            float tm = Mathf.Min(t, stop), d = tm + F(a / 2) * tm * tm / 2;
            Move(w, Mathf.Min(-2 + d * 1.1f, 4.5f), 0);
            Turn(me, k > 0 ? -14 : 0);
            sp.text = "v = " + Math.Max(0, 1 + a * tm / 1).ToString("0.0") + " м/с";
        };
    }

    static Action<double, float> Sled(Sc s)
    {
        var slope = s.Box(0, 0, 1, .18f, White);
        var sup = s.Box(-5.6f, 1, .25f, 2, Art.Wood, null, .2f);
        s.Box(1, .06f, 11, .12f, Ice);
        float home = -3 + 10 * .75f;
        s.Box(home, .7f, 1.4f, 1.2f, Art.Red, null, .3f); s.Box(home, 1.5f, 1.1f, 1.1f, Art.Wood, null, .35f).localRotation = Quaternion.Euler(0, 0, 45);
        s.Text(home, 2.7f, "10 м", .34f, Art.Ink);
        var sled = s.G(-5.6f, 2);
        s.Box(0, .12f, 1, .12f, Art.Red, sled); s.Box(0, .28f, .8f, .12f, Art.Wood, sled);
        return (v, k) =>
        {
            float h = F(v) * .9f, top = -5.6f, bottom = -3;
            var d = new Vector3(bottom - top, -h);
            slope.localPosition = new Vector3((top + bottom) / 2, h / 2 + .05f);
            slope.localScale = new Vector3(d.magnitude, .18f, .9f);
            slope.localRotation = Quaternion.FromToRotation(Vector3.right, d);
            sup.localPosition = new Vector3(top, h / 2, .2f); sup.localScale = new Vector3(.25f, h, .25f);
            float x, y;
            if (k < .35f) { float u = k / .35f; u *= u; x = Lerp(top, bottom, u); y = Lerp(h, 0, u); }
            else { float u = (k - .35f) / .65f; x = bottom + F(5 * v) * .75f * (1 - (1 - u) * (1 - u)); y = 0; }
            Move(sled, Mathf.Min(x, 6.4f), y + .1f);
            s.Ride(sled.localPosition.x, y + .45f);
        };
    }

    static Action<double, float> Picture(Sc s)
    {
        s.Box(0, 3, 6, 6, Sand, null, .4f, .2f);
        var pic = s.G(0, 3.6f);
        s.Box(0, 0, 2.6f, 2, Models.Gold, pic); s.Box(0, 0, 2.2f, 1.6f, Art.Water, pic, -.27f, .02f);
        s.Ball(.5f, .35f, .45f, Art.Marker, pic, -.3f); s.Box(-.3f, -.45f, 1.4f, .5f, Green, pic, -.3f, .02f);
        s.Person(-2.2f, 0, Art.Ink, 2.2f);
        var arm = s.Rope(Art.Ink, .18f, -.4f);
        var crack = s.G(0, 3.6f);
        foreach (var p in new[] { new Vector4(1.3f, 1, 2.6f, 2), new Vector4(-1.3f, .8f, -2.5f, 1.9f), new Vector4(1.3f, -.9f, 2.4f, -2) })
            s.Bar(p.x, p.y, p.z, p.w, .1f, Dark, crack, -.1f);
        var t = s.Text(3.9f, 4, "", .38f, Art.Red);
        return (v, k) =>
        {
            float fall = v < 50 ? k * k : 0;
            Move(pic, 0, 3.6f - fall * 2.5f); Turn(pic, fall * 25);
            arm(-2.1f, 1.7f, -.9f, 3.3f);
            crack.gameObject.SetActive(v > 50 && k > .5f);
            t.text = "жмёшь\n" + v + " Н";
        };
    }

    static Action<double, float> Tractor(Sc s)
    {
        s.Box(0, .05f, 13, .1f, Art.Wood);
        var stump = s.G(-4, 0);
        s.Box(0, .5f, 1, 1, Art.Wood, stump); s.Box(0, 1.02f, 1.1f, .08f, Sand, stump);
        for (int i = -1; i <= 1; i += 2) s.Bar(i * .3f, .2f, i * 1.1f, -.1f, .18f, Art.Wood, stump);
        var tr = s.G(1, 0);
        s.Box(0, 1.1f, 2.4f, .8f, Green, tr); s.Box(.6f, 1.9f, 1.1f, 1, Green, tr); s.Box(.6f, 2, .8f, .5f, Ice, tr, -.28f, .02f);
        var w1 = s.Wheel(.7f, .65f, 1.3f, Dark, tr, -.4f); var w2 = s.Wheel(-.8f, .45f, .85f, Dark, tr, -.4f);
        var load = s.Box(-.5f, 1.75f, 1, .5f, Dark, tr);
        var m = s.Text(.2f, 3, "", .36f, Art.Ink, tr);
        var rope = s.Rope(Dark, .09f);
        return (v, k) =>
        {
            bool pull = v >= 500, slip = !pull;
            float x = 1 + (pull ? k * k * 2.5f : slip ? Mathf.Sin(k * 40) * .06f : 0);
            if (v > 500) x = 1 + Mathf.Sin(k * 30) * .03f;     // слишком тяжёлый увяз
            Move(tr, x, v > 500 ? -k * .5f : 0);
            Move(stump, -4 + (v == 500 ? k * k * 2.5f : 0), v == 500 ? k * .8f : 0);
            Turn(w1, -k * 900); Turn(w2, -k * 1200);
            rope(stump.localPosition.x + .5f, .8f + stump.localPosition.y, x - 1.2f, 1);
            load.localScale = new Vector3(1, F(v) / 700, .5f);
            m.text = v + " кг";
        };
    }
}
