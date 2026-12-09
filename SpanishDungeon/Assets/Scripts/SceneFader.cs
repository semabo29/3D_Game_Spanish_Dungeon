using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

// Transición entre escenas: un telón de franjas rojas y amarillas que cae, se carga la escena
// y se recoge hacia arriba. Funciona con el juego en pausa (tiempo sin escalar).
public class SceneFader : MonoBehaviour
{
    private static SceneFader instance;
    private const int Bars = 14;
    private RectTransform[] bars;
    private bool busy;

    public static bool Busy => instance != null && instance.busy;

    public static void Load(string scene)
    {
        if (instance == null)
        {
            GameObject go = new GameObject("SceneFader");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<SceneFader>();
            instance.Build();
        }
        if (instance.busy) return;
        instance.StartCoroutine(instance.Run(scene));
    }

    private void Build()
    {
        Canvas c = gameObject.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = 2000;
        CanvasScaler sc = gameObject.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        gameObject.AddComponent<GraphicRaycaster>();

        bars = new RectTransform[Bars];
        for (int i = 0; i < Bars; i++)
        {
            GameObject g = new GameObject("Franja" + i, typeof(RectTransform));
            g.transform.SetParent(transform, false);
            RectTransform r = (RectTransform)g.transform;
            // Franjas verticales que cubren toda la pantalla (un poco solapadas)
            r.anchorMin = new Vector2(i / (float)Bars, 0f);
            r.anchorMax = new Vector2((i + 1) / (float)Bars, 1f);
            r.offsetMin = new Vector2(-2f, 0f);
            r.offsetMax = new Vector2(2f, 0f);
            r.pivot = new Vector2(0.5f, 1f);
            Image img = g.AddComponent<Image>();
            img.color = i % 2 == 0 ? new Color(0.78f, 0.06f, 0.18f) : new Color(1f, 0.77f, 0.05f);
            img.raycastTarget = true; // bloquea clics durante la transición
            r.localScale = new Vector3(1f, 0f, 1f);
            bars[i] = r;
        }
        SetVisible(false);
    }

    private void SetVisible(bool on)
    {
        foreach (RectTransform r in bars) r.gameObject.SetActive(on);
    }

    private IEnumerator Run(string scene)
    {
        busy = true;
        SetVisible(true);
        Sfx.Play(SfxType.Whoosh, 0.6f, 1f, true);

        // Cae el telón (escalonado desde el centro)
        yield return Animate(true, 0.42f);

        AsyncOperation op = SceneManager.LoadSceneAsync(scene);
        while (op != null && !op.isDone) yield return null;
        yield return null;

        // Se recoge
        yield return Animate(false, 0.45f);
        SetVisible(false);
        busy = false;
    }

    private IEnumerator Animate(bool closing, float duration)
    {
        float t = 0f;
        float spread = 0.35f;
        while (t < duration + spread * duration)
        {
            t += Time.unscaledDeltaTime;
            for (int i = 0; i < Bars; i++)
            {
                float center = Mathf.Abs(i - (Bars - 1) / 2f) / (Bars / 2f);
                float delay = center * spread * duration;
                float k = Mathf.Clamp01((t - delay) / duration);
                k = k * k * (3f - 2f * k);
                float y = closing ? k : 1f - k;
                bars[i].pivot = new Vector2(0.5f, closing ? 1f : 0f);
                bars[i].localScale = new Vector3(1f, y, 1f);
            }
            yield return null;
        }
    }
}
