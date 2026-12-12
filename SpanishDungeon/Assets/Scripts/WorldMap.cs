using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System;
using System.Collections.Generic;

// Mapa de La Vuelta a España: la península en pixel art con la ruta de las seis zonas y,
// a la derecha, los niveles de la zona elegida con sus estrellas, récords y el jefe al final.
// Teclado/mando: izquierda/derecha cambia de nivel, arriba/abajo de zona, Enter juega, Esc vuelve.
public class WorldMap : MonoBehaviour
{
    public static WorldMap Instance { get; private set; }
    public static bool IsOpen => Instance != null;

    private Action onClose;
    private RectTransform root;
    private CanvasGroup group;
    private int world, level;
    private float appear;

    // Mapa de España
    private readonly List<Image> pins = new List<Image>();
    private readonly List<TextMeshProUGUI> pinLabels = new List<TextMeshProUGUI>();
    private RectTransform mapRect;

    // Tarjeta de zona
    private RectTransform card;
    private Image cardBand;
    private Outline cardOutline;
    private TextMeshProUGUI worldName, worldRegion, worldBlurb, worldStars;
    private RectTransform nodesRoot;
    private readonly List<Image> nodes = new List<Image>();
    private readonly List<Image[]> nodeStars = new List<Image[]>();
    private readonly List<TextMeshProUGUI> nodeLabels = new List<TextMeshProUGUI>();
    private TextMeshProUGUI lvName, lvTag, lvInfo, totalStars;
    private Button playButton;
    private TextMeshProUGUI playLabel;
    private float nodeKick;

    // Posiciones de cada zona sobre el mapa (en píxeles del dibujo, 32x24, origen arriba a la izquierda)
    private static readonly Vector2[] WorldPixel =
    {
        new Vector2(18.5f, 4f),   // Fiestas (Pamplona)
        new Vector2(24.5f, 14.5f),// Costa (Mediterráneo)
        new Vector2(15f, 12.5f),  // La Mancha
        new Vector2(24f, 3.5f),   // Pirineos
        new Vector2(20.5f, 18.5f),// Tabernas
        new Vector2(13f, 9f),     // Madrid
    };

    private static readonly string[] SpainRows =
    {
        "................................",
        ".######################.........",
        "##########################......",
        "############################....",
        "##############################..",
        "################################",
        ".##############################.",
        "......########################..",
        ".......######################...",
        ".......#####################....",
        "......#####################..##.",
        "......####################....#.",
        "......####################......",
        "......#####################.#...",
        "......######################....",
        "......######################....",
        ".......####################.....",
        ".......###################......",
        "......###################.......",
        ".....##################.........",
        "......##############............",
        ".......#########................",
        "........####....................",
        "................................",
    };

    public static WorldMap Open(Action onClose)
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("WorldMap");
        WorldMap m = go.AddComponent<WorldMap>();
        m.onClose = onClose;
        return m;
    }

    void Awake()
    {
        Instance = this;
        // Empezamos en el último nivel desbloqueado
        world = 0; level = 0;
        for (int w = 0; w < Campaign.Worlds.Length; w++)
            for (int l = 0; l < Campaign.Worlds[w].levels.Length; l++)
                if (Campaign.IsUnlocked(w, l)) { world = w; level = l; }
        // ...o mejor, en el primero desbloqueado que aún no esté superado
        bool found = false;
        for (int w = 0; w < Campaign.Worlds.Length && !found; w++)
            for (int l = 0; l < Campaign.Worlds[w].levels.Length && !found; l++)
                if (Campaign.IsUnlocked(w, l) && !Campaign.Completed(w, l)) { world = w; level = l; found = true; }
        if (Campaign.Active) { world = Campaign.WorldIndex; level = Campaign.LevelIndex; }
        Build();
        Refresh(true);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    // ---------- Construcción ----------

    private void Build()
    {
        Canvas c = UiKit.MakeCanvas("MapaCanvas", 900, out root);
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        UiKit.FullScreen("Velo", root, new Color(0.03f, 0.02f, 0.06f, 0.72f));

        UiKit.Text("Titulo", root, "<color=#E3122B>LA VUELTA</color> <color=#FFC400>A ESPAÑA</color>", new Vector2(0f, 465f), 76f, Color.white);
        totalStars = UiKit.Text("Total", root, "", new Vector2(760f, 470f), 34f, new Color(1f, 0.85f, 0.2f), FontStyles.Bold, 300f);
        UiKit.Star("EstrellaTotal", root, new Vector2(640f, 470f), 46f, true);

        BuildSpain();
        BuildCard();

        UiKit.Text("Ayuda", root, "FLECHAS: nivel y zona   ·   ENTER jugar   ·   ESC volver", new Vector2(0f, -490f), 24f, new Color(1f, 1f, 1f, 0.55f), FontStyles.Normal, 1400f);
        UiKit.Button("Volver", root, "VOLVER", new Vector2(-760f, -488f), new Vector2(220f, 64f), Close, 0, true, false);
        UiKit.Button("Clasica", root, "RUTA CLÁSICA", new Vector2(760f, -488f), new Vector2(280f, 64f), PlayClassic, 0, false, false);
    }

    private void BuildSpain()
    {
        // Mar
        Image sea = UiKit.Panel("Mar", root, new Vector2(-470f, 40f), new Vector2(720f, 560f), new Color(0.12f, 0.35f, 0.6f, 0.85f), new Color(1f, 0.77f, 0.05f, 0.6f));
        // Olas sutiles
        for (int i = 0; i < 8; i++)
            UiKit.Panel("Ola", sea.transform, new Vector2(UnityEngine.Random.Range(-320f, 320f), UnityEngine.Random.Range(-250f, 250f)), new Vector2(36f, 4f), new Color(1f, 1f, 1f, 0.18f));

        Dictionary<char, Color> landPal = new Dictionary<char, Color> { { '#', VoxelLib.Hex("#E9B44C") }, { '.', new Color(0, 0, 0, 0) } };
        Dictionary<char, Color> shadowPal = new Dictionary<char, Color> { { '#', new Color(0f, 0f, 0f, 0.35f) }, { '.', new Color(0, 0, 0, 0) } };
        mapRect = UiKit.Rect("Peninsula", sea.transform, new Vector2(0f, 0f), new Vector2(640f, 480f));
        RectTransform shadow = UiKit.Rect("Sombra", mapRect, new Vector2(10f, -10f), new Vector2(640f, 480f));
        Image sh = shadow.gameObject.AddComponent<Image>();
        sh.sprite = PixelArt.Make("espana_sombra", SpainRows, shadowPal);
        sh.raycastTarget = false;
        RectTransform landR = UiKit.Rect("Tierra", mapRect, Vector2.zero, new Vector2(640f, 480f));
        Image land = landR.gameObject.AddComponent<Image>();
        land.sprite = PixelArt.Make("espana", SpainRows, landPal);
        land.raycastTarget = false;
        UiKit.Text("Portugal", mapRect, "PORTUGAL", new Vector2(-300f, -60f), 16f, new Color(1f, 1f, 1f, 0.35f), FontStyles.Bold, 200f).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        UiKit.Text("Francia", mapRect, "FRANCIA", new Vector2(150f, 225f), 16f, new Color(1f, 1f, 1f, 0.35f), FontStyles.Bold, 200f);
        UiKit.Text("Mediterraneo", mapRect, "MAR MEDITERRÁNEO", new Vector2(250f, -150f), 16f, new Color(1f, 1f, 1f, 0.35f), FontStyles.Italic, 300f);

        // Ruta de la Vuelta: líneas entre zonas
        for (int i = 0; i < WorldPixel.Length - 1; i++)
        {
            Vector2 a = PixelToUi(WorldPixel[i]), b = PixelToUi(WorldPixel[i + 1]);
            for (int k = 1; k < 8; k++)
            {
                Vector2 p = Vector2.Lerp(a, b, k / 8f);
                UiKit.Panel("Ruta", mapRect, p, new Vector2(7f, 7f), new Color(0.5f, 0.15f, 0.1f, 0.7f));
            }
        }

        // Chinchetas de cada zona
        for (int w = 0; w < Campaign.Worlds.Length; w++)
        {
            int idx = w;
            RectTransform pr = UiKit.Rect("Zona" + w, mapRect, PixelToUi(WorldPixel[w]), new Vector2(54f, 54f));
            Image pin = pr.gameObject.AddComponent<Image>();
            pin.color = Campaign.Worlds[w].color;
            Outline o = pr.gameObject.AddComponent<Outline>();
            o.effectColor = Color.black;
            o.effectDistance = new Vector2(3f, -3f);
            Button b = pr.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() => { if (Campaign.IsWorldUnlocked(idx)) { world = idx; level = 0; Refresh(false); Sfx.Play(SfxType.Select, 0.5f, 1f, true); } });
            pins.Add(pin);
            TextMeshProUGUI t = UiKit.Text("Num", pr, (w + 1).ToString(), Vector2.zero, 30f, Color.white, FontStyles.Bold, 54f);
            pinLabels.Add(t);
        }
    }

    private Vector2 PixelToUi(Vector2 px)
    {
        // 32x24 píxeles en 640x480
        return new Vector2((px.x - 16f) * 20f, (12f - px.y) * 20f);
    }

    private void BuildCard()
    {
        card = UiKit.Rect("Zona", root, new Vector2(440f, 40f), new Vector2(860f, 760f));
        Image bg = card.gameObject.AddComponent<Image>();
        bg.color = new Color(0.07f, 0.05f, 0.1f, 0.92f);
        bg.raycastTarget = false;
        cardOutline = card.gameObject.AddComponent<Outline>();
        cardOutline.effectDistance = new Vector2(5f, -5f);
        cardBand = UiKit.Panel("Banda", card, new Vector2(0f, 320f), new Vector2(860f, 120f), Color.white);

        worldName = UiKit.Text("Nombre", card, "", new Vector2(0f, 335f), 54f, Color.white, FontStyles.Bold, 640f);
        worldName.enableAutoSizing = true;
        worldName.fontSizeMin = 28f;
        worldName.fontSizeMax = 54f;
        worldRegion = UiKit.Text("Region", card, "", new Vector2(0f, 285f), 24f, new Color(1f, 1f, 1f, 0.85f), FontStyles.Italic, 840f);
        worldBlurb = UiKit.Text("Blurb", card, "", new Vector2(0f, 220f), 24f, new Color(1f, 1f, 1f, 0.8f), FontStyles.Normal, 800f);
        worldStars = UiKit.Text("Estrellas", card, "", new Vector2(0f, 180f), 26f, new Color(1f, 0.85f, 0.2f), FontStyles.Bold, 800f);

        // Flechas de zona
        UiKit.Button("ZonaAnterior", card, "<", new Vector2(-380f, 320f), new Vector2(64f, 64f), () => ChangeWorld(-1), 0, false, false);
        UiKit.Button("ZonaSiguiente", card, ">", new Vector2(380f, 320f), new Vector2(64f, 64f), () => ChangeWorld(1), 0, false, false);

        nodesRoot = UiKit.Rect("Niveles", card, new Vector2(0f, 60f), new Vector2(840f, 200f));

        lvName = UiKit.Text("NivelNombre", card, "", new Vector2(0f, -90f), 44f, Color.white, FontStyles.Bold, 840f);
        lvTag = UiKit.Text("NivelLema", card, "", new Vector2(0f, -140f), 26f, new Color(1f, 0.88f, 0.6f), FontStyles.Italic, 840f);
        lvInfo = UiKit.Text("NivelInfo", card, "", new Vector2(0f, -195f), 24f, new Color(1f, 1f, 1f, 0.8f), FontStyles.Normal, 840f);
        playButton = UiKit.Button("Jugar", card, "¡A JUGAR!", new Vector2(0f, -290f), new Vector2(340f, 84f), Play, 0, false, false);
        playLabel = playButton.GetComponentInChildren<TextMeshProUGUI>();
        playLabel.fontSize = 40f;
    }

    private void BuildNodes()
    {
        foreach (Transform t in nodesRoot) Destroy(t.gameObject);
        nodes.Clear(); nodeStars.Clear(); nodeLabels.Clear();
        Campaign.World w = Campaign.Worlds[world];
        int n = w.levels.Length;
        float spacing = Mathf.Min(170f, 780f / Mathf.Max(1, n - 1));
        float x0 = -spacing * (n - 1) / 2f;
        // Camino entre nodos
        for (int i = 0; i < n - 1; i++)
            UiKit.Panel("Camino", nodesRoot, new Vector2(x0 + spacing * (i + 0.5f), 20f), new Vector2(spacing - 70f, 8f), new Color(1f, 1f, 1f, 0.25f));

        for (int i = 0; i < n; i++)
        {
            int idx = i;
            Campaign.Level lv = w.levels[i];
            bool unlocked = Campaign.IsUnlocked(world, i);
            float size = lv.IsBoss ? 110f : 90f;
            RectTransform r = UiKit.Rect("Nodo" + i, nodesRoot, new Vector2(x0 + spacing * i, 20f), new Vector2(size, size));
            Image img = r.gameObject.AddComponent<Image>();
            img.color = !unlocked ? new Color(0.25f, 0.25f, 0.3f) : lv.IsBoss ? new Color(0.55f, 0.05f, 0.1f) : w.color;
            Outline o = r.gameObject.AddComponent<Outline>();
            o.effectColor = Color.black;
            o.effectDistance = new Vector2(4f, -4f);
            Button b = r.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                if (level == idx) Play();
                else { level = idx; Refresh(false); Sfx.Play(SfxType.Blip, 0.5f, 1.2f, true); }
            });
            string label = !unlocked ? "?" : lv.IsBoss ? "JEFE" : Campaign.Code(world, i);
            TextMeshProUGUI t = UiKit.Text("Codigo", r, label, Vector2.zero, lv.IsBoss ? 28f : 30f, Color.white, FontStyles.Bold, size);
            nodeLabels.Add(t);
            Image[] st = new Image[3];
            int stars = Campaign.Stars(world, i);
            for (int s = 0; s < 3; s++) st[s] = UiKit.Star("E" + s, r, new Vector2((s - 1) * 28f, -size * 0.5f - 22f), 26f, s < stars);
            // Jamoncito en la esquina si ya tienes el de este nivel
            if (!lv.IsBoss && Campaign.HasJamon(world, i))
            {
                Image jm = UiKit.Panel("Jamon", r, new Vector2(size * 0.42f, size * 0.42f), new Vector2(26f, 26f), new Color(0.6f, 0.27f, 0.12f), Color.black);
                UiKit.Panel("Tocino", jm.transform, new Vector2(0f, 3f), new Vector2(18f, 7f), new Color(0.95f, 0.88f, 0.8f));
            }
            nodeStars.Add(st);
            nodes.Add(img);
        }
    }

    // ---------- Estado ----------

    private void Refresh(bool rebuild)
    {
        Campaign.World w = Campaign.Worlds[world];
        bool worldUnlocked = Campaign.IsWorldUnlocked(world);
        BuildNodes();
        level = Mathf.Clamp(level, 0, w.levels.Length - 1);

        cardBand.color = worldUnlocked ? w.color : new Color(0.3f, 0.3f, 0.35f);
        cardOutline.effectColor = w.color2;
        worldName.text = worldUnlocked ? "ZONA " + (world + 1) + " · " + w.name.ToUpperInvariant() : "ZONA " + (world + 1) + " · ???";
        worldRegion.text = w.region;
        worldBlurb.text = worldUnlocked ? w.blurb : "Derrota al jefe de la zona anterior para llegar aquí.";
        int ws = Campaign.WorldStars(world);
        worldStars.text = "Estrellas de la zona: " + ws + " / " + (w.levels.Length * 3) + "     ·     Jamones: " + Campaign.WorldJamones(world) + " / " + Campaign.WorldJamonSlots(world);
        totalStars.text = Campaign.TotalStars() + " / " + Campaign.MaxStars();

        Campaign.Level lv = w.levels[level];
        bool unlocked = Campaign.IsUnlocked(world, level);
        lvName.text = unlocked ? Campaign.Code(world, level) + "  ·  " + lv.name : "Nivel bloqueado";
        lvTag.text = unlocked ? "«" + lv.tagline + "»" : (lv.IsBoss ? "Supera todos los niveles de la zona para retar al jefe" : "Supera el nivel anterior para desbloquearlo");
        float best = Campaign.BestTime(world, level);
        lvInfo.text = unlocked
            ? "Récord: " + Campaign.FormatTime(best) + "     ·     <color=#FFD21A>3 estrellas</color> " + Campaign.FormatTime(lv.par3) + "   <color=#FFD21A>2 estrellas</color> " + Campaign.FormatTime(lv.par2)
              + (Campaign.HasIndurain(world, level) ? "   <color=#7FE0FF>· Medalla Induráin</color>" : Campaign.Stars(world, level) == 3 ? "   <color=#7FE0FF>· Induráin " + Campaign.FormatTime(Campaign.IndurainTime(lv)) + "</color>" : "")
              + (lv.IsBoss ? "" : Campaign.HasJamon(world, level) ? "\n<color=#FFB25A>Jamón de bellota conseguido</color>" : "\n<color=#999999>Jamón de bellota: escondido en el nivel</color>")
            : "";
        playButton.interactable = unlocked;
        playLabel.text = unlocked ? (lv.IsBoss ? "¡AL JEFE!" : "¡A JUGAR!") : "BLOQUEADO";
        playButton.GetComponent<Image>().color = unlocked ? MenuButtonFx.Red : new Color(0.3f, 0.3f, 0.35f);

        for (int i = 0; i < pins.Count; i++)
        {
            bool u = Campaign.IsWorldUnlocked(i);
            pins[i].color = u ? Campaign.Worlds[i].color : new Color(0.35f, 0.35f, 0.4f);
            pinLabels[i].text = u ? (i + 1).ToString() : "?";
        }
        nodeKick = 1f;
    }

    private void ChangeWorld(int d)
    {
        int nw = Mathf.Clamp(world + d, 0, Campaign.Worlds.Length - 1);
        if (nw == world) return;
        world = nw;
        level = 0;
        // Ponemos el cursor en el primer nivel sin completar
        for (int l = 0; l < Campaign.Worlds[world].levels.Length; l++)
            if (Campaign.IsUnlocked(world, l)) level = l;
        Sfx.Play(SfxType.Whoosh, 0.4f, 1.3f, true);
        Refresh(true);
    }

    private void ChangeLevel(int d)
    {
        int n = Campaign.Worlds[world].levels.Length;
        int nl = level + d;
        if (nl < 0) { if (world > 0) { world--; level = Campaign.Worlds[world].levels.Length - 1; Refresh(true); Sfx.Play(SfxType.Whoosh, 0.4f, 1.3f, true); } return; }
        if (nl >= n) { if (world < Campaign.Worlds.Length - 1) { world++; level = 0; Refresh(true); Sfx.Play(SfxType.Whoosh, 0.4f, 1.3f, true); } return; }
        level = nl;
        Sfx.Play(SfxType.Blip, 0.5f, 1.2f, true);
        Refresh(false);
    }

    private void Play()
    {
        if (!Campaign.IsUnlocked(world, level) || SceneFader.Busy)
        {
            Sfx.Play(SfxType.Land, 0.6f, 0.5f, true);
            return;
        }
        Sfx.Play(SfxType.Select, 0.8f, 1f, true);
        Campaign.Start(world, level);
        SceneFader.Load("SampleScene");
    }

    private void PlayClassic()
    {
        if (SceneFader.Busy) return;
        Sfx.Play(SfxType.Select, 0.8f, 1f, true);
        Campaign.StartClassic();
        SceneFader.Load("SampleScene");
    }

    public void Close()
    {
        Sfx.Play(SfxType.Blip, 0.5f, 0.8f, true);
        Campaign.ReturnToMap = false;
        onClose?.Invoke();
        Destroy(gameObject);
        Destroy(root.gameObject);
    }

    void Update()
    {
        float dt = Time.unscaledDeltaTime;
        appear = Mathf.Min(1f, appear + dt * 4f);
        group.alpha = appear;
        card.anchoredPosition = new Vector2(440f + (1f - appear) * 500f, 40f);

        // La navegación es nuestra: que el EventSystem no tenga nada seleccionado
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null && !Input.GetMouseButton(0))
            EventSystem.current.SetSelectedGameObject(null);

        if (ModalMenu.IsOpen || SceneFader.Busy) return;
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) ChangeLevel(1);
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) ChangeLevel(-1);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W)) ChangeWorld(-1);
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) ChangeWorld(1);
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0)) Play();
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1)) { Close(); return; }

        // Nodo seleccionado: crece y late; chincheta de la zona: pulsa
        nodeKick = Mathf.MoveTowards(nodeKick, 0f, dt * 4f);
        for (int i = 0; i < nodes.Count; i++)
        {
            if (nodes[i] == null) continue;
            bool sel = i == level;
            float s = sel ? 1.18f + Mathf.Sin(Time.unscaledTime * 5f) * 0.05f + nodeKick * 0.2f : 1f;
            nodes[i].rectTransform.localScale = Vector3.one * s;
            Outline o = nodes[i].GetComponent<Outline>();
            if (o != null) o.effectColor = sel ? MenuButtonFx.Gold : Color.black;
        }
        for (int i = 0; i < pins.Count; i++)
        {
            float s = i == world ? 1.25f + Mathf.Sin(Time.unscaledTime * 6f) * 0.12f : 0.9f;
            pins[i].rectTransform.localScale = Vector3.one * s;
            Outline o = pins[i].GetComponent<Outline>();
            if (o != null) o.effectColor = i == world ? Color.white : Color.black;
        }
    }
}
