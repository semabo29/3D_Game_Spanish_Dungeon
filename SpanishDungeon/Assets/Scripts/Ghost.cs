using UnityEngine;
using System;
using System.Collections.Generic;

// Fantasma del récord (como el contrarreloj de los juegos de carreras): mientras juegas se graba
// el recorrido de Torrento y, si bates tu mejor tiempo, se guarda. La próxima vez que entres en
// el nivel, un alma en pena de la Santa Compaña repite tu mejor carrera a tu lado.
public class Ghost : MonoBehaviour
{
    private const float Step = 0.05f;        // una muestra cada 50 ms de juego
    private const int MaxSamples = 4000;     // 200 s: de sobra para cualquier nivel

    // ---------- Grabación ----------

    private static readonly List<Vector3> recording = new List<Vector3>();
    private static float nextSample;

    public static void ResetRecording()
    {
        recording.Clear();
        nextSample = 0f;
    }

    // Se llama cada frame con el tiempo del cronómetro del nivel
    public static void Record(float levelTime)
    {
        PlayerController p = PlayerController.Instance;
        if (p == null || recording.Count >= MaxSamples) return;
        while (levelTime >= nextSample && recording.Count < MaxSamples)
        {
            recording.Add(p.transform.position);
            nextSample += Step;
        }
    }

    private static string Key(int w, int l) => "SD_LV_" + w + "_" + l + "_ghost";

    public static void SaveRecording(int w, int l)
    {
        if (recording.Count < 4) return;
        byte[] data = new byte[recording.Count * 6];
        for (int i = 0; i < recording.Count; i++)
        {
            Vector3 v = recording[i];
            PutShort(data, i * 6, v.x); PutShort(data, i * 6 + 2, v.y); PutShort(data, i * 6 + 4, v.z);
        }
        PlayerPrefs.SetString(Key(w, l), Convert.ToBase64String(data));
        PlayerPrefs.Save();
    }

    private static void PutShort(byte[] d, int o, float f)
    {
        short s = (short)Mathf.Clamp(Mathf.RoundToInt(f * 100f), short.MinValue, short.MaxValue);
        d[o] = (byte)(s & 0xff); d[o + 1] = (byte)((s >> 8) & 0xff);
    }

    private static List<Vector3> Load(int w, int l)
    {
        string s = PlayerPrefs.GetString(Key(w, l), "");
        if (string.IsNullOrEmpty(s)) return null;
        try
        {
            byte[] d = Convert.FromBase64String(s);
            List<Vector3> pts = new List<Vector3>(d.Length / 6);
            for (int o = 0; o + 5 < d.Length; o += 6)
                pts.Add(new Vector3(GetShort(d, o), GetShort(d, o + 2), GetShort(d, o + 4)));
            return pts.Count >= 4 ? pts : null;
        }
        catch (FormatException) { return null; }
    }

    private static float GetShort(byte[] d, int o) => (short)(d[o] | (d[o + 1] << 8)) / 100f;

    // ---------- Reproducción ----------

    private List<Vector3> path;
    private Transform body;
    private Renderer rend;
    private MaterialPropertyBlock block;
    private float fade;
    private Vector3 lastDir = Vector3.forward;

    public static Ghost Spawn(int w, int l)
    {
        if (!Campaign.Active) return null;
        List<Vector3> pts = Load(w, l);
        if (pts == null) return null;
        GameObject go = new GameObject("FantasmaRecord");
        Ghost g = go.AddComponent<Ghost>();
        g.path = pts;
        g.Build();
        go.transform.position = pts[0];
        return g;
    }

    private void Build()
    {
        GameObject b = new GameObject("Alma");
        b.transform.SetParent(transform, false);
        b.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        b.layer = 2;
        b.AddComponent<MeshFilter>().sharedMesh = Model();
        rend = b.AddComponent<MeshRenderer>();
        rend.sharedMaterial = VoxelLib.UnlitAlpha;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        body = b.transform;
        block = new MaterialPropertyBlock();
        SetAlpha(0f);
    }

    private void SetAlpha(float a)
    {
        block.SetColor("_Color", new Color(0.75f, 0.9f, 1f, a));
        rend.SetPropertyBlock(block);
    }

    void Update()
    {
        LevelRunner lr = LevelRunner.Instance;
        if (lr == null || path == null) return;
        float t = lr.Elapsed / Step;
        int i = Mathf.Clamp(Mathf.FloorToInt(t), 0, path.Count - 1);
        int j = Mathf.Min(i + 1, path.Count - 1);
        Vector3 p = Vector3.Lerp(path[i], path[j], t - i);
        Vector3 d = path[j] - path[i]; d.y = 0f;
        if (d.sqrMagnitude > 0.0001f) lastDir = d.normalized;
        transform.position = p;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lastDir), Time.deltaTime * 12f);

        // Flota, se mece y se desvanece cuando acaba su carrera (o si Torrento la tiene encima)
        bool done = i >= path.Count - 1;
        float target = done ? 0f : 0.42f;
        PlayerController pc = PlayerController.Instance;
        if (pc != null && (pc.transform.position - p).sqrMagnitude < 0.25f) target *= 0.45f;
        fade = Mathf.MoveTowards(fade, target, Time.deltaTime * (done ? 1.5f : 2f));
        SetAlpha(fade);
        float tt = Time.time;
        body.localPosition = new Vector3(0f, -0.45f + Mathf.Sin(tt * 4f) * 0.06f, 0f);
        body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(tt * 3f) * 5f);
        if (done && fade <= 0f) Destroy(gameObject);
    }

    // Alma de la Santa Compaña: sábana blanca, capucha y vela encendida
    private static Mesh Model() => VoxelLib.Cached("fantasma_record", () =>
    {
        VoxelModel v = new VoxelModel { jitter = 0.04f };
        Color sheet = new Color(0.95f, 0.97f, 1f), shade = new Color(0.8f, 0.86f, 0.95f), eye = new Color(0.12f, 0.15f, 0.3f);
        Color wax = new Color(1f, 0.96f, 0.85f), flame = VoxelModel.Glow(new Color(1f, 0.75f, 0.25f));
        for (int y = 0; y < 13; y++)
        {
            float r = y < 9 ? 3.6f - y * 0.08f : 3.6f - (y - 8) * 0.75f;
            for (int x = -4; x <= 4; x++)
                for (int z = -4; z <= 4; z++)
                {
                    if (x * x + z * z > r * r) continue;
                    // Bajo de la sábana ondulado
                    if (y == 0 && (x + z) % 2 == 0) continue;
                    v.Set(x, y, z, (y < 3 && (x + z + y) % 3 == 0) ? shade : sheet);
                }
        }
        // Capucha: hueco oscuro de la cara con dos ojillos
        v.Box(-2, 7, 3, 2, 10, 3, new Color(0.25f, 0.3f, 0.45f));
        v.Set(-1, 9, 3, VoxelModel.Glow(new Color(0.7f, 0.9f, 1f))); v.Set(1, 9, 3, VoxelModel.Glow(new Color(0.7f, 0.9f, 1f)));
        v.Set(0, 7, 3, eye);
        // Brazo con la vela
        v.Box(3, 5, 1, 5, 6, 3, sheet);
        v.Box(5, 6, 3, 5, 9, 3, wax);
        v.Set(5, 10, 3, flame); v.Set(5, 11, 3, VoxelModel.Glow(new Color(1f, 0.95f, 0.6f)));
        return v.ToMesh(0.06f);
    });
}
