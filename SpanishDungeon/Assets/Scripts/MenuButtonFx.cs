using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

// Botones con vida, como en los menús de los juegos de consola: entran escalonados con rebote,
// el seleccionado crece, se balancea y lleva dos rombos dorados a los lados. El ratón y el
// teclado/mando comparten la misma selección.
[RequireComponent(typeof(Button))]
public class MenuButtonFx : MonoBehaviour, IPointerEnterHandler, ISelectHandler, IDeselectHandler, IPointerDownHandler
{
    public static readonly Color Red = new Color(0.78f, 0.06f, 0.18f);
    public static readonly Color RedDark = new Color(0.5f, 0.02f, 0.1f);
    public static readonly Color Gold = new Color(1f, 0.77f, 0.05f);

    public int order;
    public bool danger;   // botones de salir: un rojo más oscuro

    private Button button;
    private Image image;
    private Outline outline;
    private Graphic label;
    private RectTransform rt;
    private RectTransform leftGem, rightGem;
    private CanvasGroup group;
    private float appear;      // 0..1 animación de entrada
    private float hover;       // 0..1
    private float press;
    private bool selected;
    private Vector3 baseScale = Vector3.one;
    private bool styled;

    // Decora todos los botones de un panel (los de los menús modales ya tienen su estilo)
    public static void Decorate(GameObject panel, bool selectFirst)
    {
        if (panel == null) return;
        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        System.Array.Sort(buttons, (a, b) =>
            ((RectTransform)b.transform).anchoredPosition.y.CompareTo(((RectTransform)a.transform).anchoredPosition.y));
        int i = 0;
        foreach (Button b in buttons)
        {
            MenuButtonFx fx = b.GetComponent<MenuButtonFx>();
            if (fx == null) fx = b.gameObject.AddComponent<MenuButtonFx>();
            fx.order = i++;
            string n = (b.name + " " + LabelOf(b)).ToLowerInvariant();
            fx.danger = n.Contains("salir") || n.Contains("menú") || n.Contains("menu");
        }
        if (selectFirst && buttons.Length > 0) SelectLater(buttons[0].gameObject);
    }

    private static string LabelOf(Button b)
    {
        TMP_Text t = b.GetComponentInChildren<TMP_Text>(true);
        if (t != null) return t.text;
        Text l = b.GetComponentInChildren<Text>(true);
        return l != null ? l.text : "";
    }

    // Selecciona el primer botón visible (el de más arriba) de un panel
    public static void SelectFirst(GameObject panel)
    {
        if (panel == null) return;
        Button best = null;
        foreach (Button b in panel.GetComponentsInChildren<Button>(false))
        {
            if (!b.interactable) continue;
            if (best == null || ((RectTransform)b.transform).anchoredPosition.y > ((RectTransform)best.transform).anchoredPosition.y) best = b;
        }
        if (best != null) SelectLater(best.gameObject);
    }

    public static void SelectLater(GameObject go)
    {
        if (go == null) return;
        MenuButtonFx fx = go.GetComponent<MenuButtonFx>();
        if (fx != null) fx.wantSelect = true;
        else if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(go);
    }

    private bool wantSelect;

    void Awake()
    {
        button = GetComponent<Button>();
        image = GetComponent<Image>();
        rt = (RectTransform)transform;
        baseScale = rt.localScale == Vector3.zero ? Vector3.one : rt.localScale;
        group = GetComponent<CanvasGroup>();
        if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        TMP_Text t = GetComponentInChildren<TMP_Text>(true);
        label = t != null ? (Graphic)t : GetComponentInChildren<Text>(true);
    }

    void Start()
    {
        Style();
    }

    private void Style()
    {
        if (styled) return;
        styled = true;
        // Nosotros pintamos los estados: sin el tinte por defecto de Unity
        button.transition = Selectable.Transition.None;
        if (image != null)
        {
            image.color = danger ? RedDark : Red;
            outline = GetComponent<Outline>();
            if (outline == null) outline = gameObject.AddComponent<Outline>();
            outline.effectColor = Gold;
            outline.effectDistance = new Vector2(3f, -3f);
            Shadow sh = gameObject.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.55f);
            sh.effectDistance = new Vector2(5f, -7f);
        }
        if (label != null) label.color = Color.white;

        leftGem = Gem("RomboIzq", new Vector2(0f, 0.5f), new Vector2(-26f, 0f));
        rightGem = Gem("RomboDer", new Vector2(1f, 0.5f), new Vector2(26f, 0f));
    }

    private RectTransform Gem(string name, Vector2 anchor, Vector2 pos)
    {
        GameObject g = new GameObject(name, typeof(RectTransform));
        g.transform.SetParent(transform, false);
        RectTransform r = (RectTransform)g.transform;
        r.anchorMin = r.anchorMax = anchor;
        r.pivot = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = new Vector2(18f, 18f);
        r.localRotation = Quaternion.Euler(0f, 0f, 45f);
        Image img = g.AddComponent<Image>();
        img.color = Gold;
        img.raycastTarget = false;
        r.localScale = Vector3.zero;
        return r;
    }

    void OnEnable()
    {
        // Cada vez que aparece el panel, los botones vuelven a entrar escalonados
        appear = -order * 0.07f;
        hover = 0f;
        if (group != null) group.alpha = 0f;
        rt.localScale = Vector3.zero;
    }

    void OnDisable()
    {
        rt.localScale = baseScale;
        if (group != null) group.alpha = 1f;
        selected = false;
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (ModalMenu.IsOpen || !button.interactable) return;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    public void OnSelect(BaseEventData e)
    {
        if (!selected && appear >= 1f) Sfx.Play(SfxType.Blip, 0.45f, 1.1f + order * 0.04f, true);
        selected = true;
    }

    public void OnDeselect(BaseEventData e) => selected = false;

    public void OnPointerDown(PointerEventData e) => press = 1f;

    void Update()
    {
        float dt = Time.unscaledDeltaTime;

        if (wantSelect && appear > 0.2f && EventSystem.current != null)
        {
            wantSelect = false;
            EventSystem.current.SetSelectedGameObject(gameObject);
        }

        // Al pulsar Enter/Espacio con este botón seleccionado, pequeño "clic" visual
        if (selected && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.JoystickButton0)))
            press = 1f;

        appear = Mathf.Min(1f, appear + dt * 3.2f);
        float a = Mathf.Clamp01(appear);
        float pop = EaseOutBack(a);
        hover = Mathf.MoveTowards(hover, selected ? 1f : 0f, dt * 7f);
        press = Mathf.MoveTowards(press, 0f, dt * 5f);

        bool still = GameSettings.ReduceMotion;
        float wobble = still ? 0f : Mathf.Sin(Time.unscaledTime * 5f) * 1.6f * hover;
        float s = pop * (1f + hover * 0.09f - press * 0.08f);
        rt.localScale = baseScale * s;
        rt.localRotation = Quaternion.Euler(0f, 0f, wobble + (1f - a) * 8f);
        if (group != null) group.alpha = a;

        if (image != null)
        {
            Color baseCol = danger ? RedDark : Red;
            image.color = Color.Lerp(baseCol, Gold, hover * 0.9f);
        }
        if (label != null) label.color = Color.Lerp(Color.white, RedDark, hover);
        if (outline != null)
        {
            float glow = still ? 1f : 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
            outline.effectColor = Color.Lerp(Gold, Color.white, hover * glow);
            outline.effectDistance = Vector2.one * Mathf.Lerp(3f, 5f, hover) * new Vector2(1f, -1f);
        }

        float gem = hover * (1f + (still ? 0f : Mathf.Sin(Time.unscaledTime * 8f) * 0.15f));
        float slide = still ? 0f : Mathf.Sin(Time.unscaledTime * 6f) * 5f;
        if (leftGem != null)
        {
            leftGem.localScale = Vector3.one * gem;
            leftGem.anchoredPosition = new Vector2(-26f - slide, 0f);
        }
        if (rightGem != null)
        {
            rightGem.localScale = Vector3.one * gem;
            rightGem.anchoredPosition = new Vector2(26f + slide, 0f);
        }
    }

    private static float EaseOutBack(float x)
    {
        if (x <= 0f) return 0f;
        if (x >= 1f) return 1f;
        const float c1 = 1.70158f, c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3) + c1 * Mathf.Pow(x - 1f, 2);
    }
}
