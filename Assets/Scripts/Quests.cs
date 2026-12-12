using System.Collections.Generic;
using UnityEngine;

// Побочные квесты: три мини-игры на переменке и три задания «по дороге». За каждое — звёзды один раз.
public static class Quests
{
    class Info { public string name, what; public int reward; }
    static readonly Info[] All =
    {
        I("Яблоки Ньютона", "Поймай 15 яблок за 30 секунд. Кляксы отнимают два.", 6),
        I("Пушка Галилея", "Пять выстрелов — три попадания.", 6),
        I("Блиц Учителя", "10 верных «правда / миф» за 45 секунд.", 6),
        I("Звездочёт", "Собери 10 звёзд, что висят в уровнях.", 5),
        I("С первой попытки", "Реши 5 задач без единого промаха.", 5),
        I("Книжный червь", "Пройди 4 игры на изнанке страниц.", 5),
    };
    static Info I(string n, string w, int r) => new Info { name = n, what = w, reward = r };

    static readonly (string s, bool yes)[] Blitz =
    {
        ("Ускорение — это быстрота изменения скорости", true), ("Без сил тело обязательно остановится", false), ("Трение помогает ходить", true),
        ("Неподвижный блок даёт выигрыш в силе", false), ("Подвижный блок делит силу на два", true), ("Энергия может исчезнуть", false),
        ("Импульс — это масса на скорость", true), ("Плечо меряют от опоры", true), ("Лёд тяжелее воды того же объёма", false),
        ("Стальной корабль плывёт, потому что сталь легче воды", false), ("На Луне вес меньше, чем на Земле", true), ("Скорость вдвое больше — энергия вдвое больше", false),
    };

    public static int Stars { get { int n = 0; for (int i = 0; i < All.Length; i++) if (Done(i)) n += All[i].reward; return n; } }
    static bool Done(int i) => PlayerPrefs.GetInt("quest" + i) == 1;
    static void Complete(int i)
    {
        if (Done(i)) return;
        PlayerPrefs.SetInt("quest" + i, 1);
        PlayerPrefs.Save();
        note = $"Квест «{All[i].name}» выполнен: +{All[i].reward} ★";
        Sfx.Fanfare();
    }

    static int game = -1, score, shots, question;
    static float time, next, angle = 45, power;
    static bool charging, flying;
    static string note = "";
    static Vector2 basket, ball, speed, target;
    static readonly List<Vector3> drops = new List<Vector3>();    // x, y, скорость (минус — клякса)
    static readonly List<bool> blot = new List<bool>();
    static Texture2D dot;
    public static void Close() { game = -1; note = ""; }

    static int Progress3() { int n = 0; for (int s = 0; s < 8; s++) for (int i = 0; i < 5; i++) n += PlayerPrefs.GetInt($"bonus{s}_{i}"); return n; }
    static int Progress4() { int n = 0; for (int s = 0; s < 8; s++) for (int i = 0; i < 5; i++) if (PlayerPrefs.GetInt($"star{s}_{i}") == 3) n++; return n; }
    static int Progress5() { int n = 0; for (int s = 0; s < 8; s++) n += PlayerPrefs.GetInt("learn" + s); return n; }

    static void Start(int i)
    {
        game = i; score = 0; shots = 5; time = i == 0 ? 30 : 45; next = 0; note = ""; charging = flying = false; question = Random.Range(0, Blitz.Length);
        basket = new Vector2(640, 640); drops.Clear(); blot.Clear();
        target = new Vector2(Random.Range(700f, 1150f), Random.Range(300f, 600f));
    }

    static void Disc(float x, float y, float d, Color c)
    {
        if (dot == null)
        {
            dot = new Texture2D(32, 32, TextureFormat.RGBA32, false);
            for (int a = 0; a < 32; a++)
                for (int b = 0; b < 32; b++) dot.SetPixel(a, b, new Color(1, 1, 1, Mathf.Clamp01(16 - new Vector2(a - 15.5f, b - 15.5f).magnitude)));
            dot.Apply();
        }
        var old = GUI.color; GUI.color = c;
        GUI.DrawTexture(new Rect(x - d / 2, y - d / 2, d, d), dot);
        GUI.color = old;
    }
    static void Fill(Rect r, Color c) { var old = GUI.color; GUI.color = c; GUI.DrawTexture(r, Texture2D.whiteTexture); GUI.color = old; }

    // Возвращает true, когда игрок уходит из квестов.
    public static bool Draw(float w)
    {
        float mid = w / 2;
        Fill(new Rect(0, 0, w, 900), Art.Deep);
        if (Progress3() >= 10) Complete(3);
        if (Progress4() >= 5) Complete(4);
        if (Progress5() >= 4) Complete(5);
        if (game < 0) return Board(mid);

        GUI.Label(new Rect(0, 10, w, 40), All[game].name, Ui.White);
        if (game == 0) Apples(mid);
        else if (game == 1) Cannon();
        else TrueFalse(mid);
        if (note != "") Ui.Box(new Rect(mid - 320, 70, 640, 50), Ui.Dark, note);
        if (Ui.Btn(new Rect(16, 668, 200, 40), "← К квестам")) Close();
        return false;
    }

    static bool Board(float mid)
    {
        GUI.Label(new Rect(0, 16, mid * 2, 64), "ПОБОЧНЫЕ КВЕСТЫ", Ui.Title);
        int[] have = { 0, 0, 0, Progress3(), Progress4(), Progress5() }, need = { 0, 0, 0, 10, 5, 4 };
        for (int i = 0; i < All.Length; i++)
        {
            float x = mid - 610 + i % 3 * 410, y = 130 + i / 3 * 240;
            Ui.Box(new Rect(x, y, 400, 220), Ui.Card);
            GUI.Label(new Rect(x, y + 14, 400, 32), $"<size=24><b>{All[i].name}</b></size>", Ui.Center);
            GUI.Label(new Rect(x + 24, y + 54, 352, 70), All[i].what, Ui.Center);
            GUI.Label(new Rect(x, y + 126, 400, 26), Done(i) ? "<color=#2e8b3a><b>✓ выполнено</b></color>" : $"награда {All[i].reward} ★", Ui.Center);
            if (i < 3) { if (Ui.Btn(new Rect(x + 100, y + 160, 200, 44), "Играть", true, true)) Start(i); }
            else GUI.Label(new Rect(x, y + 166, 400, 30), $"{Mathf.Min(have[i], need[i])} из {need[i]}", Ui.Center);
        }
        if (note != "") Ui.Box(new Rect(mid - 320, 612, 640, 46), Ui.Dark, note);
        return Ui.Btn(new Rect(16, 668, 230, 40), "← В зал артефактов");
    }

    static void Apples(float mid)
    {
        bool paint = Event.current.type == EventType.Repaint;
        if (paint && time > 0)
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            time -= dt;
            basket.x = Mathf.Clamp(Event.current.mousePosition.x, 60, mid * 2 - 60);
            if ((next -= dt) <= 0)
            {
                next = .5f;
                drops.Add(new Vector3(Random.Range(80f, mid * 2 - 80), 90, 60));
                blot.Add(Random.value < .25f);
            }
            for (int i = drops.Count - 1; i >= 0; i--)
            {
                var d = drops[i];
                d.z += 380 * dt; d.y += d.z * dt; drops[i] = d;        // свободное падение
                bool caught = d.y > 610 && d.y < 660 && Mathf.Abs(d.x - basket.x) < 70;
                if (caught) { score = Mathf.Max(0, score + (blot[i] ? -2 : 1)); Sfx.Tone(blot[i] ? 180 : 700, blot[i] ? 90 : 1000, .12f); if (score >= 15) Complete(0); }
                if (caught || d.y > 720) { drops.RemoveAt(i); blot.RemoveAt(i); }
            }
        }
        for (int i = 0; i < drops.Count; i++)
        {
            Disc(drops[i].x, drops[i].y, blot[i] ? 46 : 40, blot[i] ? Color.black : Art.Red);
            if (!blot[i]) Fill(new Rect(drops[i].x - 2, drops[i].y - 28, 4, 12), Art.Wood);
        }
        Fill(new Rect(basket.x - 70, 632, 140, 16), Art.Marker);
        Fill(new Rect(basket.x - 56, 648, 112, 26), Art.Wood);
        GUI.Label(new Rect(0, 130, mid * 2, 40), $"яблок: {score}    время: {Mathf.CeilToInt(Mathf.Max(0, time))}", Ui.White);
        if (time <= 0 && Ui.Btn(new Rect(mid - 110, 340, 220, 56), "Ещё раз", true, true)) Start(0);
    }

    static void Cannon()
    {
        var e = Event.current;
        var from = new Vector2(100, 620);
        var aim = e.mousePosition - from;
        if (!flying && shots > 0)
        {
            angle = Mathf.Clamp(Mathf.Atan2(-aim.y, aim.x) * Mathf.Rad2Deg, 5, 85);
            if (e.type == EventType.MouseDown && e.mousePosition.y > 130 && e.mousePosition.y < 650) { charging = true; power = 250; }
        }
        if (e.type == EventType.Repaint)
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (charging) power = 250 + Mathf.PingPong(power - 250 + 500 * dt, 800);
            if (charging && !Input.GetMouseButton(0))
            {
                charging = false; flying = true; shots--; ball = from;
                speed = new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), -Mathf.Sin(angle * Mathf.Deg2Rad)) * power;
                Sfx.Tone(140, 60, .3f);
            }
            if (flying)
            {
                speed.y += 500 * dt; ball += speed * dt;
                bool hit = (ball - target).magnitude < 45;
                if (hit) { score++; Sfx.Tone(600, 1200, .3f); target = new Vector2(Random.Range(600f, 1150f), Random.Range(250f, 600f)); if (score >= 3) Complete(1); }
                if (hit || ball.y > 660 || ball.x > 1400) flying = false;
            }
        }
        Fill(new Rect(0, 650, 2000, 6), Art.Marker);
        Disc(target.x, target.y, 80, Art.Red); Disc(target.x, target.y, 50, Art.Paper); Disc(target.x, target.y, 22, Art.Red);
        for (int i = 1; i <= 6; i++) Disc(from.x + Mathf.Cos(angle * Mathf.Deg2Rad) * i * 14, from.y - Mathf.Sin(angle * Mathf.Deg2Rad) * i * 14, 22, Art.Line);
        Disc(from.x, from.y, 56, Art.Wood);
        if (flying) Disc(ball.x, ball.y, 26, Color.black);
        if (charging) Fill(new Rect(40, 600 - (power - 250) * .35f, 18, (power - 250) * .35f + 6), Art.Marker);
        GUI.Label(new Rect(0, 130, 1280, 40), $"угол {angle:0}°    выстрелов: {shots}    попаданий: {score}", Ui.White);
        GUI.Label(new Rect(0, 165, 1280, 30), "целься мышью · зажми — растёт сила · отпусти — огонь", Ui.White);
        if (shots == 0 && !flying && Ui.Btn(new Rect(530, 340, 220, 56), "Ещё раз", true, true)) Start(1);
    }

    static void TrueFalse(float mid)
    {
        if (Event.current.type == EventType.Repaint && time > 0) time -= Time.deltaTime;
        GUI.Label(new Rect(0, 140, mid * 2, 40), $"верно: {score} из 10    время: {Mathf.CeilToInt(Mathf.Max(0, time))}", Ui.White);
        if (time <= 0)
        {
            if (Ui.Btn(new Rect(mid - 110, 340, 220, 56), "Ещё раз", true, true)) Start(2);
            return;
        }
        Ui.Box(new Rect(mid - 420, 200, 840, 150), Ui.Card, $"<size=28><b>{Blitz[question].s}</b></size>");
        bool yes = Ui.Btn(new Rect(mid - 330, 390, 300, 90), "ПРАВДА", true, true);
        bool no = Ui.Btn(new Rect(mid + 30, 390, 300, 90), "МИФ", true, true);
        if (!yes && !no) return;
        if (yes == Blitz[question].yes) { score++; if (score >= 10) Complete(2); }
        else { time -= 3; Sfx.Tone(200, 90, .25f); }
        question = (question + Random.Range(1, Blitz.Length)) % Blitz.Length;
    }
}
