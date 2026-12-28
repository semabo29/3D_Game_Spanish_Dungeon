using UnityEngine;
using System.Collections.Generic;

// Efectos de tebeo sin física: estrella de impacto al pegar, chispitas al coger cosas,
// estrellitas dando vueltas sobre la cabeza al recibir un golpe y destellos de las monedas.
// Usan tiempo sin escalar para que se vean también durante el "hitstop".
public static class FxKit
{
    private static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();

    private static Mesh Cached(string key, System.Func<Mesh> build)
    {
        if (!meshes.TryGetValue(key, out Mesh m) || m == null) { m = build(); meshes[key] = m; }
        return m;
    }

    // Estrella de cómic de 8 puntas (plana, en el plano XY)
    private static Mesh BurstMesh(Color c) => Cached("burst" + ColorUtility.ToHtmlStringRGB(c), () => Star(8, 0.34f, 0.16f, c, Color.Lerp(c, Color.white, 0.8f)));

    // Estrella plana de puntas alternas (largas y cortas), más clara en el centro y visible por las dos caras
    private static Mesh Star(int points, float outer, float inner, Color rim, Color core, bool even = false)
    {
        int n = points * 2;
        Vector3[] v = new Vector3[n + 1];
        Color[] col = new Color[n + 1];
        Vector3[] nor = new Vector3[n + 1];
        int[] t = new int[n * 6];
        col[n] = VoxelModel.Glow(core);
        nor[n] = Vector3.back;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI * i / points + Mathf.PI * 0.5f;
            float r = i % 2 == 1 ? inner : even || i % 4 == 0 ? outer : outer * 0.72f;
            v[i] = new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            col[i] = VoxelModel.Glow(rim);
            nor[i] = Vector3.back;
            int k = (i + 1) % n, o = i * 6;
            t[o] = n; t[o + 1] = i; t[o + 2] = k;
            t[o + 3] = n; t[o + 4] = k; t[o + 5] = i;
        }
        Mesh m = new Mesh { name = "Estrella", vertices = v, colors = col, normals = nor, triangles = t };
        m.RecalculateBounds();
        return m;
    }

    // Destello de 4 puntas
    private static Mesh TwinkleMesh(Color c) => Cached("twinkle" + ColorUtility.ToHtmlStringRGB(c), () => Star(4, 0.12f, 0.03f, c, Color.white, true));

    // Estrellita amarilla de mareo (5 puntas)
    private static Mesh DizzyMesh() => Cached("dizzy", () => Star(5, 0.12f, 0.052f, new Color(1f, 0.8f, 0.15f), new Color(1f, 0.95f, 0.6f), true));

    private static FxBit Spawn(Mesh m, Vector3 pos, float life)
    {
        GameObject go = VoxelLib.Spawn("Fx", m, null, pos, Quaternion.identity, false);
        go.layer = 2;
        FxBit b = go.AddComponent<FxBit>();
        b.life = life;
        return b;
    }

    // ¡POW! Estrella que revienta y chispas que salen disparadas
    public static void Impact(Vector3 pos, Color color, float size = 1f)
    {
        pos += Vector3.up * 0.5f;
        FxBit star = Spawn(BurstMesh(color), pos, 0.22f);
        star.billboard = true;
        star.size = 1.1f * size;
        star.pop = true;
        star.spinZ = Random.Range(-200f, 200f);
        int n = GameSettings.AmbientEffects ? 6 : 3;
        for (int i = 0; i < n; i++)
        {
            float a = (i + Random.value * 0.5f) / n * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.7f + 0.3f, Mathf.Sin(a) * 0.6f);
            FxBit s = Spawn(TwinkleMesh(Color.Lerp(color, Color.white, 0.4f)), pos, Random.Range(0.25f, 0.4f));
            s.billboard = true;
            s.size = 0.7f * size;
            s.velocity = dir.normalized * Random.Range(3f, 5f) * size;
            s.drag = 6f;
        }
    }

    // Chispitas que suben titilando (coger monedas, jamón, premios)
    public static void Sparkle(Vector3 pos, Color color, int count = 5, float radius = 0.3f)
    {
        if (!GameSettings.AmbientEffects) count = Mathf.Min(count, 2);
        for (int i = 0; i < count; i++)
        {
            Vector3 off = Random.insideUnitSphere * radius;
            FxBit s = Spawn(TwinkleMesh(color), pos + off, Random.Range(0.35f, 0.6f));
            s.billboard = true;
            s.size = Random.Range(0.6f, 1.1f);
            s.velocity = Vector3.up * Random.Range(0.6f, 1.4f) + off * 2f;
            s.drag = 3f;
            s.pop = true;
            s.delay = i * 0.04f;
        }
    }

    // "!" cuando un enemigo te ve, "?" cuando te pierde
    private static Mesh AlertMesh(bool seen) => Cached(seen ? "alerta" : "duda", () =>
    {
        Mesh esculpida = Escultura.Malla(seen ? "alerta" : "duda");
        if (esculpida != null) return esculpida;
        VoxelModel v = new VoxelModel { jitter = 0f };
        if (seen)
        {
            Color r = VoxelModel.Glow(new Color(1f, 0.22f, 0.18f));
            v.Box(-1, 3, 0, 1, 9, 0, r);
            v.Box(-1, 0, 0, 1, 1, 0, r);
        }
        else
        {
            Color y = VoxelModel.Glow(new Color(1f, 0.85f, 0.3f));
            v.Box(-2, 8, 0, 2, 9, 0, y); v.Box(2, 5, 0, 3, 8, 0, y); v.Box(-3, 7, 0, -2, 8, 0, y);
            v.Box(0, 4, 0, 1, 5, 0, y); v.Box(-1, 3, 0, 0, 3, 0, y);
            v.Box(-1, 0, 0, 0, 1, 0, y);
        }
        return v.ToMesh(0.045f, true);
    });

    public static void Alert(Transform target, bool seen)
    {
        if (target == null) return;
        FxBit b = Spawn(AlertMesh(seen), target.position + Vector3.up * 1.5f, seen ? 0.7f : 0.9f);
        b.billboard = true;
        b.pop = !seen;
        b.follow = target;
        b.followOffset = Vector3.up * 1.5f;
        b.bounce = seen;
        b.size = 1.1f;
        b.velocity = seen ? Vector3.zero : Vector3.up * 0.3f;
    }

    // Estrellitas dando vueltas sobre la cabeza
    public static void Dizzy(Transform target, float height, float duration = 1.2f)
    {
        if (target == null) return;
        GameObject root = new GameObject("Mareo");
        root.transform.SetParent(target, false);
        root.transform.localPosition = Vector3.up * height;
        DizzyRing ring = root.AddComponent<DizzyRing>();
        ring.life = duration;
        for (int i = 0; i < 3; i++)
        {
            GameObject s = VoxelLib.Spawn("Estrellita", DizzyMesh(), root.transform, Vector3.zero, Quaternion.identity, false);
            float a = i * Mathf.PI * 2f / 3f;
            s.transform.localPosition = new Vector3(Mathf.Cos(a) * 0.32f, 0f, Mathf.Sin(a) * 0.32f);
            s.layer = 2;
        }
    }
}

// Partícula de efectos: se mueve, frena, gira de cara a la cámara y se encoge al final
public class FxBit : MonoBehaviour
{
    public float life = 0.4f;
    public float size = 1f;
    public float drag;
    public float spinZ;
    public float delay;
    public bool billboard;
    public bool pop;             // crece de golpe al nacer
    public Vector3 velocity;
    public Transform follow;     // va pegada a alguien
    public Vector3 followOffset;
    public bool bounce;          // aparece con un botecito y se queda

    private float t;
    private float roll;
    private Renderer rend;

    void Start()
    {
        rend = GetComponent<Renderer>();
        roll = Random.Range(0f, 45f);
        transform.localScale = Vector3.zero;
        if (delay > 0f && rend != null) rend.enabled = false;
    }

    void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        if (delay > 0f)
        {
            delay -= dt;
            if (delay > 0f) return;
            if (rend != null) rend.enabled = true;
        }
        t += dt;
        float k = t / life;
        if (k >= 1f) { Destroy(gameObject); return; }

        if (follow != null) { followOffset += velocity * dt; transform.position = follow.position + followOffset; }
        else transform.position += velocity * dt;
        velocity *= Mathf.Exp(-drag * dt);
        roll += spinZ * dt;

        float s = bounce ? (k < 0.2f ? Mathf.Sin(k / 0.2f * Mathf.PI * 0.75f) * 1.35f : k < 0.8f ? 1f : 1f - (k - 0.8f) / 0.2f) :
                  pop ? (k < 0.25f ? Mathf.Lerp(0.2f, 1.25f, k / 0.25f) : Mathf.Lerp(1.25f, 0f, (k - 0.25f) / 0.75f))
                      : (k < 0.7f ? 1f : 1f - (k - 0.7f) / 0.3f);
        transform.localScale = Vector3.one * size * Mathf.Max(0f, s);

        Camera cam = Camera.main;
        if (billboard && cam != null)
            transform.rotation = Quaternion.LookRotation(cam.transform.forward, cam.transform.up) * Quaternion.Euler(0f, 0f, roll);
    }
}

// Corona de estrellitas que gira y se va
public class DizzyRing : MonoBehaviour
{
    public float life = 1.2f;
    private float t;

    void Update()
    {
        t += Time.deltaTime;
        transform.Rotate(0f, 300f * Time.deltaTime, 0f, Space.World);
        float k = t / life;
        transform.localScale = Vector3.one * (k < 0.15f ? k / 0.15f : k > 0.8f ? (1f - k) / 0.2f : 1f);
        if (k >= 1f) Destroy(gameObject);
        foreach (Transform c in transform) c.rotation = Camera.main != null ? Camera.main.transform.rotation : c.rotation;
    }
}
