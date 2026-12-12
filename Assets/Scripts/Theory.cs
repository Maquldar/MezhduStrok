using System.Collections.Generic;
using UnityEngine;

// Изнанка страницы: сначала короткая теория, потом игра — в каждой теме своя.
public abstract class Theory
{
    public const float Top = 4f;
    public Transform root;
    public bool Solved { get; protected set; }
    public string Message, keys;
    public virtual float StartX => 1.2f;
    protected Section section;
    protected float time, pause;

    // Три карточки: правило, пример из жизни, где чаще всего ошибаются.
    public static readonly string[][] Cards =
    {
        new[] { "Скорость — как быстро меняется место. Ускорение — как быстро меняется сама скорость.", "Спидометр показывает скорость. Когда тебя вжимает в кресло — это ускорение.", "Путь s = vt годится только когда скорость не меняется." },
        new[] { "Сила меняет скорость: F = ma. Нет суммарной силы — скорость остаётся прежней.", "Пустую тележку разогнать легко, гружёную — трудно: масса больше.", "Чтобы ехать ровно, «лишняя» сила не нужна." },
        new[] { "Трение направлено против скольжения: F = μN.", "Без трения нельзя ходить: нога проскользила бы назад.", "N — не всегда mg: на стене N равна силе, с которой прижимают." },
        new[] { "Нить передаёт силу. Неподвижный блок меняет направление, подвижный делит силу на два.", "Подъёмный кран тянет тонкими тросами огромные плиты.", "Выиграл в силе — проиграл в пути: верёвки придётся вытянуть вдвое больше." },
        new[] { "Энергия не исчезает: высота, движение и пружина переходят друг в друга.", "На качелях внизу быстрее всего, наверху почти стоишь.", "Скорость в формуле в квадрате: вдвое быстрее — вчетверо больше энергии." },
        new[] { "Импульс p = mv. В замкнутой системе он сохраняется.", "Прыгнул с лодки вперёд — лодка поехала назад.", "У импульса есть направление: назад — значит со знаком минус." },
        new[] { "Рычаг уравновешен, когда F₁l₁ = F₂l₂.", "Дверную ручку ставят дальше от петель, чтобы открывать легко.", "Плечо меряют от опоры, а не от края рычага." },
        new[] { "Выталкивающая сила равна весу вытесненной жидкости: F = ρgV.", "Стальной корабль плывёт: внутри него много воздуха.", "Тонет или всплывает — решает средняя плотность, а не масса." },
    };

    public static Theory Create(int s, Transform parent, Section sec)
    {
        Theory t = s == 0 ? new Bridge() : s == 1 ? new Gates() : s == 2 ? new Catch() : s == 3 ? new Mistake()
            : s == 4 ? new Forge() : s == 5 ? new Balloons() : s == 6 ? (Theory)new Memory() : new SinkFloat();
        t.section = sec;
        t.root = Art.Group(parent, "Theory");
        Art.Box(t.root, new Vector3(9, 5, 2.2f), new Vector3(34, 20, 0.2f), Art.Deep);
        for (int i = 0; i < 40; i++)
            Art.Label(t.root, new Vector3(i * 7.3f % 24 - 3, i * 3.9f % 11, 2.0f), "F m a v ρ p M E".Split(' ')[i % 8], 0.5f, new Color(1, 1, 1, 0.14f));
        t.Build();
        return t;
    }

    protected abstract void Build();
    public virtual void Solids(List<Rect> into) => into.Add(new Rect(0, Top - .4f, 18, .4f));
    public virtual void Click(Vector2 p) { }
    public virtual void Tick(float dt, Stickman hero) { time += dt; if (pause > 0) pause -= dt; }
    // Для автопроверки: сделать следующий правильный ход. Возвращает, куда идти.
    public abstract float Auto(Stickman hero);

    protected void Floor()
    {
        Art.Box(root, new Vector3(9, Top - .2f, 0), new Vector3(18, .4f, 1.6f), Art.Paper);
    }
    protected Transform Card(Vector2 at, float w, float h, Color c, out TextMesh text, string s = "", float size = .34f, Color? ink = null)
    {
        var g = Art.Group(root, "Card", at);
        Art.Box(g, Vector3.zero, new Vector3(w, h, .3f), c);
        text = Art.Label(g, new Vector3(0, 0, -.2f), s, size, ink ?? Art.Ink);
        return g;
    }
    protected static bool Hit(Vector2 p, Transform t, float w, float h) =>
        Mathf.Abs(p.x - t.localPosition.x) <= w / 2 && Mathf.Abs(p.y - t.localPosition.y) <= h / 2;
    protected static string Wrap(string s, int width)
    {
        var res = ""; int line = 0;
        foreach (var w in s.Split(' '))
        {
            if (line + w.Length > width) { res += "\n"; line = 0; }
            res += w + " "; line += w.Length + 1;
        }
        return res.TrimEnd();
    }
    protected void Good(string msg) { Message = msg; Sfx.Tone(660, 1100, .25f); Fx.Confetti(root, new Vector3(9, 8, -.5f), 20); }
    protected void Bad(string msg) { Message = msg; Sfx.Tone(200, 80, .4f); }
    protected void Win()
    {
        Solved = true;
        Message = "Готово! Правило записано в тетрадь (N). Иди направо.";
        Art.Label(root, new Vector3(16.9f, 5.2f, -.5f), "выход →", .45f, Art.Marker);
        Fx.Confetti(root, new Vector3(9, 7, -.5f), 90);
        Sfx.Fanfare();
    }
}

// 1. Мост из слов определения.
class Bridge : Theory
{
    const float Left = 2.2f, Right = 15.8f;
    class Word { public string text; public Transform tr; public Vector2 home; public float width; }
    readonly List<Word> words = new List<Word>(), placed = new List<Word>();

    protected override void Build()
    {
        Message = "Мост из слов: щёлкай по частям определения по порядку.";
        keys = "щёлкай по словам · A/D — идти · Q — назад";
        Art.Box(root, new Vector3(Left / 2, Top - .2f, 0), new Vector3(Left, .4f, 1.6f), Art.Paper);
        Art.Box(root, new Vector3((Right + 18) / 2, Top - .2f, 0), new Vector3(18 - Right, .4f, 1.6f), Art.Paper);
        var answer = section.words;
        float total = 0;
        foreach (var a in answer) total += 1 + .16f * a.Length;
        int n = answer.Length;
        for (int i = 0; i < n; i++)
        {
            var w = new Word { text = answer[(i * 3 + 2) % n] };
            w.width = (1 + .16f * w.text.Length) * (Right - Left) / total;
            w.home = new Vector2(3.5f + i % 3 * 5.5f, i < 3 ? 7.4f : 6.2f);
            w.tr = Card(w.home, w.width - .06f, .8f, Art.Paper, out _, w.text, Mathf.Min(.36f, (w.width - .2f) / (w.text.Length * .52f)));
            words.Add(w);
        }
    }
    public override void Solids(List<Rect> into)
    {
        into.Add(new Rect(0, Top - .4f, Left, .4f));
        into.Add(new Rect(Right, Top - .4f, 18 - Right, .4f));
        if (Solved) into.Add(new Rect(Left, Top - .4f, Right - Left, .4f));
    }
    public override void Click(Vector2 p)
    {
        if (Solved || pause > 0) return;
        var w = words.Find(x => Hit(p, x.tr, x.width, .9f));
        if (w != null) Pick(w);
    }
    void Pick(Word w)
    {
        int at = placed.IndexOf(w);
        if (at >= 0) placed.RemoveRange(at, placed.Count - at); else placed.Add(w);
        Sfx.Tone(500 + 40 * placed.Count, 520 + 40 * placed.Count, .08f);
        if (placed.Count < section.words.Length) return;
        for (int i = 0; i < placed.Count; i++)
            if (placed[i].text != section.words[i]) { pause = .8f; Bad($"Мост трещит: часть №{i + 1} не на месте."); return; }
        Win();
    }
    public override void Tick(float dt, Stickman hero)
    {
        base.Tick(dt, hero);
        if (pause < 0) { pause = 0; placed.Clear(); }
        float x = Left;
        var to = new Dictionary<Word, Vector2>();
        foreach (var w in placed) { to[w] = new Vector2(x + w.width / 2, Top - .4f); x += w.width; }
        foreach (var w in words)
        {
            Vector2 t = to.TryGetValue(w, out var q) ? q : w.home;
            if (pause > 0) t.y += Mathf.Sin(Time.time * 50 + w.width * 7) * .12f;
            w.tr.localPosition = Vector3.Lerp(w.tr.localPosition, t, 1 - Mathf.Exp(-12 * dt));
        }
    }
    public override float Auto(Stickman hero)
    {
        if (!Solved && placed.Count < section.words.Length) Pick(words.Find(w => w.text == section.words[placed.Count] && !placed.Contains(w)));
        return Solved ? 1 : 0;
    }
}

// 2. Два портала: добеги до «ПРАВДА» или «МИФ».
class Gates : Theory
{
    static readonly (string s, bool yes, string why)[] Q =
    {
        ("Чтобы тело ехало с постоянной скоростью, его надо всё время толкать сильнее, чем трение.", false, "Ровный ход — силы равны."),
        ("При той же силе тело вдвое тяжелее получит вдвое меньшее ускорение.", true, "a = F/m."),
        ("Комар бьётся о стекло машины: стекло давит на комара сильнее, чем комар на стекло.", false, "Третий закон: силы равны."),
        ("Если сумма сил равна нулю, тело может двигаться.", true, "Может: по прямой и равномерно."),
        ("На Луне у камня меньше масса, чем на Земле.", false, "Масса та же, меньше вес."),
    };
    int i;
    TextMesh ask, score;
    public override float StartX => 9;
    protected override void Build()
    {
        Message = "Добеги до портала: правда это или миф?";
        keys = "A/D — бежать в портал · пробел — прыжок · Q — назад";
        Floor();
        Card(new Vector2(2.6f, 5.3f), 2.4f, 2.6f, Sc.Green, out _, "ПРАВДА", .45f, Color.white);
        Card(new Vector2(15.4f, 5.3f), 2.4f, 2.6f, Art.Red, out _, "МИФ", .45f, Color.white);
        Card(new Vector2(9, 8.2f), 11, 2, Art.Paper, out ask, "", .38f);
        score = Art.Label(root, new Vector3(9, 6.6f, -.3f), "", .34f, Art.Marker);
    }
    public override void Tick(float dt, Stickman hero)
    {
        base.Tick(dt, hero);
        if (Solved) return;
        ask.text = Wrap(Q[i].s, 46);
        score.text = $"{i} из {Q.Length}";
        bool yes = hero.pos.x < 3.6f, no = hero.pos.x > 14.4f;
        if (!yes && !no) return;
        if (yes == Q[i].yes) { Good("Верно! " + Q[i].why); if (++i == Q.Length) { Win(); score.text = ask.text = ""; } }
        else Bad("Мимо. " + Q[i].why + " Беги ещё раз.");
        hero.Place(9, Top);
    }
    public override float Auto(Stickman hero) => Solved ? 1 : Q[i].yes ? -1 : 1;
}

// 3. Ловец слов: подставь человечка под нужное падающее слово.
class Catch : Theory
{
    static readonly (string s, string[] w)[] Q =     // первое слово — верное
    {
        ("Сила трения направлена ___ скольжения.", new[] { "против", "вдоль", "вверх" }),
        ("Чем сильнее прижаты поверхности, тем трение ___.", new[] { "больше", "меньше", "мягче" }),
        ("Коэффициент μ зависит от ___ поверхностей.", new[] { "материала", "цвета", "возраста" }),
        ("Смазка трение ___.", new[] { "уменьшает", "удваивает", "создаёт" }),
    };
    int i;
    TextMesh ask;
    readonly Transform[] drop = new Transform[3];
    readonly TextMesh[] text = new TextMesh[3];
    float y = 9;
    int shift;
    public override float StartX => 9;
    float X(int k) => 4 + (k + shift) % 3 * 5;
    protected override void Build()
    {
        Message = "Лови нужное слово: встань под него.";
        keys = "A/D — двигаться · пробел — прыгнуть навстречу · Q — назад";
        Floor();
        Card(new Vector2(9, 8.6f), 12, 1, Art.Paper, out ask, "", .38f);
        for (int k = 0; k < 3; k++) drop[k] = Card(new Vector2(X(k), y), 2.8f, .8f, Art.Marker, out text[k]);
    }
    public override void Tick(float dt, Stickman hero)
    {
        base.Tick(dt, hero);
        if (Solved) { foreach (var d in drop) d.gameObject.SetActive(false); return; }
        ask.text = Q[i].s;
        y -= dt * 1.3f;
        for (int k = 0; k < 3; k++)
        {
            text[k].text = Q[i].w[k];
            drop[k].localPosition = new Vector3(X(k), y, 0);
            if (y - .4f < hero.pos.y + Stickman.Height && Mathf.Abs(hero.pos.x - X(k)) < 1.5f)
            {
                if (k == 0) { Good("Поймал! " + Q[i].s.Replace("___", Q[i].w[0])); i++; }
                else Bad($"«{Q[i].w[k]}» — не то. Подумай ещё.");
                y = 9; shift++;
                if (i == Q.Length) { Win(); ask.text = ""; }
                return;
            }
        }
        if (y < Top + .4f) { y = 9; shift++; }
    }
    public override float Auto(Stickman hero) => Solved ? 1 : Mathf.Abs(X(0) - hero.pos.x) < .3f ? 0 : Mathf.Sign(X(0) - hero.pos.x);
}

// 4. Найди ошибку в определении.
class Mistake : Theory
{
    static readonly (string[] w, int bad, string fix)[] Q =
    {
        (new[] { "Неподвижный", "блок", "даёт", "выигрыш", "в силе" }, 2, "Не даёт: он только меняет направление."),
        (new[] { "Подвижный", "блок", "уменьшает", "нужную силу", "в три раза" }, 4, "В два раза."),
        (new[] { "Натяжение", "лёгкой", "нити", "везде", "разное" }, 4, "Везде одинаковое."),
        (new[] { "Выиграв", "в силе,", "мы", "выигрываем", "и в пути" }, 3, "Проигрываем в пути."),
    };
    int i;
    readonly List<Transform> tiles = new List<Transform>();
    protected override void Build() { keys = "щёлкни по неверному слову · Q — назад"; Floor(); Message = "Учитель ошибся нарочно. Где?"; Show(); }
    void Show()
    {
        foreach (var t in tiles) Object.Destroy(t.gameObject);
        tiles.Clear();
        for (int k = 0; k < Q[i].w.Length; k++)
        {
            var at = new Vector2(2.2f + k * 3.4f, 7 + (k % 2) * .9f);
            tiles.Add(Card(at, 3.2f, 1, Art.Paper, out _, Q[i].w[k], .36f));
        }
    }
    public override void Click(Vector2 p)
    {
        if (Solved) return;
        for (int k = 0; k < tiles.Count; k++)
        {
            if (!Hit(p, tiles[k], 3.2f, 1)) continue;
            if (k != Q[i].bad) { Bad("Это слово стоит правильно."); return; }
            Good("Нашёл! " + Q[i].fix);
            if (++i == Q.Length) Win(); else Show();
            return;
        }
    }
    public override void Tick(float dt, Stickman hero)
    {
        base.Tick(dt, hero);
        for (int k = 0; k < tiles.Count; k++) tiles[k].localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 2 + k) * 4);
    }
    public override float Auto(Stickman hero) { if (!Solved) Click(tiles[Q[i].bad].localPosition); return Solved ? 1 : 0; }
}

// 5. Кузница формул.
class Forge : Theory
{
    static readonly (string name, string[] parts)[] Q =
    {
        ("Энергия движения:  E =", new[] { "m", "·", "v²", "/", "2" }),
        ("Энергия на высоте:  E =", new[] { "m", "·", "g", "·", "h" }),
        ("Энергия пружины:  E =", new[] { "k", "·", "x²", "/", "2" }),
    };
    static readonly string[] Extra = { "v", "+" };
    int i, n;
    TextMesh anvil;
    readonly List<(Transform t, string s)> tiles = new List<(Transform, string)>();
    protected override void Build()
    {
        keys = "щёлкай по частям формулы по порядку · Q — назад";
        Message = "Кузница: собери формулу. Есть лишние детали!";
        Floor();
        Card(new Vector2(9, 8.6f), 11, 1.3f, Sc.Dark, out anvil, "", .55f, Art.Marker);
        Show();
    }
    void Show()
    {
        foreach (var x in tiles) Object.Destroy(x.t.gameObject);
        tiles.Clear(); n = 0;
        var all = new List<string>(Q[i].parts); all.AddRange(Extra);
        for (int k = 0; k < all.Count; k++)
        {
            var at = new Vector2(3 + (k * 3 + 1) % all.Count * 2f, 6.2f);
            tiles.Add((Card(at, 1.6f, 1.2f, Art.Marker, out _, all[k], .6f), all[k]));
        }
        Text();
    }
    void Text() => anvil.text = Q[i].name + " " + string.Join(" ", Q[i].parts, 0, n) + (n < Q[i].parts.Length ? " _" : "");
    public override void Click(Vector2 p)
    {
        if (Solved) return;
        foreach (var x in tiles)
        {
            if (!x.t.gameObject.activeSelf || !Hit(p, x.t, 1.6f, 1.2f)) continue;
            if (x.s != Q[i].parts[n]) { Bad($"«{x.s}» сюда не подходит: металл треснул."); return; }
            x.t.gameObject.SetActive(false); n++; Sfx.Tone(300 + n * 90, 320 + n * 90, .1f); Text();
            if (n == Q[i].parts.Length) { Good("Выковано!"); if (++i == Q.Length) Win(); else Show(); }
            return;
        }
    }
    public override float Auto(Stickman hero)
    {
        if (!Solved) { var x = tiles.Find(t => t.t.gameObject.activeSelf && t.s == Q[i].parts[n]); Click(x.t.localPosition); }
        return Solved ? 1 : 0;
    }
}

// 6. Тир: сбей шарик с правильным ответом.
class Balloons : Theory
{
    static readonly (string s, string[] a)[] Q =    // первый ответ — верный
    {
        ("Импульс тела — это…", new[] { "m·v", "m·a", "m·g" }),
        ("2 кг летят со скоростью 3 м/с. p = ?", new[] { "6", "5", "1,5" }),
        ("Ружьё при выстреле толкает тебя…", new[] { "назад", "вперёд", "никуда" }),
        ("Два равных шара: один ударил стоящий. Первый…", new[] { "встал", "отскочил", "ускорился" }),
        ("Импульс сохраняется в системе…", new[] { "замкнутой", "любой", "тяжёлой" }),
    };
    int i;
    TextMesh ask;
    readonly Transform[] b = new Transform[3];
    readonly TextMesh[] t = new TextMesh[3];
    Vector2 Spot(int k) => new Vector2(9 + Mathf.Sin(time * .7f + k * 2.1f) * 6.5f, 5.9f + Mathf.Sin(time * 1.3f + k * 2.4f) * 1.1f);
    protected override void Build()
    {
        keys = "щёлкай по шарику с верным ответом · Q — назад";
        Message = "Тир: сбей шарик с правильным ответом.";
        Floor();
        Card(new Vector2(9, 8.6f), 12, 1, Art.Paper, out ask, "", .38f);
        var colors = new[] { Art.Red, Sc.Green, Art.Water };
        for (int k = 0; k < 3; k++)
        {
            b[k] = Art.Group(root, "Balloon");
            Art.Ball(b[k], Vector3.zero, 1.9f, colors[k]);
            t[k] = Art.Label(b[k], new Vector3(0, 0, -1.1f), "", .4f, Color.white);
        }
    }
    public override void Tick(float dt, Stickman hero)
    {
        base.Tick(dt, hero);
        if (Solved) { foreach (var x in b) x.gameObject.SetActive(false); return; }
        ask.text = Q[i].s;
        for (int k = 0; k < 3; k++) { b[k].localPosition = Spot(k); t[k].text = Q[i].a[k]; }
    }
    public override void Click(Vector2 p)
    {
        if (Solved) return;
        for (int k = 0; k < 3; k++)
        {
            if ((p - (Vector2)b[k].localPosition).magnitude > 1) continue;
            if (k != 0) { Bad("Бах — но ответ не тот."); return; }
            Good("Точно в цель!");
            Fx.Confetti(root, b[k].localPosition, 30);
            if (++i == Q.Length) { Win(); ask.text = ""; }
            return;
        }
    }
    public override float Auto(Stickman hero) { if (!Solved) Click(b[0].localPosition); return Solved ? 1 : 0; }
}

// 7. Парные карточки.
class Memory : Theory
{
    static readonly string[] Pairs = { "Плечо силы", "путь от опоры\nдо силы", "Момент", "F · l", "Равновесие", "F₁l₁ = F₂l₂", "Длиннее плечо", "нужна меньшая\nсила" };
    class C { public Transform t; public TextMesh text; public int id; public bool open, done; }
    readonly List<C> cards = new List<C>();
    C first, second;
    protected override void Build()
    {
        keys = "открывай по две карточки и ищи пары · Q — назад";
        Message = "Найди пары: понятие и его смысл.";
        Floor();
        for (int k = 0; k < 8; k++)
        {
            int id = (k * 3 + 1) % 8;
            var c = new C { id = id };
            c.t = Card(new Vector2(3 + k % 4 * 4, k < 4 ? 8 : 6), 3.7f, 1.6f, Art.Paper, out c.text, "?", .3f);
            cards.Add(c);
        }
    }
    public override void Click(Vector2 p)
    {
        if (Solved || pause > 0) return;
        var c = cards.Find(x => !x.open && Hit(p, x.t, 3.7f, 1.6f));
        if (c == null) return;
        c.open = true; c.text.text = Pairs[c.id]; Sfx.Tone(500, 600, .08f);
        if (first == null) { first = c; return; }
        second = c;
        if (first.id / 2 == second.id / 2)
        {
            first.done = second.done = true; first = second = null;
            Good("Пара!");
            if (cards.TrueForAll(x => x.done)) Win();
        }
        else { pause = 1.1f; Bad("Не пара. Запомни, где что лежит."); }
    }
    public override void Tick(float dt, Stickman hero)
    {
        base.Tick(dt, hero);
        if (second != null && pause <= 0)
        {
            foreach (var c in new[] { first, second }) { c.open = false; c.text.text = "?"; }
            first = second = null;
        }
        foreach (var c in cards)
            c.t.localScale = Vector3.one * (c.done ? .85f : 1);
    }
    public override float Auto(Stickman hero)
    {
        if (!Solved && pause <= 0)
        {
            var c = first == null ? cards.Find(x => !x.done && !x.open) : cards.Find(x => !x.open && x.id / 2 == first.id / 2);
            Click(c.t.localPosition);
        }
        return Solved ? 1 : 0;
    }
}

// 8. Тонет или всплывает.
class SinkFloat : Theory
{
    static readonly (string name, string rho, int a)[] Q =    // 0 — всплывёт, 1 — зависнет, 2 — утонет
    {
        ("Пробка", "240", 0), ("Кирпич", "1800", 2), ("Лёд", "900", 0), ("Подлодка в равновесии", "1000", 1), ("Железный гвоздь", "7800", 2), ("Яблоко", "800", 0),
    };
    static readonly string[] Names = { "ВСПЛЫВЁТ", "ЗАВИСНЕТ", "УТОНЕТ" };
    int i, going = -1;
    Transform obj;
    TextMesh label;
    readonly Transform[] btn = new Transform[3];
    protected override void Build()
    {
        keys = "реши, что будет в воде (ρ воды = 1000 кг/м³) · Q — назад";
        Message = "Аквариум: что сделает предмет?";
        Floor();
        Art.Box(root, new Vector3(7, 6.5f, .5f), new Vector3(8, 5, .2f), Art.Water);
        obj = Card(new Vector2(7, 6.5f), 4.2f, 1.2f, Art.Wood, out label, "", .28f, Color.white);
        for (int k = 0; k < 3; k++) btn[k] = Card(new Vector2(14, 8.3f - k * 1.5f), 3.4f, 1.1f, k == 0 ? Sc.Green : k == 1 ? Art.Marker : Art.Red, out _, Names[k], .36f, k == 1 ? Art.Ink : Color.white);
    }
    public override void Click(Vector2 p)
    {
        if (Solved || going >= 0) return;
        for (int k = 0; k < 3; k++)
        {
            if (!Hit(p, btn[k], 3.4f, 1.1f)) continue;
            going = Q[i].a; pause = 1.4f;
            if (k == Q[i].a) Good("Верно!"); else Bad($"Нет: {Names[Q[i].a].ToLower()}. Сравни плотности.");
            if (k == Q[i].a) i++;
            return;
        }
    }
    public override void Tick(float dt, Stickman hero)
    {
        base.Tick(dt, hero);
        float y = going < 0 ? 6.5f + Mathf.Sin(time * 2) * .15f : going == 0 ? 8.7f : going == 1 ? 6.5f : 4.8f;
        obj.localPosition = Vector3.Lerp(obj.localPosition, new Vector3(7, y, 0), 1 - Mathf.Exp(-3 * dt));
        if (going >= 0 && pause <= 0)
        {
            going = -1;
            if (i == Q.Length && !Solved) { Win(); obj.gameObject.SetActive(false); }
        }
        if (i < Q.Length && going < 0) label.text = $"{Q[i].name}\nρ = {Q[i].rho} кг/м³";
    }
    public override float Auto(Stickman hero) { if (!Solved && going < 0 && i < Q.Length) Click(btn[Q[i].a].localPosition); return Solved ? 1 : 0; }
}
