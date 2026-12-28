using UnityEngine;
using System.Collections.Generic;

// Fondo vivo del menú principal: una plaza de pueblo voxel flotando en el cielo, con fuente,
// casas, molino, caseta de feria, guirnaldas, palomas y confeti. La cámara gira despacio a su
// alrededor y cada vez que entras es de día, al atardecer o de noche.
public class MenuDiorama : MonoBehaviour
{
    public enum Mood { Day, Sunset, Night }

    private const float V = 0.25f;     // tamaño del vóxel de la isla
    private const int R = 28;          // radio de la isla en vóxeles (7 unidades)
    private const int Depth = 16;      // profundidad de la isla

    private Camera cam;
    private Light sun;
    private Transform world;
    private Transform sky;
    private Mood mood;
    private float angle;
    private Transform sails;
    private readonly List<Pigeon> pigeons = new List<Pigeon>();
    private readonly List<Transform> clouds = new List<Transform>();
    private readonly List<Light> nightLights = new List<Light>();
    private readonly List<Transform> garlands = new List<Transform>();

    private class Pigeon
    {
        public Transform t;
        public Vector3 target;
        public float wait;
        public float flying;     // >0: volando
        public Vector3 home;
        public float peck;
    }

    public static MenuDiorama Create()
    {
        GameObject go = new GameObject("MenuDiorama");
        return go.AddComponent<MenuDiorama>();
    }

    void Start()
    {
        cam = Camera.main;
        if (cam == null) { enabled = false; return; }

        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { sun = l; break; }
        if (sun == null)
        {
            GameObject lg = new GameObject("Sol");
            sun = lg.AddComponent<Light>();
            sun.type = LightType.Directional;
        }

        float r = Random.value;
        mood = r < 0.45f ? Mood.Day : r < 0.75f ? Mood.Sunset : Mood.Night;

        world = new GameObject("Plaza").transform;
        world.SetParent(transform, false);

        SetupCamera();
        BuildSky();
        BuildIsland();
        BuildFountain();
        BuildBuildings();
        BuildLampsAndGarlands();
        BuildProps();
        BuildPigeons();
        BuildParticles();
        angle = Random.Range(0f, 360f);
        UpdateCamera(0f);
    }

    // ---------- Cámara, cielo y luz ----------

    private void SetupCamera()
    {
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.orthographic = false;
        cam.fieldOfView = 38f;
        cam.nearClipPlane = 0.3f;
        cam.farClipPlane = 600f;

        Color light, ambient;
        float intensity, pitch;
        switch (mood)
        {
            case Mood.Sunset:
                light = new Color(1f, 0.72f, 0.5f); intensity = 1.05f; ambient = new Color(0.55f, 0.42f, 0.42f); pitch = 22f; break;
            case Mood.Night:
                light = new Color(0.55f, 0.6f, 1f); intensity = 0.42f; ambient = new Color(0.22f, 0.22f, 0.36f); pitch = 55f; break;
            default:
                light = new Color(1f, 0.96f, 0.86f); intensity = 1.15f; ambient = new Color(0.56f, 0.58f, 0.66f); pitch = 48f; break;
        }
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = ambient;
        RenderSettings.fog = false;
        sun.color = light;
        sun.intensity = intensity;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = mood == Mood.Night ? 0.5f : 0.75f;
        sun.transform.rotation = Quaternion.Euler(pitch, -35f, 0f);
        PostFx.SetVolume(new Vector3(-8f, -0.5f, -8f), new Vector3(8f, 5f, 8f));
        PostFx.SetMood(mood == Mood.Sunset ? 0.035f : 0.022f, 0.95f,
            mood == Mood.Night ? new Color(0.9f, 0.95f, 1.12f) : new Color(0.95f, 0.98f, 1.06f),
            mood == Mood.Sunset ? new Color(1.05f, 1f, 0.94f) : new Color(1.02f, 1f, 0.97f), mood == Mood.Day ? 0.86f : 1.05f);
    }

    private void BuildSky()
    {
        Color top, horizon, low;
        switch (mood)
        {
            case Mood.Sunset: top = Hex("#5B3A8E"); horizon = Hex("#FF9A5C"); low = Hex("#FFD59A"); break;
            case Mood.Night: top = Hex("#070726"); horizon = Hex("#2A1C5A"); low = Hex("#4A2A6A"); break;
            default: top = Hex("#3C8FE8"); horizon = Hex("#9FD8FF"); low = Hex("#E4F6FF"); break;
        }
        cam.backgroundColor = horizon;

        sky = new GameObject("Cielo").transform;
        sky.SetParent(cam.transform, false);

        // Degradado a pantalla completa, muy lejos
        Mesh m = new Mesh { name = "MenuSky" };
        const float W = 500f, H = 260f;
        m.vertices = new[]
        {
            new Vector3(-W, H, 0), new Vector3(W, H, 0),
            new Vector3(-W, 0f, 0), new Vector3(W, 0f, 0),
            new Vector3(-W, -H, 0), new Vector3(W, -H, 0),
        };
        m.colors = new[] { top, top, horizon, horizon, low, low };
        m.triangles = new[] { 0, 1, 2, 2, 1, 3, 2, 3, 4, 4, 3, 5 };
        m.RecalculateBounds();
        GameObject g = new GameObject("Degradado");
        g.transform.SetParent(sky, false);
        g.transform.localPosition = new Vector3(0f, 0f, 520f);
        g.AddComponent<MeshFilter>().sharedMesh = m;
        MeshRenderer mr = g.AddComponent<MeshRenderer>();
        mr.sharedMaterial = VoxelLib.Sky;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;

        // Sol con gafas, sol de atardecer o luna
        Mesh orb = mood == Mood.Night ? VoxelModels.Moon() : VoxelModels.Sun(mood == Mood.Day);
        GameObject o = VoxelLib.SpawnLocal("Astro", orb, sky, new Vector3(mood == Mood.Sunset ? -95f : 120f, mood == Mood.Sunset ? 18f : 95f, 480f));
        o.transform.localScale = Vector3.one * 30f;

        // Estrellas
        if (mood == Mood.Night)
        {
            for (int i = 0; i < 90; i++)
            {
                GameObject s = new GameObject("Estrella");
                s.transform.SetParent(sky, false);
                s.transform.localPosition = new Vector3(Random.Range(-300f, 300f), Random.Range(-20f, 220f), 500f);
                s.transform.localScale = Vector3.one * Random.Range(0.8f, 2.2f);
                s.AddComponent<MeshFilter>().sharedMesh = VoxelLib.Quad;
                MeshRenderer sr = s.AddComponent<MeshRenderer>();
                sr.sharedMaterial = VoxelLib.UnlitAlpha;
                sr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                MaterialPropertyBlock b = new MaterialPropertyBlock();
                b.SetColor("_Color", new Color(1f, 1f, Random.Range(0.75f, 1f), Random.Range(0.5f, 1f)));
                sr.SetPropertyBlock(b);
                s.AddComponent<Twinkle>();
            }
        }

        // Nubes que cruzan despacio
        int nClouds = mood == Mood.Night ? 4 : 9;
        for (int i = 0; i < nClouds; i++)
        {
            GameObject c = VoxelLib.SpawnLocal("Nube", VoxelModels.Cloud(i % 5), sky, new Vector3(Random.Range(-260f, 260f), Random.Range(10f, 120f), Random.Range(380f, 450f)));
            c.transform.localScale = Vector3.one * Random.Range(10f, 18f);
            if (mood != Mood.Day)
            {
                MeshRenderer cr = c.GetComponent<MeshRenderer>();
                MaterialPropertyBlock b = new MaterialPropertyBlock();
                b.SetColor("_Color", mood == Mood.Night ? new Color(0.35f, 0.35f, 0.55f) : new Color(1f, 0.75f, 0.7f));
                cr.SetPropertyBlock(b);
            }
            clouds.Add(c.transform);
        }
    }

    // ---------- La isla ----------

    private void BuildIsland()
    {
        // Isla esculpida: el suelo de la plaza queda a y = 0
        Mesh esculpida = Escultura.Malla("menu_isla");
        if (esculpida != null)
        {
            VoxelLib.Spawn("Isla", esculpida, world, Vector3.zero, Quaternion.identity, true);
            return;
        }
        VoxelModel v = new VoxelModel();
        System.Random rng = new System.Random(7);
        Color[] cobble = { Hex("#B9B2A6"), Hex("#A9A196"), Hex("#C7C0B4"), Hex("#9E968A") };
        Color[] grass = { Hex("#7DB54A"), Hex("#6FA542"), Hex("#88C255") };
        Color terracotta = Hex("#C8643C"), terracotta2 = Hex("#B5552F");
        Color path = Hex("#D8CDB8");
        Color[] dirt = { Hex("#8A5A3A"), Hex("#7A4E32") };
        Color[] rock = { Hex("#6E6A66"), Hex("#5E5A57"), Hex("#7C7772") };

        for (int x = -R; x <= R; x++)
        {
            for (int z = -R; z <= R; z++)
            {
                float d = Mathf.Sqrt(x * x + z * z);
                // Borde irregular
                float edge = R - (float)(Mathf.PerlinNoise(x * 0.18f + 3f, z * 0.18f + 7f) * 2.5f);
                if (d > edge) continue;

                Color top;
                if (d > edge - 3.2f) top = grass[rng.Next(grass.Length)];
                else if (d < 9.5f && d > 7.5f) top = ((x + z) & 1) == 0 ? terracotta : terracotta2;
                else if (Mathf.Abs(x) <= 1 || Mathf.Abs(z) <= 1) top = path;
                else top = cobble[((x * 7 + z * 13) & 3 ^ rng.Next(2))];
                v.Set(x, Depth, z, top);

                // Matojos en la hierba
                if (d > edge - 3f && rng.Next(9) == 0) v.Set(x, Depth + 1, z, grass[rng.Next(grass.Length)]);

                // Panza de la isla: solo la cáscara, que lo de dentro no se ve
                for (int y = Depth - 1; y >= 0; y--)
                {
                    float k = y / (float)Depth;
                    float ry = edge * Mathf.Pow(k, 0.65f) + (float)(Mathf.PerlinNoise(x * 0.3f, y * 0.4f + z * 0.3f) * 1.6f) - 0.8f;
                    if (d > ry) break;
                    if (d < ry - 2.2f && y < Depth - 2) continue;
                    Color c = y >= Depth - 2 ? dirt[rng.Next(dirt.Length)] : rock[rng.Next(rock.Length)];
                    v.Set(x, y, z, c);
                }
            }
        }
        // Algunas raíces colgando
        for (int i = 0; i < 14; i++)
        {
            float a = (float)rng.NextDouble() * Mathf.PI * 2f;
            int rx = Mathf.RoundToInt(Mathf.Cos(a) * (R - 6)), rz = Mathf.RoundToInt(Mathf.Sin(a) * (R - 6));
            int len = 2 + rng.Next(4);
            for (int y = 0; y < len; y++) v.Set(rx, Depth - 3 - y - Mathf.RoundToInt((R - 6) * 0.25f), rz, Hex("#5C3B22"));
        }

        Mesh mesh = v.ToMesh(V);
        GameObject island = VoxelLib.Spawn("Isla", mesh, world, Vector3.zero, Quaternion.identity, true);
        // El techo de la capa superior queda a y = 0
        island.transform.localPosition = new Vector3(0f, -(Depth + 1) * V, 0f);
    }

    private void BuildFountain()
    {
        VoxelModel v = new VoxelModel();
        Color stone = Hex("#E3DCCF"), stoneDark = Hex("#C9C0B0"), water = Hex("#4FB8F0"), waterLight = Hex("#8FD8FF");
        const float S = 0.125f;
        v.CylinderY(0, 0, 0, 11.5f, 4, stoneDark);
        v.CylinderY(0, 4, 0, 11.5f, 1, stone);
        v.CylinderY(0, 1, 0, 10f, 4, water);   // agua del pilón (rellena el hueco)
        for (int x = -10; x <= 10; x++)
            for (int z = -10; z <= 10; z++)
                if (x * x + z * z <= 90) { v.Set(x, 4, z, (x + z) % 3 == 0 ? waterLight : water); v.Clear(x, 5, z); }
        v.CylinderY(0, 5, 0, 2.2f, 8, stone);
        v.CylinderY(0, 13, 0, 5.2f, 1, stoneDark);
        v.CylinderY(0, 14, 0, 5.2f, 1, stone);
        for (int x = -4; x <= 4; x++)
            for (int z = -4; z <= 4; z++)
                if (x * x + z * z <= 16) v.Set(x, 14, z, water);
        v.CylinderY(0, 15, 0, 1.2f, 3, stone);
        v.Set(0, 18, 0, VoxelModel.Glow(waterLight));
        Mesh m = VoxelLib.Cached("menu_fuente", () => v.ToMesh(S));
        VoxelLib.Spawn("Fuente", m, world, Vector3.zero, Quaternion.identity, true);

        // Chorro de agua con partículas
        GameObject jet = new GameObject("Chorro");
        jet.transform.SetParent(world, false);
        jet.transform.localPosition = new Vector3(0f, 18.5f * S, 0f);
        ParticleSystem ps = jet.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.6f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.09f);
        main.gravityModifier = 0.55f;
        main.maxParticles = 200;
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.75f, 0.92f, 1f, 0.9f), new Color(0.45f, 0.78f, 1f, 0.9f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var em = ps.emission;
        em.rateOverTime = 70f;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 22f;
        shape.radius = 0.02f;
        jet.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
        ParticleSystemRenderer pr = jet.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = VoxelLib.Particula;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    // ---------- Edificios y árboles ----------

    private void BuildBuildings()
    {
        bool night = mood == Mood.Night;
        // Casas encaladas al fondo, mirando a la fuente
        float[] houseAngles = { 150f, 185f, 220f, 255f };
        for (int i = 0; i < houseAngles.Length; i++)
        {
            Mesh house = VoxelModels.House(i % 4, night);
            GameObject front = Ring(house, houseAngles[i], 6.0f, 2.2f + (i % 2) * 0.35f);
            // Las casas esculpidas solo tienen fachada: otra media vuelta por detrás, que la cámara las rodea
            if (!Escultura.Existe("house0")) continue;
            GameObject back = VoxelLib.Spawn("Trasera", house, front.transform, front.transform.position, front.transform.rotation, true);
            back.transform.localScale = new Vector3(0.985f, 0.985f, 0.985f);
            back.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            back.transform.localPosition = new Vector3(0f, 0f, house.bounds.center.z * 2f + 0.16f);
        }

        // Molino manchego con aspas que giran
        GameObject mill = Ring(VoxelModels.WindmillBody(), 310f, 5.5f, 3.6f);
        Mesh sailMesh = VoxelModels.WindmillSails();
        float millScale = mill.transform.localScale.x;
        GameObject s = VoxelLib.Spawn("Aspas", sailMesh, mill.transform, mill.transform.position, mill.transform.rotation, true);
        s.transform.localScale = Vector3.one;
        Bounds mb = mill.GetComponent<MeshFilter>().sharedMesh.bounds;
        s.transform.localPosition = new Vector3(0f, mb.size.y * 0.78f, -mb.extents.z - 0.15f / millScale);
        sails = s.transform;

        // Caseta de feria y árboles
        Ring(VoxelModels.Caseta(Random.Range(0, 3)), 55f, 5.3f, 2.4f);
        Ring(VoxelModels.Palm(0), 18f, 5.9f, 3.6f);
        Ring(VoxelModels.Palm(1), 100f, 5.8f, 3.2f);
        Ring(VoxelModels.OliveTree(0), 280f, 6.0f, 2.2f);
        Ring(VoxelModels.OliveTree(1), 345f, 6.1f, 2.0f);
        Ring(VoxelModels.OliveTree(0), 125f, 6.2f, 1.8f);
    }

    // Coloca algo en el anillo exterior mirando al centro y lo escala a una altura dada
    private GameObject Ring(Mesh mesh, float deg, float radius, float height)
    {
        float a = deg * Mathf.Deg2Rad;
        Vector3 p = new Vector3(Mathf.Sin(a) * radius, 0f, Mathf.Cos(a) * radius);
        return Prop(mesh, p, height, deg);
    }

    private GameObject Prop(Mesh mesh, Vector3 pos, float height, float yawDeg)
    {
        GameObject go = VoxelLib.Spawn(mesh.name, mesh, world, pos, Quaternion.Euler(0f, yawDeg, 0f), true);
        float h = Mathf.Max(0.01f, mesh.bounds.size.y);
        go.transform.localScale = Vector3.one * (height / h);
        return go;
    }

    // ---------- Farolas y guirnaldas ----------

    private void BuildLampsAndGarlands()
    {
        bool night = mood == Mood.Night;
        Mesh lamp = LampMesh();
        float[] lampAngles = { 20f, 110f, 200f, 290f };
        Vector3[] tops = new Vector3[lampAngles.Length];
        for (int i = 0; i < lampAngles.Length; i++)
        {
            float a = lampAngles[i] * Mathf.Deg2Rad;
            Vector3 p = new Vector3(Mathf.Sin(a) * 3.4f, 0f, Mathf.Cos(a) * 3.4f);
            GameObject l = VoxelLib.Spawn("Farola", lamp, world, p, Quaternion.Euler(0f, lampAngles[i], 0f), true);
            tops[i] = p + Vector3.up * 2.05f;
            if (night || mood == Mood.Sunset)
            {
                GameObject lg = new GameObject("Luz");
                lg.transform.SetParent(l.transform, false);
                lg.transform.localPosition = Vector3.up * 1.9f;
                Light pl = lg.AddComponent<Light>();
                pl.type = LightType.Point;
                pl.color = new Color(1f, 0.78f, 0.45f);
                pl.range = 4.5f;
                pl.intensity = night ? 1.8f : 0.8f;
                pl.shadows = LightShadows.None;
                nightLights.Add(pl);
            }
        }

        // Guirnaldas de farolillos (noche) o banderines (día) de farola a farola
        Color[] colors = { Hex("#E3122B"), Hex("#FFC400"), Hex("#2E9E4F"), Hex("#2F7FE0"), Hex("#FFFFFF") };
        for (int i = 0; i < tops.Length; i++)
        {
            Vector3 a = tops[i], b = tops[(i + 1) % tops.Length];
            const int n = 9;
            for (int k = 1; k < n; k++)
            {
                float t = k / (float)n;
                Vector3 p = Vector3.Lerp(a, b, t) + Vector3.down * Mathf.Sin(t * Mathf.PI) * 0.55f;
                Color c = colors[(i * 3 + k) % colors.Length];
                Mesh m = night ? VoxelModels.Farolillo(c) : VoxelModels.Banderin(c);
                GameObject g = VoxelLib.Spawn("Guirnalda", m, world, p + Vector3.down * 0.18f, Quaternion.LookRotation(b - a), false);
                g.transform.localScale = Vector3.one * (night ? 0.9f : 0.8f);
                garlands.Add(g.transform);
            }
        }
    }

    private static Mesh LampMesh() => VoxelLib.Cached("menu_farola", () =>
    {
        VoxelModel v = new VoxelModel();
        Color iron = Hex("#2B2B30"), glass = VoxelModel.Glow(Hex("#FFD27A"));
        v.Box(-1, 0, -1, 1, 1, 1, iron);
        v.Box(0, 2, 0, 0, 22, 0, iron);
        v.Box(-1, 23, -1, 1, 23, 1, iron);
        v.Box(-1, 24, -1, 1, 26, 1, glass);
        v.Box(-2, 27, -2, 2, 27, 2, iron);
        v.Set(0, 28, 0, iron);
        return v.ToMesh(0.075f);
    });

    // ---------- Detalles sueltos ----------

    private void BuildProps()
    {
        System.Random rng = new System.Random(3);
        Mesh[] small = { VoxelModels.Maceta(0), VoxelModels.Maceta(1), VoxelModels.Maceta(2), VoxelModels.Botijo(), VoxelModels.CajaNaranjas() };
        float[] angles = { 140f, 168f, 198f, 232f, 268f, 75f, 35f, 330f };
        for (int i = 0; i < angles.Length; i++)
        {
            float a = angles[i] * Mathf.Deg2Rad;
            float rad = 4.4f + (float)rng.NextDouble() * 0.5f;
            Vector3 p = new Vector3(Mathf.Sin(a) * rad, 0f, Mathf.Cos(a) * rad);
            Mesh m = small[i % small.Length];
            float h = m == small[4] ? 0.55f : m == small[3] ? 0.6f : 0.75f;
            Prop(m, p, h, Random.Range(0f, 360f));
        }
    }

    private void BuildPigeons()
    {
        for (int i = 0; i < 8; i++)
        {
            Vector3 p = RandomPlazaPoint();
            GameObject g = VoxelLib.Spawn("Paloma", VoxelModels.Paloma(i % 2), world, p, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), true);
            g.transform.localScale = Vector3.one * 0.9f;
            pigeons.Add(new Pigeon { t = g.transform, target = p, wait = Random.Range(0f, 3f), home = p });
        }
    }

    private static Vector3 RandomPlazaPoint()
    {
        for (int i = 0; i < 20; i++)
        {
            Vector2 c = Random.insideUnitCircle * 3.9f;
            if (c.magnitude > 1.8f) return new Vector3(c.x, 0f, c.y);
        }
        return new Vector3(2.5f, 0f, 0f);
    }

    private void BuildParticles()
    {
        if (!GameSettings.AmbientEffects) return;
        GameObject go = new GameObject("Ambiente");
        go.transform.SetParent(world, false);
        go.transform.localPosition = new Vector3(0f, 5f, 0f);
        ParticleSystem ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 200;
        main.startSpeed = 0f;
        var em = ps.emission;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        var noise = ps.noise;
        noise.enabled = true;
        var col = ps.colorOverLifetime;
        col.enabled = true;
        Gradient fade = new Gradient();

        if (mood == Mood.Night)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.06f, 0.12f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.95f, 0.5f), new Color(0.6f, 1f, 0.6f));
            em.rateOverTime = 14f;
            shape.position = new Vector3(0f, -3.5f, 0f);
            shape.scale = new Vector3(12f, 3f, 12f);
            vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            vel.y = new ParticleSystem.MinMaxCurve(-0.05f, 0.2f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            noise.strength = 0.4f;
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.3f), new GradientAlphaKey(0.2f, 0.55f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        }
        else
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.13f);
            Gradient g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Hex("#E3122B"), 0f), new GradientColorKey(Hex("#FFC400"), 0.5f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
            g.mode = GradientMode.Fixed;
            main.startColor = new ParticleSystem.MinMaxGradient(g) { mode = ParticleSystemGradientMode.RandomColor };
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            em.rateOverTime = mood == Mood.Day ? 12f : 6f;
            shape.scale = new Vector3(14f, 0.5f, 14f);
            vel.x = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            vel.y = new ParticleSystem.MinMaxCurve(-1.1f, -0.7f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.3f, 0.3f);
            noise.strength = 0.5f;
            var rot = ps.rotationOverLifetime;
            rot.enabled = true;
            rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                         new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.1f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        }
        col.color = new ParticleSystem.MinMaxGradient(fade);
        ParticleSystemRenderer pr = go.GetComponent<ParticleSystemRenderer>();
        pr.sharedMaterial = VoxelLib.Particula;
        pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        ps.Play();
    }

    // ---------- Animación ----------

    void Update()
    {
        if (cam == null) return;
        float dt = Time.unscaledDeltaTime;
        bool still = GameSettings.ReduceMotion;

        angle += dt * (still ? 1.5f : 5f);
        UpdateCamera(dt);

        // La isla flota
        if (world != null) world.localPosition = new Vector3(0f, still ? 0f : Mathf.Sin(Time.unscaledTime * 0.6f) * 0.12f, 0f);
        if (sails != null) sails.Rotate(0f, 0f, dt * (still ? 10f : 40f), Space.Self);

        for (int i = 0; i < clouds.Count; i++)
        {
            Transform c = clouds[i];
            if (c == null) continue;
            Vector3 p = c.localPosition;
            p.x += dt * (3f + i % 3);
            if (p.x > 280f) p.x = -280f;
            c.localPosition = p;
        }

        // Guirnaldas que se mecen con el aire
        for (int i = 0; i < garlands.Count; i++)
        {
            Transform g = garlands[i];
            if (g == null) continue;
            g.localRotation = Quaternion.Euler(Mathf.Sin(Time.unscaledTime * 2f + i) * 8f, g.localEulerAngles.y, 0f);
        }

        // Las farolas titilan un poco
        for (int i = 0; i < nightLights.Count; i++)
            if (nightLights[i] != null) nightLights[i].intensity = (mood == Mood.Night ? 1.8f : 0.8f) * (0.9f + 0.1f * Mathf.PerlinNoise(Time.unscaledTime * 3f, i));

        UpdatePigeons(dt);
    }

    private void UpdateCamera(float dt)
    {
        float a = angle * Mathf.Deg2Rad;
        const float radius = 19f, height = 10.5f;
        Vector3 center = new Vector3(0f, 0.6f, 0f);
        Vector3 pos = center + new Vector3(Mathf.Sin(a) * radius, height, -Mathf.Cos(a) * radius);
        cam.transform.position = pos;
        cam.transform.LookAt(center);
        // Desplazamos la mirada a la izquierda: la plaza queda a la derecha y los botones a la izquierda
        cam.transform.position -= cam.transform.right * 4.2f;
    }

    private void UpdatePigeons(float dt)
    {
        foreach (Pigeon p in pigeons)
        {
            if (p.t == null) continue;
            if (p.flying > 0f)
            {
                // Vuelan en círculo por encima y vuelven
                p.flying -= dt;
                float k = 1f - p.flying / 5f;
                float a = k * Mathf.PI * 2f;
                Vector3 c = new Vector3(Mathf.Sin(a) * 4.5f, Mathf.Sin(k * Mathf.PI) * 4f, Mathf.Cos(a) * 4.5f);
                Vector3 pos = Vector3.Lerp(p.home, c, Mathf.Sin(k * Mathf.PI));
                Vector3 dir = pos - p.t.localPosition;
                if (dir.sqrMagnitude > 0.0001f) p.t.localRotation = Quaternion.LookRotation(new Vector3(dir.x, 0f, dir.z) + Vector3.forward * 0.001f);
                p.t.localPosition = pos;
                if (p.flying <= 0f) { p.t.localPosition = p.home; p.target = p.home; p.wait = Random.Range(1f, 3f); }
                continue;
            }

            Vector3 d = p.target - p.t.localPosition;
            d.y = 0f;
            if (d.magnitude > 0.05f && p.wait <= 0f)
            {
                Vector3 step = d.normalized * Mathf.Min(d.magnitude, dt * 0.7f);
                p.t.localPosition += step;
                p.t.localRotation = Quaternion.Slerp(p.t.localRotation, Quaternion.LookRotation(d), dt * 8f);
                // Andares de paloma: cabeceo
                float bob = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 14f)) * 0.03f;
                p.t.localPosition = new Vector3(p.t.localPosition.x, bob, p.t.localPosition.z);
            }
            else
            {
                p.wait -= dt;
                // Picotea el suelo
                p.peck += dt;
                p.t.localPosition = new Vector3(p.t.localPosition.x, 0f, p.t.localPosition.z);
                if (p.wait <= -Random.Range(1.5f, 4f))
                {
                    if (Random.value < 0.12f && !GameSettings.ReduceMotion)
                    {
                        p.home = p.t.localPosition;
                        p.flying = 5f;
                        Sfx.Play(SfxType.Flap, 0.25f, Random.Range(1f, 1.3f));
                    }
                    else
                    {
                        p.target = RandomPlazaPoint();
                        p.wait = Random.Range(0.5f, 2.5f);
                    }
                }
            }
        }
    }

    private static Color Hex(string h) => VoxelLib.Hex(h);
}

// Estrella que parpadea
public class Twinkle : MonoBehaviour
{
    private MeshRenderer r;
    private MaterialPropertyBlock b;
    private Color baseColor;
    private float phase, speed;

    void Start()
    {
        r = GetComponent<MeshRenderer>();
        b = new MaterialPropertyBlock();
        r.GetPropertyBlock(b);
        baseColor = b.GetColor("_Color");
        phase = Random.value * 10f;
        speed = Random.Range(1f, 3f);
    }

    void Update()
    {
        Color c = baseColor;
        c.a *= 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * speed + phase);
        b.SetColor("_Color", c);
        r.SetPropertyBlock(b);
        // Siempre de cara a la cámara
        Camera cam = Camera.main;
        if (cam != null) transform.rotation = cam.transform.rotation;
    }
}
