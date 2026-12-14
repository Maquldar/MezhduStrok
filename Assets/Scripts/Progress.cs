#if UNITY_WEBGL && !UNITY_EDITOR
using PlayerPrefs = AtlasSave;
#endif
using System.Collections.Generic;
using UnityEngine;

// Звёзды и то, что за них открывается. Звёзды считаются из сохранённых задач, отдельного счётчика нет.
public static class Progress
{
    public class Unlock
    {
        public int need;
        public string name, what;
    }

    public static readonly Unlock[] All =
    {
        U(3, "Кепка", "Обновка для человечка"),
        U(8, "Двойной прыжок", "Нажми пробел ещё раз в воздухе — достанешь высокие звёзды"),
        U(15, "Красный плащ", "Обновка для человечка"),
        U(24, "Скороходы", "Бегаешь в полтора раза быстрее"),
        U(36, "Очки учителя", "Обновка для человечка"),
        U(50, "Зонтик-планер", "Держи пробел в падении — опускаешься плавно"),
        U(70, "Золотой человечек", "Весь из золота"),
        U(100, "Корона", "Для того, кто читает физику между строк"),
    };
    static Unlock U(int need, string name, string what) => new Unlock { need = need, name = name, what = what };

    public const int Cap = 0, DoubleJump = 1, Cape = 2, Speed = 3, Glasses = 4, Glide = 5, Gold = 6, Crown = 7;

    static string SolveKey(int s, int i) => $"star{s}_{i}";
    static string BonusKey(int s, int i) => $"bonus{s}_{i}";

    public static int Stars
    {
        get
        {
            int n = Quests.Stars + PlayerPrefs.GetInt("extra");   // аркада и «Оживи задачу»
            for (int s = 0; s < 8; s++)
                for (int i = 0; i < 5; i++) n += PlayerPrefs.GetInt(SolveKey(s, i)) + PlayerPrefs.GetInt(BonusKey(s, i));
            return n;
        }
    }

    public static void AddExtra(int n) { PlayerPrefs.SetInt("extra", PlayerPrefs.GetInt("extra") + n); PlayerPrefs.Save(); }
    public static bool Has(int unlock) => Stars >= All[unlock].need;
    public static Unlock Next { get { int n = Stars; foreach (var u in All) if (u.need > n) return u; return null; } }

    // Возвращает, сколько новых звёзд получено. С первой попытки — 3, со второй — 2, дальше — 1.
    public static int Solve(int s, int i, int fails) => Set(SolveKey(s, i), Mathf.Max(1, 3 - fails));
    public static bool HasBonus(int s, int i) => PlayerPrefs.GetInt(BonusKey(s, i)) == 1;
    public static int Bonus(int s, int i) => Set(BonusKey(s, i), 1);

    static int Set(string key, int value)
    {
        int old = PlayerPrefs.GetInt(key);
        if (value <= old) return 0;
        PlayerPrefs.SetInt(key, value);
        PlayerPrefs.Save();
        return value - old;
    }

    public static Transform Star(Transform parent, Vector3 pos, float d)
    {
        var g = Art.Group(parent, "Star", pos);
        Art.Box(g, Vector3.zero, new Vector3(d, d, .12f), Art.Marker);
        Art.Box(g, Vector3.zero, new Vector3(d, d, .1f), Art.Marker).transform.localRotation = Quaternion.Euler(0, 0, 45);
        Art.Ball(g, new Vector3(0, 0, -.08f), d * .45f, Color.white);
        return g;
    }

    // Надевает всё открытое и даёт умения. Вызывать для героя.
    public static void Equip(Stickman hero)
    {
        var body = hero.transform;
        Transform Part(Vector3 at, Vector3 size, Color c, PrimitiveType type = PrimitiveType.Cube) => Art.Box(body, at, size, c, type).transform;
        hero.doubleJump = Has(DoubleJump);
        hero.speed = Has(Speed) ? 1.5f : 1;
        hero.glide = Has(Glide);
        if (Has(Gold))
            foreach (var r in body.GetComponentsInChildren<Renderer>())
                if (r.sharedMaterial == Art.Mat(Art.Ink)) r.sharedMaterial = Art.Mat(Models.Gold);
        if (Has(Crown))
            for (int i = -1; i <= 1; i++) Part(new Vector3(i * .12f, 1.19f, 0), new Vector3(.08f, .18f - Mathf.Abs(i) * .04f, .08f), Models.Gold);
        if (Has(Cap) && !Has(Crown))
        {
            Part(new Vector3(0, 1.12f, 0), new Vector3(.34f, .12f, .3f), Art.Red);
            Part(new Vector3(.2f, 1.08f, -.08f), new Vector3(.2f, .05f, .2f), Art.Red);
        }
        if (Has(Cape)) Part(new Vector3(-.14f, .5f, .14f), new Vector3(.4f, .55f, .04f), Art.Red).localRotation = Quaternion.Euler(0, 0, -16);
        if (Has(Glasses))
        {
            Part(new Vector3(-.07f, .97f, -.2f), new Vector3(.12f, .09f, .02f), Art.Deep);
            Part(new Vector3(.07f, .97f, -.2f), new Vector3(.12f, .09f, .02f), Art.Deep);
        }
        if (Has(Speed))
        {
            Art.Box(hero.legL, new Vector3(.03f, -.36f, -.02f), new Vector3(.2f, .09f, .16f), Art.Marker);
            Art.Box(hero.legR, new Vector3(.03f, -.36f, -.02f), new Vector3(.2f, .09f, .16f), Art.Marker);
        }
        if (hero.glide)
        {
            var u = Art.Group(body, "Umbrella", new Vector3(0, 1.25f, 0));
            Art.Box(u, new Vector3(0, .2f, 0), new Vector3(.05f, .45f, .05f), Art.Wood);
            Art.Box(u, new Vector3(0, .42f, 0), new Vector3(1.2f, .14f, .6f), Art.Water);
            u.gameObject.SetActive(false);
            hero.umbrella = u.gameObject;
        }
    }
}

// Конфетти и всплывающие надписи.
public class Fx : MonoBehaviour
{
    Vector3 speed;
    float life, gravity;

    static void Add(GameObject go, Vector3 speed, float life, float gravity)
    {
        var f = go.AddComponent<Fx>();
        f.speed = speed; f.life = life; f.gravity = gravity;
    }

    public static void Confetti(Transform parent, Vector3 at, int count)
    {
        var colors = new[] { Art.Red, Art.Marker, Art.Water, Art.Ink, Models.Gold };
        for (int i = 0; i < count; i++)
        {
            var go = Art.Box(parent, at, new Vector3(.16f, .09f, .04f), colors[i % colors.Length]);
            Add(go, new Vector3(Random.Range(-4f, 4f), Random.Range(2f, 8f), Random.Range(-1f, 0)), Random.Range(1f, 1.8f), 11);
        }
    }

    public static void Float(Transform parent, Vector3 at, string text, Color color)
    {
        var t = Art.Label(parent, at, text, .7f, color);
        Add(t.gameObject, new Vector3(0, 1.2f, 0), 1.4f, 0);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        speed.y -= gravity * dt;
        transform.localPosition += speed * dt;
        if (gravity > 0) transform.Rotate(300 * dt, 200 * dt, 250 * dt);
        if ((life -= dt) <= 0) Destroy(gameObject);
    }
}
