using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

// Un nivel de La Vuelta a España: cronómetro con las estrellas que aún puedes conseguir y,
// al llegar a la salida, la pantalla de "¡Nivel superado!" con las estrellas, el tiempo y el récord.
public class LevelRunner : MonoBehaviour
{
    public static LevelRunner Instance { get; private set; }

    private float time;
    private bool running;
    private bool finished;
    private RectTransform root;
    private TextMeshProUGUI timerText;
    private TextMeshProUGUI levelText;
    private TextMeshProUGUI nextText;
    private Image[] hudStars = new Image[3];
    private int shownStars = 3;

    public float Elapsed => time;
    public bool Finished => finished;
    public bool GotJamon { get; private set; }
    private TextMeshProUGUI jamonText;
    private bool hasGhost, ghostAnnounced;
    private bool medal, newMedal;

    public void TakeJamon()
    {
        GotJamon = true;
        if (jamonText != null) { jamonText.text = "JAMÓN: ¡EN EL ZURRÓN!"; jamonText.color = new Color(1f, 0.75f, 0.35f); }
        if (GameHUD.Instance != null) GameHUD.Instance.ShowToast("¡Jamón de bellota! Llévalo hasta la meta", new Color(1f, 0.75f, 0.35f), 2f);
    }

    public static LevelRunner Create()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("LevelRunner");
        return go.AddComponent<LevelRunner>();
    }

    void Awake()
    {
        Instance = this;
        BuildHud();
        Ghost.ResetRecording();
        hasGhost = Ghost.Spawn(Campaign.WorldIndex, Campaign.LevelIndex) != null;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void BuildHud()
    {
        UiKit.MakeCanvas("LevelHud", 40, out root);
        Campaign.Level lv = Campaign.Current;
        RectTransform pill = UiKit.Rect("Crono", root, Vector2.zero, new Vector2(560f, 96f));
        pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 1f);
        pill.anchoredPosition = new Vector2(0f, -66f);
        Image bg = pill.gameObject.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.03f, 0.08f, 0.6f);
        bg.raycastTarget = false;
        Outline o = pill.gameObject.AddComponent<Outline>();
        o.effectColor = new Color(Campaign.CurrentWorld.color.r, Campaign.CurrentWorld.color.g, Campaign.CurrentWorld.color.b, 0.8f);
        o.effectDistance = new Vector2(3f, -3f);

        levelText = UiKit.Text("Nivel", pill, Campaign.CurrentCode + "  ·  " + lv.name.ToUpperInvariant(), new Vector2(0f, 26f), 22f, new Color(1f, 0.9f, 0.6f), FontStyles.Bold, 540f);
        timerText = UiKit.Text("Tiempo", pill, "0:00.0", new Vector2(-110f, -14f), 40f, Color.white, FontStyles.Bold, 220f);
        for (int i = 0; i < 3; i++) hudStars[i] = UiKit.Star("Estrella" + i, pill, new Vector2(40f + i * 44f, -14f), 38f, true);
        nextText = UiKit.Text("Objetivo", pill, "", new Vector2(220f, -14f), 20f, new Color(1f, 1f, 1f, 0.75f), FontStyles.Bold, 120f);
        bool hasSlot = !lv.IsBoss;
        bool had = hasSlot && Campaign.HasJamon(Campaign.WorldIndex, Campaign.LevelIndex);
        string jamonInfo = !hasSlot ? "" : had ? "   ·   Jamón: ya lo tienes" : "   ·   Jamón: escondido";
        jamonText = UiKit.Text("Reintentar", pill, "R: reintentar" + jamonInfo, new Vector2(0f, -62f), 16f, new Color(1f, 1f, 1f, 0.6f), FontStyles.Bold, 520f);
    }

    void Update()
    {
        if (finished) return;
        // El reloj corre mientras se puede jugar (no durante el montaje de la sala ni en pausa)
        running = !MapGenerator.InputLocked && !PlayerStats.GameEnded && Time.timeScale > 0f;
        if (running)
        {
            time += Time.deltaTime;
            Ghost.Record(time);
            if (hasGhost && !ghostAnnounced && time > 0.5f)
            {
                ghostAnnounced = true;
                if (GameHUD.Instance != null) GameHUD.Instance.ShowToast("El alma de tu récord corre contigo: ¡gánale!", new Color(0.75f, 0.9f, 1f), 1.8f);
            }
        }
        // Reintento rápido para ir a por las 3 estrellas
        if (running && Input.GetKeyDown(KeyCode.R) && !SceneFader.Busy)
        {
            if (GameHUD.Instance != null) GameHUD.Instance.ShowToast("¡OTRA VEZ!", new Color(1f, 0.85f, 0.3f), 1f);
            SceneFader.Load("SampleScene");
            finished = true;
            return;
        }

        Campaign.Level lv = Campaign.Current;
        timerText.text = Campaign.FormatTime(Mathf.Max(time, 0.01f));
        int stars = Campaign.StarsFor(lv, time);
        if (stars != shownStars)
        {
            shownStars = stars;
            for (int i = 0; i < 3; i++) UiKit.SetStar(hudStars[i], i < stars);
            if (stars < 3) Sfx.Play(SfxType.Blip, 0.5f, 0.6f, true);
            if (hudStars[stars] != null) StartCoroutine(Pop(hudStars[stars].rectTransform));
        }
        float limit = stars == 3 ? lv.par3 : stars == 2 ? lv.par2 : 0f;
        nextText.text = limit > 0f ? "<" + Campaign.FormatTime(limit) : "";
        // Últimos segundos para perder una estrella: el reloj se pone rojo y late
        bool hurry = limit > 0f && limit - time < 5f;
        timerText.color = hurry ? Color.Lerp(Color.white, new Color(1f, 0.3f, 0.25f), 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f)) : Color.white;
    }

    private IEnumerator Pop(RectTransform r)
    {
        for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
        {
            r.localScale = Vector3.one * (1f + Mathf.Sin(t / 0.3f * Mathf.PI) * 0.5f);
            yield return null;
        }
        r.localScale = Vector3.one;
    }

    // ---------- Fin del nivel ----------

    public void Complete(PlayerStats stats)
    {
        if (finished) return;
        finished = true;
        PlayerStats.MarkEnded();
        PlayerController pc = stats != null ? stats.GetComponent<PlayerController>() : null;
        if (pc != null) pc.enabled = false;
        if (stats != null && stats.TryGetComponent(out LimbRig rig)) rig.Cheer();

        int w = Campaign.WorldIndex, l = Campaign.LevelIndex;
        Campaign.Level lv = Campaign.Current;
        int stars = Campaign.StarsFor(lv, time);
        int before = Campaign.Stars(w, l);
        bool record = Campaign.Save(w, l, time, stars);
        medal = time <= Campaign.IndurainTime(lv);
        newMedal = medal && !Campaign.HasIndurain(w, l);
        if (medal) Campaign.SaveIndurain(w, l);
        if (record) { Ghost.Record(time + 0.05f); Ghost.SaveRecording(w, l); }
        bool newJamon = GotJamon && !Campaign.HasJamon(w, l);
        if (GotJamon) Campaign.SaveJamon(w, l);
        if (newJamon) Achievements.OnJamonBellota(Campaign.TotalJamones(), Campaign.MaxJamones());
        bool worldDone = lv.IsBoss && before == 0;
        Achievements.OnLevelComplete(stars, lv.IsBoss);

        MusicDirector.PlayVictory();
        GameFeel.Celebrate();
        StartCoroutine(Results(stars, record, worldDone));
    }

    private IEnumerator Results(int stars, bool record, bool worldDone)
    {
        yield return new WaitForSecondsRealtime(0.6f);
        Time.timeScale = 0f;

        Campaign.World world = Campaign.CurrentWorld;
        Campaign.Level lv = Campaign.Current;
        UiKit.MakeCanvas("Resultados", 1500, out RectTransform canvas);
        Image dim = UiKit.FullScreen("Oscuro", canvas, new Color(0f, 0f, 0f, 0f));

        RectTransform card = UiKit.Rect("Tarjeta", canvas, Vector2.zero, new Vector2(900f, 720f));
        Image cardBg = card.gameObject.AddComponent<Image>();
        cardBg.color = new Color(0.07f, 0.05f, 0.1f, 0.94f);
        Outline ol = card.gameObject.AddComponent<Outline>();
        ol.effectColor = world.color;
        ol.effectDistance = new Vector2(6f, -6f);
        // Franja de color de la zona
        UiKit.Panel("Franja", card, new Vector2(0f, 300f), new Vector2(900f, 120f), world.color);

        string title = lv.IsBoss ? (worldDone ? "¡ZONA CONQUISTADA!" : "¡JEFE DERROTADO!") : "¡NIVEL SUPERADO!";
        TextMeshProUGUI titleT = UiKit.Text("Titulo", card, title, new Vector2(0f, 300f), 64f, Color.white);
        UiKit.Text("Nivel", card, Campaign.CurrentCode + "  ·  " + lv.name, new Vector2(0f, 205f), 34f, new Color(1f, 0.88f, 0.55f));

        Image[] big = new Image[3];
        for (int i = 0; i < 3; i++)
        {
            big[i] = UiKit.Star("Estrella" + i, card, new Vector2((i - 1) * 170f, 70f + (i == 1 ? 24f : 0f)), i == 1 ? 170f : 140f, false);
        }

        TextMeshProUGUI timeT = UiKit.Text("Tiempo", card, "TIEMPO  " + Campaign.FormatTime(time), new Vector2(0f, -60f), 42f, Color.white);
        float best = Campaign.BestTime(Campaign.WorldIndex, Campaign.LevelIndex);
        TextMeshProUGUI bestT = UiKit.Text("Record", card, record ? "¡NUEVO RÉCORD!" : "Récord: " + Campaign.FormatTime(best), new Vector2(0f, -112f), 30f, record ? new Color(0.5f, 1f, 0.55f) : new Color(1f, 1f, 1f, 0.7f));
        if (!lv.IsBoss)
        {
            bool has = Campaign.HasJamon(Campaign.WorldIndex, Campaign.LevelIndex);
            UiKit.Text("Jamon", card, GotJamon ? "+ ¡JAMÓN DE BELLOTA!" : has ? "Jamón de bellota: ya era tuyo" : "Jamón de bellota: sigue escondido...", new Vector2(0f, -196f), 24f, GotJamon ? new Color(1f, 0.75f, 0.35f) : new Color(1f, 1f, 1f, 0.5f), FontStyles.Bold, 800f);
        }
        // Con las 3 estrellas se desvela el reto secreto
        bool showMedal = stars == 3 || Campaign.HasIndurain(Campaign.WorldIndex, Campaign.LevelIndex);
        UiKit.Text("Objetivos", card, (showMedal ? "<color=#7FE0FF>Medalla Induráin</color> " + Campaign.FormatTime(Campaign.IndurainTime(lv)) + "   ·   " : "")
            + "<color=#FFD21A>3 estrellas</color> " + Campaign.FormatTime(lv.par3) + "   ·   <color=#FFD21A>2 estrellas</color> " + Campaign.FormatTime(lv.par2) + (showMedal ? "" : "   ·   <color=#FFD21A>1</color> llegar a la meta"),
            new Vector2(0f, -158f), 24f, new Color(1f, 1f, 1f, 0.6f), FontStyles.Normal);

        // Botones
        bool hasNext = Campaign.Next(out int nw, out int nl);
        float y = -260f;
        Button first;
        if (hasNext)
        {
            first = UiKit.Button("Siguiente", card, "SIGUIENTE", new Vector2(-280f, y), new Vector2(250f, 70f), () => { if (SceneFader.Busy) return; Campaign.Start(nw, nl); SceneFader.Load("SampleScene"); }, 0);
            UiKit.Button("Repetir", card, "REPETIR", new Vector2(0f, y), new Vector2(250f, 70f), () => SceneFader.Load("SampleScene"), 1);
            UiKit.Button("Mapa", card, "MAPA", new Vector2(280f, y), new Vector2(250f, 70f), () => { Campaign.ReturnToMap = true; SceneFader.Load("MenuPrincipal"); }, 2, true);
        }
        else
        {
            first = UiKit.Button("Mapa", card, "MAPA", new Vector2(-150f, y), new Vector2(270f, 70f), () => { Campaign.ReturnToMap = true; SceneFader.Load("MenuPrincipal"); }, 0);
            UiKit.Button("Repetir", card, "REPETIR", new Vector2(150f, y), new Vector2(270f, 70f), () => SceneFader.Load("SampleScene"), 1);
        }
        if (UnityEngine.EventSystems.EventSystem.current == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<UnityEngine.EventSystems.EventSystem>();
            es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
        }
        MenuButtonFx.SelectLater(first.gameObject);

        // Entrada: la tarjeta cae con rebote
        for (float t = 0f; t < 0.45f; t += Time.unscaledDeltaTime)
        {
            float k = t / 0.45f;
            dim.color = new Color(0f, 0f, 0f, 0.55f * k);
            float e = 1f + 2.70158f * Mathf.Pow(k - 1f, 3) + 1.70158f * Mathf.Pow(k - 1f, 2);
            card.anchoredPosition = new Vector2(0f, Mathf.Lerp(900f, 0f, e));
            yield return null;
        }
        card.anchoredPosition = Vector2.zero;

        // Las estrellas aparecen una a una
        for (int i = 0; i < 3; i++)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            bool got = i < stars;
            UiKit.SetStar(big[i], got);
            RectTransform r = big[i].rectTransform;
            if (got)
            {
                Sfx.Play(SfxType.Combo, 0.8f, 1f + i * 0.15f, true);
                for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
                {
                    r.localScale = Vector3.one * (1f + Mathf.Sin(t / 0.3f * Mathf.PI) * 0.45f);
                    r.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 40f) * 10f * (1f - t / 0.3f));
                    yield return null;
                }
                r.localScale = Vector3.one;
                r.localRotation = Quaternion.identity;
            }
            else Sfx.Play(SfxType.Blip, 0.4f, 0.5f, true);
        }
        if (record) Sfx.Play(SfxType.Achievement, 0.8f, 1.2f, true);

        // Medalla Induráin: un rombo azul que cae girando junto a las estrellas
        if (medal)
        {
            yield return new WaitForSecondsRealtime(0.3f);
            Image m = UiKit.Panel("Medalla", card, new Vector2(330f, 80f), new Vector2(96f, 96f), new Color(0.35f, 0.75f, 1f), new Color(1f, 1f, 1f));
            UiKit.Panel("MedallaDentro", m.rectTransform, Vector2.zero, new Vector2(60f, 60f), new Color(1f, 0.85f, 0.3f));
            TextMeshProUGUI mt = UiKit.Text("MedallaTxt", card, newMedal ? "¡MEDALLA\nINDURÁIN!" : "MEDALLA\nINDURÁIN", new Vector2(330f, -10f), 22f, new Color(0.6f, 0.9f, 1f), FontStyles.Bold, 220f);
            Sfx.Play(SfxType.Achievement, 0.9f, 1.5f, true);
            RectTransform mr = m.rectTransform;
            for (float t = 0f; t < 0.5f; t += Time.unscaledDeltaTime)
            {
                float k = t / 0.5f;
                mr.localScale = Vector3.one * (k < 0.6f ? k / 0.6f * 1.3f : Mathf.Lerp(1.3f, 1f, (k - 0.6f) / 0.4f));
                mr.localRotation = Quaternion.Euler(0f, 0f, 45f + (1f - k) * 360f);
                yield return null;
            }
            mr.localScale = Vector3.one;
            mr.localRotation = Quaternion.Euler(0f, 0f, 45f);
            if (newMedal) Achievements.OnIndurain();
        }

        // Brillo continuo en el título
        while (titleT != null)
        {
            titleT.rectTransform.localScale = Vector3.one * (1f + Mathf.Sin(Time.unscaledTime * 3f) * 0.03f);
            if (record && bestT != null) bestT.color = Color.Lerp(new Color(0.5f, 1f, 0.55f), Color.white, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
            yield return null;
        }
    }
}
