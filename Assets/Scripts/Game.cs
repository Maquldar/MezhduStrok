#if UNITY_WEBGL && !UNITY_EDITOR
using PlayerPrefs = AtlasSave;
#endif
using UnityEngine;

// Экраны: заставка → зал артефактов → раздел → уровень → награда → финал.
public partial class Game : MonoBehaviour
{
    public enum Screen_ { Intro, Menu, Section, Level, Artifact, Finale, Quests, Machine, Arcade, Map }
    public Screen_ screen;
    public LevelView level;
    public int section;

    Camera cam;
    Transform root, book, cover, traveler, show;
    TextMesh coverText;
    float time, fade = 1;
    bool confirmReset, showThings;

    public static bool Done(int s, int l) => PlayerPrefs.GetInt($"done{s}_{l}") == 1;
    public static bool Earned(int s) => Done(s, 2);
    static int EarnedCount() { int n = 0; for (int i = 0; i < Levels.All.Count; i++) if (Earned(i)) n++; return n; }

    void Start()
    {
        cam = Camera.main;
        cam.backgroundColor = new Color(0.05f, 0.06f, 0.15f);
        if (AtlasSave.Connect())
        {
            AtlasSuspend();
            AtlasSave.Notify("ready");
            return;
        }
        Sfx.Music();
        Show(Screen_.Intro);
    }

    public void Show(Screen_ next)
    {
        if (root != null) { root.gameObject.SetActive(false); Destroy(root.gameObject); }
        root = Art.Group(transform, next.ToString());
        if (next != Screen_.Level) TrainLesson = null;
        screen = next; time = 0; fade = 1; confirmReset = false; showThings = false; level = null;
        cam.fieldOfView = 38;
        cam.transform.position = new Vector3(0, 0, -16);
        cam.transform.rotation = Quaternion.identity;
        if (next == Screen_.Arcade) Arcade.Open();
        if (next == Screen_.Intro) BuildIntro();
        if (next == Screen_.Menu) BuildMenu();
        if (next == Screen_.Map) BuildMap();
        if (next == Screen_.Section) { Backdrop(); show = Models.Artifact(root, section, new Vector3(-5.2f, 0.4f, 0), Earned(section)); show.localScale = Vector3.one * 2.6f; }
        if (next == Screen_.Artifact) BuildCeremony();
        if (next == Screen_.Finale) BuildFinale();
    }

    public void Play(int s, int l)
    {
        if (s != 0 || l != 0) TrainLesson = null;
        section = s;
        Show(Screen_.Level);
        section = s;
        level = new LevelView(this, root, cam, s, l);
    }

    public void LevelWon(int s, int l, bool first)
    {
        PlayerPrefs.SetInt($"done{s}_{l}", 1);
        PlayerPrefs.Save();
        AtlasSave.Notify("complete", s, l);
        if (l == 2 && first) { section = s; Show(Screen_.Artifact); }
    }

    void Backdrop()
    {
        Art.Box(root, new Vector3(0, 0, 4), new Vector3(48, 28, 0.2f), Art.Deep);
        for (int i = 0; i < 60; i++)
            Art.Ball(root, new Vector3(i * 7.77f % 26 - 13, i * 4.31f % 15 - 7.5f, 3), 0.05f + i % 3 * 0.02f, Art.Paper);
    }

    // ---------- заставка ----------
    void BuildIntro()
    {
        Backdrop();
        book = Art.Group(root, "Book", new Vector3(0, -0.6f, 0));
        Art.Box(book, new Vector3(0, 0, 0.7f), new Vector3(6.4f, 8, 0.3f), new Color(0.35f, 0.13f, 0.12f));
        Art.Box(book, new Vector3(0, 0, 0.35f), new Vector3(6.1f, 7.7f, 0.4f), Art.Paper);
        for (int i = 0; i < 11; i++) Art.Box(book, new Vector3(0, 2.8f - i * 0.55f, 0.13f), new Vector3(5.2f, 0.04f, 0.02f), Art.Line);
        cover = Art.Group(book, "Cover", new Vector3(-3.2f, 0, 0));
        Art.Box(cover, new Vector3(3.2f, 0, 0), new Vector3(6.4f, 8, 0.18f), new Color(0.48f, 0.15f, 0.13f));
        Art.Box(cover, new Vector3(3.2f, 0, -0.11f), new Vector3(5.6f, 7.2f, 0.03f), Models.Gold);
        Art.Box(cover, new Vector3(3.2f, 0, -0.13f), new Vector3(5.4f, 7.0f, 0.03f), new Color(0.48f, 0.15f, 0.13f));
        coverText = Art.Label(cover, new Vector3(3.2f, 0.6f, -0.2f), "ФИЗИКА\n\nкнига, в которой\nможно ходить", 0.55f, Models.Gold);
        traveler = Art.Group(root, "Traveler", new Vector3(5.2f, -3.6f, -1.5f));
        var hero = Stickman.Create(traveler, Art.Marker);
        hero.Place(0, 0);
        traveler.localScale = Vector3.one * 1.8f;
    }

    void IntroUpdate()
    {
        float open = Mathf.SmoothStep(0, 1, (time - 1.6f) / 1.6f);
        cover.localRotation = Quaternion.Euler(0, open * 155, 0);
        coverText.gameObject.SetActive(open < 0.4f);
        if (time > 2.8f && time - Time.deltaTime <= 2.8f) Sfx.Tone(150, 900, 1.6f, 0.2f);
        if (time > 3f)
        {
            float k = Mathf.Clamp01((time - 3f) / 2.4f);
            var from = new Vector3(5.2f, -3.6f, -1.5f);
            var p = Vector3.Lerp(from, new Vector3(0, -0.6f, 0), k * k);
            p += new Vector3(Mathf.Sin(k * 12), Mathf.Cos(k * 12), 0) * 2.2f * k * (1 - k) * 2;
            traveler.localPosition = p;
            traveler.localScale = Vector3.one * 1.8f * (1 - k * k);
            traveler.localRotation = Quaternion.Euler(0, 0, k * 900);
            cam.transform.position = new Vector3(0, -0.6f * k, -16 + 7 * k * k * k);
            if (book.Find("Glyph0") == null)
                for (int i = 0; i < 24; i++)
                    Art.Label(Art.Group(book, "Glyph" + i), Vector3.zero, new[] { "F=ma", "v", "ρ", "s", "mgh", "p=mv", "g", "M" }[i % 8], 0.5f, Models.Gold);
            for (int i = 0; i < 24; i++)
            {
                var g = book.Find("Glyph" + i);
                float a = i * 0.9f + time * 2, r = (0.3f + i % 6 * 0.6f) * Mathf.Sin(Mathf.Clamp01(k * 1.3f) * Mathf.PI) * 1.4f;
                g.localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, -0.5f - i * 0.04f);
            }
        }
        if (time > 5.8f || (time > 0.3f && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))) Show(Screen_.Map);
    }

    // ---------- карта книги: сердце в центре и 8 дорог-тем ----------
    const int Stones = 12;
    static Vector3 Node(int i) { float a = (90 - i * 45) * Mathf.Deg2Rad; return new Vector3(Mathf.Cos(a) * 6.6f, Mathf.Sin(a) * 3.55f + 0.25f, 0); }
    static Vector3 Heart => new Vector3(0, 0.25f, 0);

    // Сколько пройдено в теме: уровни весят по 2, найденные звёзды и теория — по 1.
    public static float Fill(int s)
    {
        int n = 0;
        for (int l = 0; l < 3; l++) if (Done(s, l)) n += 2;
        for (int i = 0; i < 5; i++) n += PlayerPrefs.GetInt($"bonus{s}_{i}");
        n += Mathf.Min(1, PlayerPrefs.GetInt("learn" + s));
        return n / 12f;
    }
    static float BookFill() { float f = 0; for (int i = 0; i < 8; i++) f += Fill(i); return f / 8; }

    void BuildMap()
    {
        Backdrop();
        var heart = Art.Group(root, "Heart", Heart);
        Art.Ball(heart, Vector3.zero, 1.5f, Models.Gold);
        Art.Ball(heart, new Vector3(0, 0, -0.5f), 0.8f, new Color(1f, .95f, .7f));
        for (int k = 0; k < 10; k++) Art.Ball(heart, Vector3.zero, 0.16f, k % 2 == 0 ? Art.Red : Art.Paper).name = "Spark" + k;
        for (int i = 0; i < 8; i++)
        {
            var end = Node(i); var dir = (end - Heart).normalized;
            for (int k = 0; k < Stones; k++)
            {
                var p = Vector3.Lerp(Heart + dir * 1.15f, end - dir * 1.05f, k / (float)(Stones - 1));
                Art.Ball(root, p + new Vector3(0, 0, 0.3f), 0.26f, Art.Line);
                var lit = Art.Ball(root, p, 0.3f, Models.Gold); lit.name = $"Lit{i}_{k}"; lit.SetActive(false);
            }
            var a = Models.Artifact(root, i, end, Earned(i)); a.name = "Node" + i; a.localScale = Vector3.one * 0.8f;
        }
        Sfx.Tone(220, 660, .8f, .2f);
    }

    void MapUpdate()
    {
        var heart = root.Find("Heart");
        heart.localScale = Vector3.one * (1 + Mathf.Sin(Time.time * 3) * 0.06f);
        for (int k = 0; k < 10; k++)
        {
            float a = k * 0.63f + Time.time * 1.4f;
            heart.Find("Spark" + k).localPosition = new Vector3(Mathf.Cos(a) * 1.15f, Mathf.Sin(a) * 1.15f * .7f, Mathf.Sin(a) * .5f);
        }
        // дороги заполняются по очереди — столько камней, сколько пройдено в теме
        for (int i = 0; i < 8; i++)
        {
            int lit = Mathf.RoundToInt(Fill(i) * Stones), shown = Mathf.Clamp((int)((time - 0.4f - i * 0.12f) * 10), 0, lit);
            for (int k = 0; k < Stones; k++)
            {
                var s = root.Find($"Lit{i}_{k}");
                bool on = k < shown;
                if (on && !s.gameObject.activeSelf && k == shown - 1) Sfx.Tone(500 + k * 40, 900 + k * 40, .05f, .05f);
                s.gameObject.SetActive(on);
                s.localScale = Vector3.one * 0.3f * (on ? 1 + Mathf.Sin(Time.time * 4 - k * .5f) * .15f : 1);
            }
            root.Find("Node" + i).localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * .8f + i) * 30, 0);
        }
    }

    void MapGui(float w)
    {
        GUI.Label(new Rect(0, 6, w, 60), "КАРТА КНИГИ", Ui.Title);
        GUI.Label(new Rect(0, 60, w, 28), "На каждой дороге 12 огней. За три уровня ты получишь 6, за звёзды ещё 5, за теорию 1.", Ui.White);
        float k = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
        for (int i = 0; i < 8; i++)
        {
            var p = cam.WorldToScreenPoint(Node(i) + (i == 0 ? new Vector3(2.1f, 0.25f, 0) : new Vector3(0, -0.95f, 0)));
            var r = new Rect(p.x / k - 105, (Screen.height - p.y) / k, 210, 44);
            int levels = (Done(i, 0) ? 1 : 0) + (Done(i, 1) ? 1 : 0) + (Done(i, 2) ? 1 : 0);
            if (Ui.Btn(r, $"{Levels.All[i].name}\n<size=13>Уровни {levels}/3 · Огни {Mathf.RoundToInt(Fill(i) * Stones)}/{Stones}</size>", true, Earned(i))) { section = i; Show(Screen_.Section); return; }
        }
        var c = cam.WorldToScreenPoint(Heart);
        GUI.Label(new Rect(c.x / k - 100, (Screen.height - c.y) / k - 14, 200, 28), $"<size=22><b><color=#2b1a10>{Mathf.RoundToInt(BookFill() * 100)}%</color></b></size>", Ui.Center);
        if (Ui.Btn(new Rect(w - 340, 663, 320, 44), "В зал артефактов ▶", true, true)) Show(Screen_.Menu);
    }

    // ---------- зал артефактов ----------
    static Vector3 Slot(int i) => new Vector3(-7.2f + 4.8f * (i % 4), i < 4 ? 1.7f : -2.5f, 0);

    void BuildMenu()
    {
        Backdrop();
        for (int i = 0; i < Levels.All.Count; i++)
        {
            var p = Slot(i);
            Art.Box(root, p + new Vector3(0, -0.85f, 0.2f), new Vector3(2.1f, 0.22f, 1.2f), Earned(i) ? Models.Gold : Art.Line);
            Art.Box(root, p + new Vector3(0, -1.05f, 0.3f), new Vector3(1.6f, 0.22f, 1f), Art.Ink);
            Models.Artifact(root, i, p + new Vector3(0, 0.15f, 0), Earned(i)).name = "Slot" + i;
        }
    }

    // ---------- награда и финал ----------
    void BuildCeremony()
    {
        Backdrop();
        var rays = Art.Group(root, "Rays", new Vector3(0, 0.8f, 2));
        for (int i = 0; i < 16; i++)
        {
            float a = i * Mathf.PI / 8;
            var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
            Art.Bar(rays, d * 2.2f, d * (i % 2 == 0 ? 7f : 4.5f), 0.14f, Models.Gold);
        }
        var sparks = Art.Group(root, "Sparks", new Vector3(0, 0.8f, 0));
        for (int i = 0; i < 30; i++) Art.Ball(sparks, Vector3.zero, 0.1f, i % 3 == 0 ? Art.Red : Models.Gold);
        show = Models.Artifact(root, section, new Vector3(0, -7, 0), true);
        Sfx.Fanfare();
    }

    void BuildFinale()
    {
        Backdrop();
        for (int i = 0; i < 8; i++) Models.Artifact(root, i, Vector3.zero, true).name = "Orbit" + i;
        var h = Stickman.Create(root, Art.Marker);
        h.Place(0, -1);
        Models.Teacher(root, new Vector3(1.6f, -1, 0));
        Sfx.Fanfare();
    }

    void Update()
    {
        if (atlasPaused) return;
        time += Time.deltaTime;
        fade = Mathf.Max(0, fade - Time.deltaTime * 2.5f);
        if (screen == Screen_.Arcade) Arcade.Tick(Mathf.Min(Time.deltaTime, .05f));
        else if (screen == Screen_.Machine) Book.Tick(Mathf.Min(Time.deltaTime, .05f));
        else if (screen == Screen_.Intro) IntroUpdate();
        else if (screen == Screen_.Map) MapUpdate();
        else if (screen == Screen_.Menu)
            for (int i = 0; i < 8; i++) root.Find("Slot" + i).localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time * 0.8f + i) * 30, 0);
        else if (screen == Screen_.Section) show.localRotation = Quaternion.Euler(0, Mathf.Sin(Time.time) * 35, 0);
        else if (screen == Screen_.Artifact)
        {
            float k = Mathf.SmoothStep(0, 1, time / 2.2f);
            show.localPosition = new Vector3(0, Mathf.Lerp(-7, 0.8f, k) + Mathf.Sin(Time.time * 2) * 0.12f * k, -1);
            show.localScale = Vector3.one * (1 + 2 * k);
            show.localRotation = Quaternion.Euler(0, (1 - k) * 1080 + Mathf.Sin(Time.time) * 30 * k, 0);
            var rays = root.Find("Rays");
            rays.localRotation = Quaternion.Euler(0, 0, Time.time * 20);
            rays.localScale = Vector3.one * k;
            var sparks = root.Find("Sparks");
            for (int i = 0; i < sparks.childCount; i++)
            {
                float a = i * 0.7f + Time.time * (0.6f + i % 4 * 0.2f), r = k * (2.3f + i % 5 * 0.45f);
                sparks.GetChild(i).localPosition = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r * 0.75f, Mathf.Sin(a * 2));
            }
        }
        else if (screen == Screen_.Finale)
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4 + time * 0.4f;
                root.Find("Orbit" + i).localPosition = new Vector3(Mathf.Cos(a) * 6, Mathf.Sin(a) * 3.3f + 0.2f, Mathf.Sin(a));
            }
        else if (level != null) level.Update(Mathf.Min(Time.deltaTime, 0.05f));
    }

    void OnGUI()
    {
        if (atlasPaused || root == null) return;
        Ui.Begin(out float w);
        float mid = w / 2;
        if (screen == Screen_.Intro)
        {
            GUI.color = new Color(1, 1, 1, Mathf.Clamp01(time) * Mathf.Clamp01((3.4f - time) * 2));
            GUI.Label(new Rect(0, 12, w, 70), "МЕЖДУ СТРОК", Ui.Title);
            GUI.color = Color.white;
            GUI.Label(new Rect(0, 684, w, 30), "щелчок или пробел — пропустить", Ui.White);
        }
        else if (screen == Screen_.Menu) MenuGui(w);
        else if (screen == Screen_.Map) MapGui(w);
        else if (screen == Screen_.Section) SectionGui(w);
        else if (screen == Screen_.Quests) { if (Quests.Draw(w)) Show(Screen_.Menu); }
        else if (screen == Screen_.Machine) { if (Machine.Draw(w)) Show(Screen_.Menu); }
        else if (screen == Screen_.Arcade) Arcade.Draw(w, () => Show(Screen_.Menu));
        else if (screen == Screen_.Artifact && time > 2.2f)
        {
            var s = Levels.All[section];
            GUI.Label(new Rect(0, 24, w, 70), "АРТЕФАКТ ПОЛУЧЕН!", Ui.Title);
            Ui.Box(new Rect(mid - 340, 540, 680, 90), Ui.Dark, $"<size=28><b>{s.artifact}</b></size>\n{s.lore}");
            bool all = EarnedCount() == Levels.All.Count;
            if (Ui.Btn(new Rect(mid - 150, 646, 300, 52), all ? "Открыть финал" : "В зал артефактов", true, true)) Show(all ? Screen_.Finale : Screen_.Menu);
        }
        else if (screen == Screen_.Finale)
        {
            GUI.Label(new Rect(0, 20, w, 70), "КНИГА ВОССТАНОВЛЕНА", Ui.Title);
            Ui.Box(new Rect(mid - 360, 590, 720, 56), Ui.Dark, "Учитель: «Восемь из восьми. Теперь ты читаешь физику между строк».");
            if (Ui.Btn(new Rect(mid - 150, 656, 300, 48), "В зал артефактов")) Show(Screen_.Menu);
        }
        else if (level != null) level.OnGUI(w);

        if (fade > 0)
        {
            GUI.color = new Color(0.02f, 0.02f, 0.08f, fade);
            GUI.DrawTexture(new Rect(0, 0, w, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }

    void MenuGui(float w)
    {
        GUI.Label(new Rect(0, 8, w, 60), "ЗАЛ АРТЕФАКТОВ", Ui.Title);
        GUI.Label(new Rect(0, 68, w, 30), $"Собрано {EarnedCount()} из 8. Выбери тему — начинать лучше с первой.", Ui.White);
        float k = Mathf.Min(Screen.height / 720f, Screen.width / 1280f);
        for (int i = 0; i < Levels.All.Count; i++)
        {
            var p = cam.WorldToScreenPoint(Slot(i) + new Vector3(0, -1.2f, 0));
            var s = Levels.All[i];
            int done = (Done(i, 0) ? 1 : 0) + (Done(i, 1) ? 1 : 0) + (Done(i, 2) ? 1 : 0);
            var r = new Rect(p.x / k - 135, (Screen.height - p.y) / k, 270, 62);
            string mark = Earned(i) ? "★ " + s.artifact : $"{s.artifact} · {done}/3";
            if (Ui.Btn(r, $"{i + 1}. {s.name}\n<size=14>{mark}</size>", true, Earned(i))) { section = i; Show(Screen_.Section); }
        }
        string resetLabel = AtlasSave.Connected ? "Сбросить игру" : "Начать всё заново";
        if (confirmReset) resetLabel = AtlasSave.Connected ? "Стереть игру класса?" : "Точно стереть всё?";
        if (Ui.Btn(new Rect(16, 668, 250, 40), resetLabel))
        {
            if (!confirmReset) confirmReset = true;
            else { PlayerPrefs.DeleteAll(); Show(AtlasSave.Connected ? Screen_.Menu : Screen_.Intro); }
        }
        if (!AtlasSave.Connected && Ui.Btn(new Rect(w - 216, 668, 200, 40), "Заставка")) Show(Screen_.Intro);
        if (!AtlasSave.Connected && Ui.Btn(new Rect(16, 72, 200, 40), "Карта книги")) Show(Screen_.Map);
        if (Ui.Btn(new Rect(w - 256, 14, 240, 48), "Оживи задачу", true, true)) { Machine.Open(); Show(Screen_.Machine); return; }
        if (Ui.Btn(new Rect(16, 14, 240, 48), "Аркада", true, true)) { Show(Screen_.Arcade); return; }
        if (Ui.Btn(new Rect(w - 256, 68, 240, 40), "Побочные квесты")) { Quests.Close(); Show(Screen_.Quests); return; }
        var next = Progress.Next;
        string goal = next == null ? "всё открыто" : $"ещё {next.need - Progress.Stars} ★ — {next.name}";
        if (Ui.Btn(new Rect(w / 2 - 316, 665, 632, 46), $"★ {Progress.Stars}  ·  Мои открытия  ·  {goal}", true, true)) showThings = !showThings;
        if (showThings)
        {
            Ui.Box(new Rect(w / 2 - 370, 120, 740, 530), Ui.Card);
            GUI.Label(new Rect(w / 2 - 340, 134, 680, 56), "Звёзды дают за решённые задачи (с первой попытки — три) и за те, что висят в уровнях.", Ui.Center);
            for (int i = 0; i < Progress.All.Length; i++)
            {
                var u = Progress.All[i];
                bool has = Progress.Has(i);
                Ui.Box(new Rect(w / 2 - 340, 196 + i * 52, 680, 46), has ? Ui.Gold : Ui.Card, $"<size=16><b>{(has ? "✓ " : "★ " + u.need + "  ")}{u.name}</b> — {u.what}</size>");
            }
            if (Ui.Btn(new Rect(w / 2 - 80, 614, 160, 32), "Закрыть")) showThings = false;
        }
    }

    void SectionGui(float w)
    {
        var s = Levels.All[section];
        float x = w - 660;
        Ui.Box(new Rect(x, 60, 620, 600), Ui.Card);
        GUI.Label(new Rect(x + 30, 80, 560, 50), $"<size=34>{section + 1}. {s.name}</size>", Ui.Head);
        GUI.Label(new Rect(x + 30, 134, 560, 60), s.idea, Ui.Text);
        GUI.Label(new Rect(x + 30, 204, 560, 110), "<b>Запомни:</b>\n" + s.notebook, Ui.Text);
        GUI.Label(new Rect(x + 30, 336, 560, 60), $"<b>Артефакт «{s.artifact}»</b> {(Earned(section) ? "— уже твой" : "ждёт в конце большого уровня")}.\n<i>{s.lore}</i>", Ui.Text);
        for (int l = 0; l < 2; l++)
            if (Ui.Btn(new Rect(x + 30, 414 + l * 62, 560, 52), $"Задача {l + 1}: {s.train[l].title}{(Done(section, l) ? "  ✓" : "")}")) Play(section, l);
        bool open = Done(section, 0) && Done(section, 1);
        if (Ui.Btn(new Rect(x + 30, 544, 560, 70), open ? $"БОЛЬШОЙ УРОВЕНЬ — 3 этапа{(Earned(section) ? "  ★" : "")}" : "Большой уровень закрыт: реши обе задачи", open, open)) Play(section, 2);
        if (Ui.Btn(new Rect(16, 668, 230, 40), "← В зал артефактов")) Show(Screen_.Menu);
    }
}
