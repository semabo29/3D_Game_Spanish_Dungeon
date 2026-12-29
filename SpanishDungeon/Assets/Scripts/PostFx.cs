using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Acabado de imagen del juego: luz volumétrica (haces de sol que atraviesan el aire y se cortan
// donde hay muros, halos en farolas y objetos luminosos), oclusión ambiental, bloom, color por
// ambiente y suavizado de bordes. Se engancha solo a la cámara principal de cada escena.
// Si el ordenador no puede con todo, en modo automático baja la calidad por su cuenta.
[RequireComponent(typeof(Camera))]
public class PostFx : MonoBehaviour
{
    public static PostFx Instance { get; private set; }

    private const int MaxLamps = 8, SunMapSize = 1024;
    private const float SunRadius = 13f;

    private Camera cam, sunCam;
    private Light sun;
    private Material mat;
    private Shader sunDepthShader;
    private RenderTexture sunDepth;
    private Texture2D noise;
    private bool supported;

    // Aire que se ilumina: lo pone MapGenerator con las medidas de la sala
    private Vector3 volMin, volMax;
    private bool hasVolume;

    // Ambiente (lo pone Backdrop o el menú)
    private float density = 0.05f, beams = 0.8f, exposure = 1.18f;
    private Color shadowTint = Color.white, lightTint = Color.white;

    private readonly Vector4[] lampPos = new Vector4[MaxLamps];
    private readonly Vector4[] lampColor = new Vector4[MaxLamps];
    private readonly List<Light> lamps = new List<Light>();
    private float lampScan;

    // Calidad automática: empieza en alta y baja si no llega
    private static int autoLevel = 2;
    private float slowTime, warmUp = 4f;
    private int applied = -1;

    // ---------- Enganche ----------

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        autoLevel = 2;
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
    }

    private static void OnScene(Scene s, LoadSceneMode mode) => Ensure();

    private static PostFx Ensure()
    {
        Camera c = Camera.main;
        if (c == null) return null;
        if (!c.TryGetComponent(out PostFx fx)) fx = c.gameObject.AddComponent<PostFx>();
        return fx;
    }

    // Caja de aire que recoge la luz
    public static void SetVolume(Vector3 min, Vector3 max)
    {
        PostFx fx = Ensure();
        if (fx == null) return;
        fx.volMin = min; fx.volMax = max; fx.hasVolume = true;
        fx.lampScan = 0f;
    }

    // Carácter de la luz: cuánto se ve el aire, lo marcados que van los haces y el tono de sombras y luces
    public static void SetMood(float density, float beams, Color shadows, Color lights, float exposure = 1.18f)
    {
        PostFx fx = Ensure();
        if (fx == null) return;
        fx.density = density; fx.beams = beams; fx.shadowTint = shadows; fx.lightTint = lights; fx.exposure = exposure;
    }

    // 0 básica, 1 media (sin haces ni oclusión), 2 alta
    private int Level
    {
        get
        {
            if (!supported) return 0;
            return GameSettings.Graphics == 0 ? autoLevel : GameSettings.Graphics - 1;
        }
    }

    void Awake()
    {
        Instance = this;
        cam = GetComponent<Camera>();
        Shader s = Shader.Find("Hidden/SpanishDungeon/PostFx");
        sunDepthShader = Shader.Find("Hidden/SpanishDungeon/SunDepth");
        supported = s != null && s.isSupported && sunDepthShader != null
                    && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.Depth);
        if (supported) mat = new Material(s) { hideFlags = HideFlags.HideAndDontSave };
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (sunCam != null) Destroy(sunCam.gameObject);
        if (sunDepth != null) { sunDepth.Release(); Destroy(sunDepth); }
        if (noise != null) Destroy(noise);
        if (mat != null) Destroy(mat);
    }

    private void Apply(int level)
    {
        applied = level;
        cam.allowHDR = true;
        cam.depthTextureMode = level > 0 ? DepthTextureMode.Depth : DepthTextureMode.None;
        // El suavizado lo hace el FXAA: con multimuestreo la profundidad no cuadraría
        if (level > 0) QualitySettings.antiAliasing = 0;
        if (level == 2) QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
        // Farolillos, neones y ventanas brillan de verdad cuando hay bloom que lo recoja
        VoxelLib.Lit.SetFloat("_EmissionBoost", level > 0 ? 1.8f : 1.4f);
    }

    // ---------- Cada fotograma ----------

    void Update()
    {
        int level = Level;
        if (level != applied) Apply(level);
        if (level == 0) return;

        WatchSpeed();
        lampScan -= Time.unscaledDeltaTime;
        if (lampScan <= 0f) { lampScan = 0.5f; ScanLights(); }
    }

    // Si va a menos de 42 imágenes por segundo durante 3 s seguidos, baja un escalón
    private void WatchSpeed()
    {
        if (GameSettings.Graphics != 0 || autoLevel == 0) return;
        float dt = Time.unscaledDeltaTime;
        if (dt > 0.25f || !Application.isFocused) { slowTime = 0f; warmUp = Mathf.Max(warmUp, 1f); return; }
        if (warmUp > 0f) { warmUp -= dt; return; }
        slowTime = dt > 1f / 42f ? slowTime + dt : Mathf.Max(0f, slowTime - dt * 2f);
        if (slowTime < 3f) return;
        autoLevel--;
        slowTime = 0f;
        warmUp = 4f;
    }

    private void ScanLights()
    {
        lamps.Clear();
        Vector3 focus = Focus();
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
        {
            if (l.type == LightType.Directional)
            {
                if (l.shadows != LightShadows.None) sun = l;
            }
            // La luz que lleva Torrento encima es solo para verlo: no hace halo
            else if (l.type == LightType.Point && l.name != "PlayerLight") lamps.Add(l);
        }
        lamps.Sort((a, b) => (a.transform.position - focus).sqrMagnitude.CompareTo((b.transform.position - focus).sqrMagnitude));
    }

    // Punto del suelo al que mira la cámara
    private Vector3 Focus()
    {
        Vector3 p = transform.position, d = transform.forward;
        float t = d.y < -0.05f ? Mathf.Clamp((0.5f - p.y) / d.y, 0f, 200f) : 15f;
        return p + d * t;
    }

    private void RenderSunDepth()
    {
        if (sunDepth == null)
        {
            sunDepth = new RenderTexture(SunMapSize, SunMapSize, 24, RenderTextureFormat.Depth)
                { name = "SunDepth", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        }
        if (sunCam == null)
        {
            GameObject go = new GameObject("SunCamera");
            sunCam = go.AddComponent<Camera>();
            sunCam.enabled = false;
            sunCam.orthographic = true;
            sunCam.orthographicSize = SunRadius;
            sunCam.aspect = 1f;
            sunCam.nearClipPlane = 0.1f;
            sunCam.farClipPlane = 60f;
            sunCam.clearFlags = CameraClearFlags.SolidColor;
            sunCam.backgroundColor = Color.black;
            sunCam.renderingPath = RenderingPath.Forward;
            sunCam.useOcclusionCulling = false;
            sunCam.allowHDR = sunCam.allowMSAA = false;
            sunCam.targetTexture = sunDepth;
            // Ni el paisaje ni las virutas de efectos hacen sombra en el aire
            sunCam.cullingMask = ~((1 << Backdrop.BackdropLayer) | (1 << 2) | (1 << 5));
        }
        Transform t = sunCam.transform;
        t.rotation = sun.transform.rotation;
        t.position = Focus() - t.forward * 30f;

        float shadows = QualitySettings.shadowDistance;
        QualitySettings.shadowDistance = 0f;
        sunCam.RenderWithShader(sunDepthShader, "RenderType");
        QualitySettings.shadowDistance = shadows;

        Matrix4x4 bias = Matrix4x4.TRS(Vector3.one * 0.5f, Quaternion.identity, Vector3.one * 0.5f);
        mat.SetMatrix("_SunMatrix", bias * sunCam.projectionMatrix * sunCam.worldToCameraMatrix);
        mat.SetTexture("_SunDepth", sunDepth);
        mat.SetVector("_SunRight", t.right);
        mat.SetVector("_SunUp", t.up);
    }

    void LateUpdate()
    {
        if (applied == 2 && sun != null && hasVolume && density > 0f
            // El mapa del aire se rehace un fotograma sí y otro no: vuelve a dibujar toda la sala
            && (sunDepth == null || !sunDepth.IsCreated() || Time.frameCount % 2 == 0)) RenderSunDepth();
    }

    // ---------- Imagen ----------

    void OnRenderImage(RenderTexture src, RenderTexture dst)
    {
        if (applied <= 0 || mat == null) { Graphics.Blit(src, dst); return; }

        SetCamera();
        SetLights();

        RenderTextureFormat hdr = SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf) ? RenderTextureFormat.ARGBHalf : RenderTextureFormat.ARGB32;
        int w = Mathf.Max(8, src.width / 2), h = Mathf.Max(8, src.height / 2);

        // Volumen y oclusión a media resolución, y dos pasadas de suavizado
        RenderTexture vol = Temp(w, h, hdr), tmp = Temp(w, h, hdr);
        Graphics.Blit(src, vol, mat, 0);
        mat.SetVector("_BlurDir", new Vector4(1f / w, 0f));
        Graphics.Blit(vol, tmp, mat, 1);
        mat.SetVector("_BlurDir", new Vector4(0f, 1f / h));
        Graphics.Blit(tmp, vol, mat, 1);
        RenderTexture.ReleaseTemporary(tmp);

        // Bloom
        const int levels = 5;
        RenderTexture[] b = new RenderTexture[levels];
        mat.SetFloat("_Threshold", 1.15f);
        int n = 0;
        for (int i = 0, bw = w, bh = h; i < levels && bw > 4 && bh > 4; i++, bw /= 2, bh /= 2, n++)
        {
            b[i] = Temp(bw, bh, hdr);
            Graphics.Blit(i == 0 ? src : b[i - 1], b[i], mat, i == 0 ? 2 : 3);
        }
        for (int i = n - 1; i > 0; i--) Graphics.Blit(b[i], b[i - 1], mat, 4);

        mat.SetTexture("_VolTex", vol);
        mat.SetTexture("_BloomTex", b[0]);
        mat.SetVector("_Grade", new Vector4(0.22f, 1.14f, 1.04f, 0.2f));
        mat.SetFloat("_Exposure", exposure);
        mat.SetVector("_ShadowTint", shadowTint);
        mat.SetVector("_LightTint", lightTint);
        RenderTexture ldr = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        ldr.filterMode = FilterMode.Bilinear;
        Graphics.Blit(src, ldr, mat, 5);
        Graphics.Blit(ldr, dst, mat, 6);

        RenderTexture.ReleaseTemporary(ldr);
        RenderTexture.ReleaseTemporary(vol);
        for (int i = 0; i < n; i++) RenderTexture.ReleaseTemporary(b[i]);
    }

    private static RenderTexture Temp(int w, int h, RenderTextureFormat f)
    {
        RenderTexture r = RenderTexture.GetTemporary(w, h, 0, f, RenderTextureReadWrite.Linear);
        r.filterMode = FilterMode.Bilinear;
        r.wrapMode = TextureWrapMode.Clamp;
        return r;
    }

    private void SetCamera()
    {
        float n = cam.nearClipPlane, f = cam.farClipPlane;
        mat.SetVector("_ClipInfo", new Vector4(n, f, cam.orthographic ? 1f : 0f));
        SetCorners("_Near", n);
        SetCorners("_Far", f);
    }

    private void SetCorners(string prefix, float z)
    {
        Vector3 o = cam.ViewportToWorldPoint(new Vector3(0f, 0f, z));
        mat.SetVector(prefix + "O", o);
        mat.SetVector(prefix + "X", cam.ViewportToWorldPoint(new Vector3(1f, 0f, z)) - o);
        mat.SetVector(prefix + "Y", cam.ViewportToWorldPoint(new Vector3(0f, 1f, z)) - o);
    }

    private void SetLights()
    {
        bool rays = applied == 2 && sun != null && hasVolume && sunDepth != null;
        if (noise == null) noise = BuildNoise();
        mat.SetTexture("_BeamNoise", noise);
        mat.SetVector("_VolMin", volMin);
        mat.SetVector("_VolMax", volMax);
        float time = GameSettings.ReduceMotion ? 0f : Time.time;
        mat.SetVector("_VolParams", new Vector4(rays ? density : 0f, beams, time, applied == 2 ? 0.6f : 0f));
        if (sun != null)
        {
            // El aire se tiñe más que las superficies: sol dorado, luna azul
            Color s = sun.color.linear, c = s * s * sun.intensity;
            mat.SetVector("_SunColor", new Vector4(c.r, c.g, c.b));
        }

        int count = 0;
        foreach (Light l in lamps)
        {
            if (count == MaxLamps) break;
            if (l == null || !l.isActiveAndEnabled) continue;
            Vector3 p = l.transform.position;
            lampPos[count] = new Vector4(p.x, p.y, p.z, l.range * 0.55f);
            Color c = l.color.linear * (l.intensity * 0.035f);
            lampColor[count] = new Vector4(c.r, c.g, c.b);
            count++;
        }
        mat.SetVectorArray("_Lamps", lampPos);
        mat.SetVectorArray("_LampColors", lampColor);
        mat.SetFloat("_LampCount", count);
    }

    // Manchas suaves que se repiten: los claros entre nubes por los que se cuela el sol
    private static Texture2D BuildNoise()
    {
        const int size = 64, cells = 8;
        System.Random rng = new System.Random(1492);
        float[,] g = new float[cells, cells];
        for (int y = 0; y < cells; y++) for (int x = 0; x < cells; x++) g[x, y] = (float)rng.NextDouble();
        Color32[] px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float fx = x * cells / (float)size, fy = y * cells / (float)size;
                int x0 = (int)fx, y0 = (int)fy;
                float tx = Mathf.SmoothStep(0f, 1f, fx - x0), ty = Mathf.SmoothStep(0f, 1f, fy - y0);
                int x1 = (x0 + 1) % cells, y1 = (y0 + 1) % cells;
                float v = Mathf.Lerp(Mathf.Lerp(g[x0, y0], g[x1, y0], tx), Mathf.Lerp(g[x0, y1], g[x1, y1], tx), ty);
                byte b = (byte)(v * 255f);
                px[y * size + x] = new Color32(b, b, b, 255);
            }
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false, true) { name = "BeamNoise", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
        t.SetPixels32(px);
        t.Apply(false, true);
        return t;
    }
}
