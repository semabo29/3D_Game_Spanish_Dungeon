using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

// Piezas de interfaz construidas por código (textos, paneles, botones y estrellas)
public static class UiKit
{
    public static Canvas MakeCanvas(string name, int order, out RectTransform root)
    {
        GameObject go = new GameObject(name);
        Canvas c = go.AddComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        CanvasScaler sc = go.AddComponent<CanvasScaler>();
        sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        sc.referenceResolution = new Vector2(1920, 1080);
        sc.matchWidthOrHeight = 0.5f;
        go.AddComponent<GraphicRaycaster>();
        root = (RectTransform)go.transform;
        return c;
    }

    public static RectTransform Rect(string name, Transform parent, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.anchoredPosition = pos;
        r.sizeDelta = size;
        return r;
    }

    public static Image Panel(string name, Transform parent, Vector2 pos, Vector2 size, Color color, Color? border = null)
    {
        RectTransform r = Rect(name, parent, pos, size);
        Image img = r.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        if (border.HasValue)
        {
            Outline o = r.gameObject.AddComponent<Outline>();
            o.effectColor = border.Value;
            o.effectDistance = new Vector2(4f, -4f);
        }
        return img;
    }

    public static Image FullScreen(string name, Transform parent, Color color)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform r = (RectTransform)go.transform;
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        Image img = go.AddComponent<Image>();
        img.color = color;
        return img;
    }

    public static TextMeshProUGUI Text(string name, Transform parent, string text, Vector2 pos, float size, Color color, FontStyles style = FontStyles.Bold, float width = 1200f)
    {
        RectTransform r = Rect(name, parent, pos, new Vector2(width, size * 1.6f));
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.fontStyle = style;
        t.alignment = TextAlignmentOptions.Center;
        t.raycastTarget = false;
        t.enableWordWrapping = false;
        if (r.gameObject.activeInHierarchy)
        {
            t.outlineWidth = 0.18f;
            t.outlineColor = new Color32(0, 0, 0, 255);
        }
        return t;
    }

    public static Button Button(string name, Transform parent, string label, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction action, int order = 0, bool danger = false, bool fx = true)
    {
        RectTransform r = Rect(name, parent, pos, size);
        Image img = r.gameObject.AddComponent<Image>();
        img.color = MenuButtonFx.Red;
        Button b = r.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.onClick.AddListener(action);
        TextMeshProUGUI t = Text("Texto", r, label, Vector2.zero, 30f, Color.white, FontStyles.Bold, size.x);
        t.rectTransform.sizeDelta = size;
        if (fx)
        {
            MenuButtonFx f = r.gameObject.AddComponent<MenuButtonFx>();
            f.order = order;
            f.danger = danger;
        }
        else
        {
            if (danger) img.color = MenuButtonFx.RedDark;
            Outline o = r.gameObject.AddComponent<Outline>();
            o.effectColor = MenuButtonFx.Gold;
            o.effectDistance = new Vector2(3f, -3f);
        }
        return b;
    }

    // ---------- Estrellas ----------

    private static readonly string[] StarRows =
    {
        ".....##.....",
        ".....##.....",
        "....####....",
        "....####....",
        "############",
        ".##########.",
        "..########..",
        "...######...",
        "...######...",
        "..###..###..",
        "..##....##..",
        ".##......##.",
    };

    public static Sprite StarSprite(bool full)
    {
        Dictionary<char, Color> pal = new Dictionary<char, Color>
        {
            { '#', full ? new Color(1f, 0.82f, 0.1f) : new Color(0.25f, 0.22f, 0.3f, 0.9f) },
            { '.', new Color(0, 0, 0, 0) },
        };
        return PixelArt.Make(full ? "estrella_llena" : "estrella_vacia", StarRows, pal);
    }

    public static Image Star(string name, Transform parent, Vector2 pos, float size, bool full)
    {
        RectTransform r = Rect(name, parent, pos, new Vector2(size, size));
        Image img = r.gameObject.AddComponent<Image>();
        img.sprite = StarSprite(full);
        img.preserveAspect = true;
        img.raycastTarget = false;
        return img;
    }

    public static void SetStar(Image img, bool full)
    {
        if (img != null) img.sprite = StarSprite(full);
    }
}
