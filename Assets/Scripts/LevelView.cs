#if UNITY_WEBGL && !UNITY_EDITOR
using PlayerPrefs = AtlasSave;
#endif
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

// Уровень: один опыт (задача) или три зала подряд (большой уровень). Решил — дверь открылась.
public class LevelView
{
    const float FloorY = 1.6f, InsideY = -40, Spacing = 20;
    static readonly CultureInfo Ru = new CultureInfo("ru-RU");

    class Stage
    {
        public Problem p;
        public float c, open;
        public double value;
        public bool solved;
        public Sc sc;
        public System.Action<double, float> draw;
        public Transform door;
        public Gizmo gizmo;
        public Transform tag, button, star, fix;
        public Vector2 fixAt;
        public TextMesh valueText;
        public Vector2 buttonAt;
        public int index;
    }

    readonly Game game;
    readonly Transform page;
    readonly Camera cam;
    readonly Section section;
    readonly int s, l;
    readonly List<Stage> stages = new List<Stage>();
    public readonly List<Rect> solids = new List<Rect>();
    public readonly Stickman hero;
    public Theory inside;
    bool reading;                                // открыта страница с теорией
    public void Play() => reading = false;
    readonly Transform teacher;
    public float autoMove;
    public bool autoJump, autopilot;

    readonly int practiceIndex;
    int attempts;
    int stage, fails;
    float diveIn = -1, back = -1;
    float run = -1, dive = -1, camX;
    const float RunTime = 2.6f;
    bool notebook, showHint;
    float shake, toast;
    Progress.Unlock opened;
    public Pointer2? fake;                       // для проверки управления без мыши
    public Gizmo CurGizmo => Cur.gizmo;
    public double CurValue => Cur.value;
    public Vector2 CurButton => Cur.buttonAt;
    public Vector2 CurFix => Cur.fixAt;
    public float CurStarX => Cur.c - 6.6f;
    public bool CurStarTaken => !Cur.star.gameObject.activeSelf;
    public bool Complete { get; private set; }
    bool insideActive;
    public bool InInside => insideActive;
    public bool Running => run >= 0;
    public bool Diving => dive >= 0;
    public bool Solved => Cur.solved;
    public int StageIndex => stage;
    Stage Cur => stages[stage];
    string say;
    bool Learned { get => PlayerPrefs.GetInt("learn" + s) == 1; set { PlayerPrefs.SetInt("learn" + s, value ? 1 : 0); PlayerPrefs.Save(); } }

    static string N(double v) => v.ToString("0.##", Ru);

    public LevelView(Game game, Transform root, Camera cam, int s, int l, int exercise = -1)
    {
        practiceIndex = exercise;
        this.game = game; this.cam = cam; this.s = s; this.l = l;
        section = Levels.All[s];
        page = Art.Group(root, "Page");
        var list = l == 2 ? section.boss : new[] { section.train[l] };
        if (exercise >= 2) list = new[] { section.boss[exercise - 2] };
        for (int i = 0; i < list.Length; i++) stages.Add(new Stage { p = list[i], c = 9 + Spacing * i, value = list[i].start });
        if (game.TrainLesson != null) stages[0].p = game.TrainProblem();
        float end = stages[stages.Count - 1].c + 11;
        BuildBook(end);
        Art.Box(page, new Vector3(end / 2, FloorY - 0.2f, 0.4f), new Vector3(end, 0.4f, 2.0f), Art.Ink);
        Art.Box(page, new Vector3(end / 2, FloorY + 0.01f, 0.4f), new Vector3(end, 0.03f, 2.02f), Art.Marker);
        for (int i = 0; i < stages.Count; i++) BuildStage(stages[i], exercise >= 0 ? exercise : (l == 2 ? i + 2 : l));
        teacher = Models.Teacher(page, new Vector3(Cur.c + 7.3f, FloorY, 0.3f));
        hero = Stickman.Create(page, Art.Ink);
        hero.maxX = end;
        Progress.Equip(hero);
        hero.Place(Cur.c - 8.2f, FloorY);
        camX = Cur.c;
        say = l == 2 && exercise < 0 ? "Большой уровень: три опыта, и управлять каждым надо по-своему." : "Прочитай задачу сверху. " + Cur.gizmo.how;
        Frame();
    }

    void BuildBook(float end)
    {
        float mid = end / 2, w = end + 8;
        Art.Box(page, new Vector3(mid, 5, 2.0f), new Vector3(w + 1, 17, 0.6f), new Color(0.35f, 0.13f, 0.12f));
        Art.Box(page, new Vector3(mid, 5, 1.55f), new Vector3(w + 0.4f, 16.4f, 0.3f), new Color(0.85f, 0.80f, 0.68f));
        Art.Box(page, new Vector3(mid, 5, 1.3f), new Vector3(w, 16, 0.2f), Art.Paper);
        for (float y = -2.6f; y < 13; y += 0.7f) Art.Box(page, new Vector3(mid, y, 1.19f), new Vector3(w - 0.4f, 0.025f, 0.01f), Art.Line);
        Art.Box(page, new Vector3(-1.2f, 5, 1.18f), new Vector3(0.05f, 16, 0.01f), Art.Red);
    }

    void BuildStage(Stage st, int index)
    {
        float c = st.c;
        st.sc = new Sc(Art.Group(page, "Scene", new Vector3(c, FloorY, 0.7f)));
        st.draw = game.TrainLesson == null
            ? Scenes.Get(s, index)(st.sc)
            : Scenes.AtlasTrains(st.sc, game.TrainLesson);
        st.gizmo = Gizmo.Create(s, index, Art.Group(page, "Controls", new Vector3(c, FloorY, -0.1f)), st.p);
        st.value = st.gizmo.Start0;
        st.index = index;
        BuildHud(st);                             // до Draw: пока все части жеста видны
        st.draw(st.value, 0);
        st.gizmo.Draw(st.value);
        bool button = st.gizmo.needsButton;
        if (button)
        {
            Art.Box(page, new Vector3(c - 7.2f, FloorY + 0.12f, 0), new Vector3(0.7f, 0.24f, 0.5f), Art.Wood);
            Art.Ball(page, new Vector3(c - 7.2f, FloorY + 0.3f, 0), 0.42f, Art.Red);
            Art.Label(page, new Vector3(c - 7.2f, FloorY - 0.6f, -0.7f), "пуск (E)", 0.28f, Art.Ink);
        }
        // дверь дальше: открывается, когда опыт удался
        st.door = Art.Group(page, "Door", new Vector3(c + 8.6f, FloorY, 0));
        Art.Box(st.door, new Vector3(0, 1.5f, 0), new Vector3(0.4f, 3f, 1.4f), Art.Wood);
        Art.Ball(st.door, new Vector3(-0.25f, 1.4f, -0.5f), 0.22f, Models.Gold);
        st.draw(st.value, 0);
    }

    // Всё управление — прямо в сцене: табличка с числом и кнопка пуска рядом с предметом, который крутят.
    void BuildHud(Stage st)
    {
        // табло висит над самим опытом — там не мешает ни сцене, ни руке
        var parts = st.gizmo.root.GetComponentsInChildren<Renderer>();
        var b = parts[0].bounds;
        foreach (var r in parts) b.Encapsulate(r.bounds);
        float x = Mathf.Clamp(b.center.x - st.c, -3f, 3f), y = 6.15f;
        st.tag = Art.Group(page, "Tag", new Vector3(st.c + x, FloorY + y, -.35f));
        bool button = st.gizmo.needsButton;
        float width = 3.5f, left = button ? -.75f : 0;
        Art.Box(st.tag, new Vector3(left, 0, 0), new Vector3(width + .1f, .66f, .08f), Art.Marker);
        Art.Box(st.tag, new Vector3(left, 0, -.05f), new Vector3(width, .56f, .06f), Art.Deep);
        st.valueText = Art.Label(st.tag, new Vector3(left, 0, -.12f), "", .24f, Color.white);
        Art.Label(st.tag, new Vector3(left, .52f, -.12f), st.gizmo.verb, .27f, Art.Red);
        if (button)
        {
            st.button = Art.Group(st.tag, "Go", new Vector3(1.75f, 0, 0));
            Art.Box(st.button, Vector3.zero, new Vector3(1.4f, .7f, .12f), Sc.Green);
            Art.Label(st.button, new Vector3(0, 0, -.12f), "ПУСК", .34f, Color.white);
            st.buttonAt = new Vector2(x + 1.75f, y);
        }
        if (st.gizmo.fix != 0)
        {
            float at = left - 2.25f;
            st.fix = Art.Group(st.tag, "Fix", new Vector3(at, 0, 0));
            Art.Box(st.fix, Vector3.zero, new Vector3(.8f, .7f, .12f), Art.Red);
            Art.Label(st.fix, new Vector3(0, .02f, -.12f), st.gizmo.fix < 0 ? "−1" : "+1", .36f, Color.white);
            st.fixAt = new Vector2(x + at, y);
        }
        // звезда над полом: достать прыжком, во втором зале — только двойным
        st.star = Progress.Star(page, new Vector3(st.c - 6.6f, FloorY + (st.index == 3 ? 2.75f : 1.75f), 0), .34f);
        if (Progress.HasBonus(s, st.index)) st.star.gameObject.SetActive(false);
    }

    void Gain(int stars, int before, Vector3 at)
    {
        if (stars <= 0) return;
        Fx.Float(page, at, "+" + stars + " ★", Art.Red);
        foreach (var u in Progress.All)
            if (u.need > before && u.need <= before + stars)
            {
                opened = u; toast = 5;
                Sfx.Fanfare();
                Progress.Equip(hero);
            }
    }

    // ---------- действия ----------
    public void SetValue(double v)
    {
        if (Running || Cur.solved) return;
        var p = Cur.p;
        v = System.Math.Round(System.Math.Max(p.min, System.Math.Min(p.max, v)), 3);
        if (v == Cur.value) return;
        Cur.value = v;
        Sfx.Tone(350 + (float)((v - p.min) / (p.max - p.min)) * 500, 500, 0.05f);
    }

    // Optional numeric controls share the same value and win condition as gestures.
    string entry;
    bool manual;
    double[] Choices => Cur.gizmo is Choose pick ? pick.values :
                        Cur.gizmo is Bubbles bubbles ? bubbles.values : null;
    bool CanEdit => !Running && !Cur.solved && !Complete && !insideActive && !Diving && diveIn < 0;
    bool ValidNumber(double v)
    {
        var p = Cur.p;
        if (Choices is double[] values) return System.Array.IndexOf(values, v) >= 0;
        if (v < p.min || v > p.max) return false;
        double i = (v - p.min) / p.step;
        return System.Math.Abs(i - System.Math.Round(i)) < 1e-6;
    }
    bool ReadNumber(out double v)
    {
        v = Cur.value;
        if (entry == null) return ValidNumber(v);
        return double.TryParse(entry, NumberStyles.AllowDecimalPoint, Ru, out v) && ValidNumber(v);
    }
    void EditNumber(string input)
    {
        foreach (char ch in input)
        {
            if (ch == '\b')
            {
                entry ??= N(Cur.value);
                if (entry.Length > 0) entry = entry.Substring(0, entry.Length - 1);
            }
            else if (ch == ',' || ch == '.')
            {
                if (string.IsNullOrEmpty(entry)) entry = "0";
                if (!entry.Contains(",")) entry += ",";
            }
            else if (ch >= '0' && ch <= '9' && (entry == null || entry.Length < 9)) entry += ch;
            else continue;
            manual = true;
            Cur.gizmo.Reset();
        }
        if (entry != null && ReadNumber(out double v)) SetValue(v);
    }
    void StepNumber(int direction)
    {
        manual = true;
        entry = null;
        Cur.gizmo.Reset();
        if (Choices is double[] choices)
        {
            int i = System.Array.BinarySearch(choices, Cur.value);
            i = i >= 0 ? i + direction : ~i + (direction < 0 ? -1 : 0);
            SetValue(choices[Mathf.Clamp(i, 0, choices.Length - 1)]);
        }
        else SetValue(Cur.value + direction * Cur.p.step);
    }
    void EndEdit() { manual = false; entry = null; }
    void InputBar(float w)
    {
        var p = Cur.p;
        float x = w / 2 - 436;
        Ui.Box(new Rect(x, 618, 872, 58), Ui.Card);
        bool valid = ReadNumber(out _);
        string range = Choices is double[] opts ? string.Join("  ·  ", System.Array.ConvertAll(opts, N))
                      : $"{N(p.min)}–{N(p.max)}  ·  шаг {N(p.step)}";
        GUI.Label(new Rect(x+12, 621, 315, 52), $"<b>{p.param}, {p.unit}</b>\n<size=15>{range}</size>", Ui.Center);
        if (Ui.Btn(new Rect(x+335, 624, 48, 46), "−")) StepNumber(-1);
        string label = entry == null ? N(Cur.value) : entry + "|";
        if (!valid) label = "<color=#b02020>" + label + "</color>";
        if (Ui.Btn(new Rect(x+389, 624, 130, 46), label, true, entry != null)) {
            Cur.gizmo.Reset(); manual = true; entry = "";
        }
        if (Ui.Btn(new Rect(x+525, 624, 48, 46), "+")) StepNumber(1);
        GUI.Label(new Rect(x+576, 622, 144, 50), valid ? "<size=16>Цифры или ↑ ↓</size>" :
            entry == "" ? "<size=16>Введи число</size>" : "<size=15><color=#b02020>Проверь число</color></size>", Ui.Center);
        if (Ui.Btn(new Rect(x+722, 624, 140, 46), "Пуск  Enter", valid, true)) Launch();
    }

    public void Launch()
    {
        if (!CanEdit || (manual && !ReadNumber(out _))) return;
        EndEdit();
        run = 0; back = -1;
        say = "Смотри внимательно…";
        Sfx.Tone(180, 90, 0.15f);
    }

    void Finish()
    {
        var p = Cur.p;
        run = -1;
        back = 1.2f;
        Cur.solved = p.Wins(Cur.value);
        if (practiceIndex >= 0)
        {
            attempts++;
            AtlasSave.Notify("trial", Cur.value, Cur.solved ? 1 : 0);
        }
        if (game.TrainLesson != null)
            AtlasSave.Notify("train", Cur.value, Cur.solved ? 1 : 0);
        if (Cur.solved)
        {
            say = "Опыт удался! Дверь открыта — иди направо (D).";
            Sfx.Tone(880, 1320, 0.45f);
            Fx.Confetti(page, new Vector3(Cur.c, FloorY + 3, -.5f), 70);
            int before = Progress.Stars;
            Gain(Progress.Solve(s, Cur.index, fails), before, new Vector3(Cur.c, FloorY + 4, -1));
            fails = 0;
            return;
        }
        fails++;
        say = $"{p.outName}: {N(System.Math.Round(p.result(Cur.value), 2))} {p.outUnit}, а нужно {N(p.target)} {p.outUnit}.";
        if (fails >= 2) showHint = true;
        if (!Learned || fails % 3 == 0) diveIn = 2.2f;   // не получается — снова в книгу
        Sfx.Tone(160, 100, 0.35f);
        shake = .45f;
    }

    void Respawn()
    {
        hero.Place(Cur.c - 7.2f, FloorY);
    }

    public void StartDive()
    {
        if (Diving || Running || Complete) return;
        diveIn = -1;
        dive = 0;
        Sfx.Tone(900, 120, 0.9f);
    }

    void SwapWorld()
    {
        insideActive = !insideActive;
        if (insideActive)
        {
            if (inside == null) { inside = Theory.Create(s, page, section); inside.root.localPosition = new Vector3(0, InsideY, 0); }
            reading = !inside.Solved;
            hero.transform.SetParent(inside.root, false);
            hero.maxX = 18;
            hero.Place(inside.StartX, Theory.Top);
        }
        else
        {
            hero.transform.SetParent(page, false);
            hero.maxX = stages[stages.Count - 1].c + 11;
            Respawn();
            say = "Правило у тебя в тетради (N). Теперь примени его к опыту!";
        }
    }

    public void Update(float dt)
    {
        if (Input.GetKeyDown(KeyCode.Escape) && manual) { EndEdit(); return; }
        if (Input.GetKeyDown(KeyCode.Escape) || (!CanEdit && Input.GetKeyDown(KeyCode.Backspace))) { game.section = s; game.Show(Game.Screen_.Section); return; }
        if (Input.GetKeyDown(KeyCode.N)) notebook = !notebook;
        Models.Animate(teacher, Running || Time.time % 6 < 2);

        if (Diving)
        {
            float before = dive;
            dive += dt / 1.4f;
            if (before < 0.5f && dive >= 0.5f) SwapWorld();
            if (dive >= 1) dive = -1;
            Frame();
            return;
        }

        float move = autopilot ? autoMove : (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0) - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1 : 0);
        bool jump = autopilot ? autoJump : Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.W);
        if (game.TouchMove != 0) move = game.TouchMove;
        jump |= game.TouchJump;
        autoJump = false;
        if (Complete) { move = 0; jump = false; }

        if (insideActive) InsideUpdate(move, jump, dt);
        else PageUpdate(move, jump, dt);
        if (game.level == this) Frame();   // уровень мог смениться экраном награды
    }

    void PageUpdate(float move, bool jump, float dt)
    {
        if (Input.GetKeyDown(KeyCode.H)) showHint = !showHint;
        if (CanEdit && !autopilot)
        {
            EditNumber(Input.inputString);
            if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.KeypadPlus)) StepNumber(1);
            if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.KeypadMinus)) StepNumber(-1);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) ||
                (Cur.gizmo.needsButton && Input.GetKeyDown(KeyCode.E) && Mathf.Abs(hero.pos.x - (Cur.c - 7.2f)) < 1.4f))
            {
                if (ReadNumber(out _)) Launch();
                else manual = true;
            }
        }
        if (CanEdit)
        {
            var m = fake ?? Mouse(Cur.c);
            var off = m.pos - Cur.buttonAt;
            var fo = m.pos - Cur.fixAt;
            float scale = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
            bool overBar = !fake.HasValue && (Screen.height - Input.mousePosition.y) / scale >= 618;
            if (Cur.button != null && m.down && Mathf.Abs(off.x) < .75f && Mathf.Abs(off.y) < .4f) Launch();
            else if (Cur.fix != null && m.down && Mathf.Abs(fo.x) < .45f && Mathf.Abs(fo.y) < .4f) StepNumber(Cur.gizmo.fix);
            else if (m.down && !overBar && Mathf.Abs(m.pos.x - (Cur.valueText.transform.position.x - Cur.c)) < 1.75f &&
                     Mathf.Abs(m.pos.y - (Cur.valueText.transform.position.y - FloorY)) < .33f)
            { Cur.gizmo.Reset(); manual = true; entry = ""; }
            else if ((!overBar || Cur.gizmo.Live) && (!manual || m.down || m.scroll != 0))
            {
                EndEdit();
                double v = Cur.value;
                bool go = Cur.gizmo.Tick(m, ref v, dt);
                SetValue(v);
                if (go) Launch();
            }
        }
        else Cur.gizmo.Reset();
        if (Input.GetKeyDown(KeyCode.R)) { EndEdit(); run = -1; Respawn(); say = "Попытка сброшена."; }
        if (Input.GetKeyDown(KeyCode.Q) && Learned) StartDive();

        if (Running)
        {
            run += dt;
            if (run >= RunTime) Finish();
        }

        bool riding = false;
        foreach (var st in stages)
        {
            float k = st == Cur && Running ? Mathf.Clamp01(run / RunTime) : st.solved || (st == Cur && back > 0) ? 1 : 0;
            st.sc.ride = null;
            st.sc.live = st == Cur && st.gizmo.Live;
            bool shown = st == Cur && !Running && !st.solved;
            st.gizmo.root.gameObject.SetActive(shown);
            if (shown) st.gizmo.Draw(st.value);
            st.tag.gameObject.SetActive(st == Cur && !st.solved);
            st.valueText.text = $"{st.p.param}: <b>{N(st.value)}</b> {st.p.unit}";
            if (st.button != null) st.button.gameObject.SetActive(!Running);
            st.star.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 3) * 50, 0);
            if (st.star.gameObject.activeSelf && Mathf.Abs(hero.pos.x - st.star.localPosition.x) < .5f
                && hero.pos.y + Stickman.Height > st.star.localPosition.y - .25f && !riding)
            {
                st.star.gameObject.SetActive(false);
                int before = Progress.Stars;
                Sfx.Tone(900, 1500, .25f);
                Gain(Progress.Bonus(s, st.index), before, st.star.localPosition + Vector3.back);
            }
            st.draw(st.value, k);
            if (st == Cur && (Running || back > 0) && st.sc.ride is Vector2 at)
            {
                hero.Place(st.c + at.x, FloorY + at.y);
                riding = true;
            }
            st.open = Mathf.MoveTowards(st.open, st.solved ? 1 : 0, dt * 1.5f);
            st.door.localScale = new Vector3(1, 1 - st.open * 0.96f, 1);
            st.door.localPosition = new Vector3(st.c + 8.6f, FloorY + st.open * 3f, 0);
        }
        if (back > 0 && (back -= dt) <= 0 && Cur.sc.ride != null) Respawn();

        solids.Clear();
        solids.Add(new Rect(0, FloorY - 0.4f, hero.maxX, 0.4f));
        foreach (var st in stages)
            if (!st.solved) solids.Add(new Rect(st.c + 8.4f, FloorY, 0.4f, 3));
        if (!riding) hero.Move(move, jump, solids, dt, !autopilot && (Input.GetKey(KeyCode.Space) || Input.GetKey(KeyCode.W)));

        if (diveIn > 0 && (diveIn -= dt) <= 0) StartDive();   // первый промах — в изнанку
        if (Cur.solved && stage < stages.Count - 1 && hero.pos.x > Cur.c + 9.8f)
        {
            stage++; showHint = false; fails = 0; back = -1;
            teacher.localPosition = new Vector3(Cur.c + 7.3f, FloorY, 0.3f);
            say = $"Зал {stage + 1} из {stages.Count}. Тут другой опыт и другое управление: " + Cur.gizmo.how;
        }
        if (!Complete && stages[stages.Count - 1].solved && hero.pos.x > stages[stages.Count - 1].c + 9.6f)
        {
            Complete = true;
            if (practiceIndex >= 0)
            {
                // An isolated stage never unlocks the whole three-stage finale.
                if (practiceIndex < 2) game.LevelWon(s, l, !Game.Done(s, l));
                Sfx.Fanfare();
                AtlasSave.Notify("practiceDone", practiceIndex, attempts);
                return;
            }
            bool first = !Game.Done(s, l);
            if (l != 2) Sfx.Fanfare();
            game.LevelWon(s, l, first);
        }
    }

    Pointer2 Mouse(float c)
    {
        var ray = cam.ScreenPointToRay(Input.mousePosition);
        var q = ray.GetPoint((-0.35f - ray.origin.z) / ray.direction.z);
        return new Pointer2
        {
            pos = new Vector2(q.x - c, q.y - FloorY),
            down = Input.GetMouseButtonDown(0), held = Input.GetMouseButton(0), scroll = Input.mouseScrollDelta.y,
            up = Input.GetMouseButtonUp(0),
        };
    }

    void InsideUpdate(float move, bool jump, float dt)
    {
        if (reading) return;
        if (Input.GetMouseButtonDown(0))
        {
            var ray = cam.ScreenPointToRay(Input.mousePosition);
            var q = ray.GetPoint((-0.25f - ray.origin.z) / ray.direction.z);
            inside.Click(new Vector2(q.x, q.y - InsideY));
        }
        bool was = inside.Solved;
        // в изнанке человечек живёт в своих координатах, на InsideY ниже страницы
        inside.Tick(dt, hero);
        solids.Clear();
        inside.Solids(solids);
        hero.Move(move, jump, solids, dt);
        if (hero.pos.y < 0) hero.Place(inside.StartX, Theory.Top);
        if (inside.Solved) Learned = true;
        if ((inside.Solved && hero.pos.x > 16.8f) || Input.GetKeyDown(KeyCode.Q)) StartDive();
    }

    void Frame()
    {
        float goal = insideActive ? 9 : Cur.c;
        camX = Diving || insideActive ? goal : Mathf.Lerp(camX, goal, 1 - Mathf.Exp(-4 * Time.deltaTime));
        float y = insideActive ? InsideY : 0;
        var eye = new Vector3(camX, 6.6f + y, -19);
        var target = new Vector3(camX, 4.9f + y, 0);
        if (shake > 0)
        {
            shake -= Time.deltaTime;
            eye.x += Mathf.Sin(Time.time * 70) * shake * .5f;
        }
        cam.fieldOfView = 34;
        cam.transform.position = eye;
        cam.transform.rotation = Quaternion.LookRotation(target - eye);
    }

    // ---------- интерфейс ----------
    public void OnGUI(float w)
    {
        if (insideActive)
        {
            Ui.Box(new Rect(w / 2 - 420, 14, 840, 62), Ui.Dark, $"<size=24><b>ИЗНАНКА СТРАНИЦЫ · {section.name}</b></size>\n{section.idea}");
            Say(w, inside.Message, inside.keys);
            if (reading)
            {
                var heads = new[] { "Правило", "В жизни", "Где ошибаются" };
                Ui.Box(new Rect(w / 2 - 460, 110, 920, 460), Ui.Card);
                GUI.Label(new Rect(w / 2 - 460, 126, 920, 36), "<size=26><b>Страница из учебника</b></size>", Ui.Center);
                for (int k = 0; k < 3; k++)
                {
                    float x = w / 2 - 440 + k * 296;
                    Ui.Box(new Rect(x, 178, 288, 290), k == 2 ? Ui.Dark : Ui.Card);
                    Ui.Box(new Rect(x + 14, 192, 260, 40), Ui.Gold, $"<b>{heads[k]}</b>");
                    var style = new GUIStyle(Ui.Center);
                    if (k == 2) style.normal.textColor = Color.white;
                    GUI.Label(new Rect(x + 18, 246, 252, 210), Theory.Cards[s][k], style);
                }
                if (Ui.Btn(new Rect(w / 2 - 140, 492, 280, 58), "Играть ▶", true, true)) Play();
            }
        }
        else
        {
            var p = Cur.p;
            float side = w - 290;
            Ui.Box(new Rect(14, 10, w - 28, 128), Ui.Card);
            string where = practiceIndex >= 0 ? "Практика" : l == 2 ? $"Большой уровень · зал {stage + 1} из {stages.Count}" : $"Задача {l + 1}";
            GUI.Label(new Rect(32, 16, side - 50, 30), $"{section.name} · {where} · «{p.title}»", Ui.Head);
            GUI.Label(new Rect(32, 46, side - 50, 46), "<b>Дано:</b> " + p.given, Ui.Text);
            GUI.Label(new Rect(32, 88, side - 50, 24), "<b>Сделай:</b> " + p.goal, Ui.Text);
            GUI.Label(new Rect(32, 112, side - 50, 24), "<b>Формула:</b>  <color=#b02020>" + p.formula + "</color>", Ui.Text);

            var next = Progress.Next;
            int have = Progress.Stars;
            GUI.Label(new Rect(side, 16, 260, 30), $"<size=26><b>★ {have}</b></size>", Ui.Center);
            GUI.Label(new Rect(side, 48, 260, 22), next == null ? "<size=14>всё открыто!</size>" : $"<size=14>ещё {next.need - have} ★ — {next.name}</size>", Ui.Center);
            if (next != null)
            {
                GUI.color = Art.Line; GUI.DrawTexture(new Rect(side + 30, 74, 200, 8), Texture2D.whiteTexture);
                GUI.color = Art.Marker; GUI.DrawTexture(new Rect(side + 30, 74, 200f * have / next.need, 8), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
            if (Ui.Btn(new Rect(side + 30, 90, 200, 38), "Подсказка (H)")) showHint = !showHint;

            if (showHint) Ui.Box(new Rect(w - 420, 144, 406, 66), Ui.Dark, "<b>Как решать:</b> " + p.hint);
            if (CanEdit && (back <= 0 || manual))
            {
                InputBar(w);
                Ui.Box(new Rect(196, 682, w - 392, 28), Ui.Dark, "<size=14>" + Cur.gizmo.how + "</size>");
            }
            else Say(w, say, Cur.gizmo.how);
        }
        if (toast > 0 && opened != null)
        {
            if (Event.current.type == EventType.Repaint) toast -= Time.deltaTime;
            Ui.Box(new Rect(w / 2 - 300, 500, 600, 96), Ui.Dark, $"<size=26><b><color=#ffc71f>ОТКРЫТО: {opened.name}</color></b></size>\n{opened.what}");
        }

        if (Ui.Btn(new Rect(14, 668, 130, 40), "← Назад")) { game.section = s; game.Show(Game.Screen_.Section); return; }
        if (Ui.Btn(new Rect(w - 180, 668, 166, 40), "Тетрадь (N)")) notebook = !notebook;
        if (notebook)
        {
            Ui.Box(new Rect(w - 430, 280, 416, 270), Ui.Card);
            GUI.Label(new Rect(w - 408, 292, 380, 30), "Тетрадь · " + section.name, Ui.Head);
            GUI.Label(new Rect(w - 408, 330, 380, 210), section.notebook + "\n\n" + (Learned ? "<b>" + string.Join(" ", section.words) + ".</b>" : "<i>Определение ещё не собрано (в изнанке).</i>"), Ui.Text);
        }
        if (Complete)
        {
            Ui.Box(new Rect(w / 2 - 280, 270, 560, 210), Ui.Card);
            GUI.Label(new Rect(w / 2 - 280, 290, 560, 50), "<size=34><b>Задача решена!</b></size>", Ui.Center);
            if (practiceIndex >= 0 || game.TrainLesson != null)
            {
                Ui.Box(new Rect(w / 2 - 250, 345, 500, 46), Ui.Card, "Результат записан в учебник");
                if (Ui.Btn(new Rect(w / 2 - 140, 406, 280, 48), "К разбору", true, true))
                    AtlasSave.Notify("return");
                return;
            }
            GUI.Label(new Rect(w / 2 - 260, 345, 520, 40), l == 0 ? "Дальше — вторая задача." : l == 1 ? "Большой уровень открыт. Там ждёт артефакт!" : "Артефакт уже у тебя.", Ui.Center);
            if (l != 2 && Ui.Btn(new Rect(w / 2 - 250, 400, 240, 56), "Дальше", true, true)) { game.Play(s, l + 1 == 2 && !(Game.Done(s, 0) && Game.Done(s, 1)) ? 0 : l + 1); return; }
            if (Ui.Btn(new Rect(w / 2 + 10, 400, 240, 56), "К разделу")) { game.section = s; game.Show(Game.Screen_.Section); return; }
        }
        if (Diving)
        {
            GUI.color = new Color(Art.Deep.r, Art.Deep.g, Art.Deep.b, 1 - Mathf.Clamp01(Mathf.Abs(dive - 0.5f) * 3));
            GUI.DrawTexture(new Rect(0, 0, w, 900), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }

    static void Say(float w, string text, string keys)
    {
        Ui.Box(new Rect(196, 618, w - 392, 58), Ui.Card, "<color=#d02e26><b>Учитель:</b></color> " + text);
        Ui.Box(new Rect(196, 682, w - 392, 28), Ui.Dark, "<size=14>" + keys + "</size>");
    }
}
