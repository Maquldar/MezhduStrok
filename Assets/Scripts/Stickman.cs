using System.Collections.Generic;
using UnityEngine;

// Человечек и его простая физика ходьбы: прямоугольные опоры, без Rigidbody.
public class Stickman : MonoBehaviour
{
    public const float Speed = 3.6f, Jump = 6.5f, Gravity = 20f, HalfW = 0.2f, Height = 1.1f;
    public Vector2 pos;
    public float vy;
    public bool grounded;
    public float maxX = 18;
    public Transform legL, legR;
    public bool doubleJump, glide;            // открываются за звёзды
    public float speed = 1;
    public GameObject umbrella;
    bool airJump;
    Transform body;
    float walk;

    public static Stickman Create(Transform parent, Color ink)
    {
        var root = new GameObject("Stickman");
        root.transform.SetParent(parent, false);
        var s = root.AddComponent<Stickman>();
        s.body = root.transform;
        Art.Box(s.body, new Vector3(0, 0.93f, 0), Vector3.one * 0.36f, ink, PrimitiveType.Sphere);
        Art.Box(s.body, new Vector3(0, 0.57f, 0), new Vector3(0.14f, 0.45f, 0.14f), ink);
        Art.Box(s.body, new Vector3(0, 0.75f, -0.02f), new Vector3(0.34f, 0.1f, 0.22f), Art.Red);
        Art.Box(s.body, new Vector3(-0.18f, 0.68f, -0.05f), new Vector3(0.28f, 0.08f, 0.1f), Art.Red);
        Art.Box(s.body, new Vector3(0, 0.6f, 0), new Vector3(0.55f, 0.08f, 0.08f), ink);
        Art.Ball(s.body, new Vector3(-0.07f, 0.97f, -0.17f), 0.06f, Color.white);
        Art.Ball(s.body, new Vector3(0.07f, 0.97f, -0.17f), 0.06f, Color.white);
        s.legL = Leg(s.body, ink);
        s.legR = Leg(s.body, ink);
        return s;
    }

    static Transform Leg(Transform parent, Color ink)
    {
        var hip = new GameObject("Leg").transform;
        hip.SetParent(parent, false);
        hip.localPosition = new Vector3(0, 0.36f, 0);
        Art.Box(hip, new Vector3(0, -0.18f, 0), new Vector3(0.1f, 0.38f, 0.1f), ink);
        return hip;
    }

    public void Place(float x, float y)
    {
        pos = new Vector2(x, y); vy = 0; grounded = true; Sync(0);
    }

    // Возвращает опору, на которой стоит человечек, или -1.
    public int Move(float input, bool jump, List<Rect> solids, float dt, bool hold = false)
    {
        if (jump && grounded) { vy = Jump; airJump = true; }
        else if (jump && doubleJump && airJump) { vy = Jump; airJump = false; }
        float nx = Mathf.Clamp(pos.x + input * Speed * speed * dt, HalfW, maxX - HalfW);
        foreach (var r in solids)
            if (pos.y < r.yMax - 0.01f && pos.y + Height > r.yMin && nx + HalfW > r.xMin && nx - HalfW < r.xMax)
                nx = pos.x < r.center.x ? Mathf.Min(nx, r.xMin - HalfW) : Mathf.Max(nx, r.xMax + HalfW);
        pos.x = nx;

        vy -= Gravity * dt;
        bool gliding = glide && hold && !grounded && vy < 0;
        if (gliding) vy = Mathf.Max(vy, -1.5f);
        if (umbrella != null) umbrella.SetActive(gliding);
        float ny = pos.y + vy * dt;
        int standing = -1;
        for (int i = 0; i < solids.Count; i++)
        {
            var r = solids[i];
            bool over = pos.x + HalfW > r.xMin && pos.x - HalfW < r.xMax;
            if (over && vy <= 0 && pos.y >= r.yMax - 0.01f && ny <= r.yMax) { ny = r.yMax; vy = 0; standing = i; }
        }
        grounded = standing >= 0;
        pos.y = ny;
        Sync(grounded ? input : 0);
        return standing;
    }

    void Sync(float input)
    {
        walk = input == 0 ? 0 : walk + Time.deltaTime * 12;
        float swing = Mathf.Sin(walk) * 35;
        legL.localRotation = Quaternion.Euler(0, 0, 12 + swing);
        legR.localRotation = Quaternion.Euler(0, 0, -12 - swing);
        body.localPosition = new Vector3(pos.x, pos.y, 0);
    }
}
