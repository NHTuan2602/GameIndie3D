using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Chia sẻ kiểu chữ của từng cảnh và co giãn theo tỉ lệ màn hình.
public static class SurvivalUI
{
    public static readonly Color Gold = new Color32(235, 196, 128, 255);
    public static readonly Color Ink = new Color32(15, 23, 25, 250);

    public static RectTransform CanvasRoot(string name, int order)
    {
        var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1600, 900);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        return (RectTransform)root.transform;
    }

    static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(x, y);
        rect.anchorMax = new Vector2(x + w, y + h);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    public static Image Panel(Transform parent, string name, Color color, float x, float y, float w, float h)
    {
        var image = Box(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    public static TextMeshProUGUI Label(Transform parent, TMP_FontAsset font, float size,
        float x, float y, float w, float h, string text = "")
    {
        var label = Box(parent, "Text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null) label.font = font;
        label.fontSize = size;
        label.fontSizeMax = size;
        label.fontSizeMin = Mathf.Min(15f, size);
        label.enableAutoSizing = true;
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        label.color = new Color32(238, 236, 222, 255);
        label.text = text;
        return label;
    }

    public static GameObject Show(TMP_FontAsset font, string heading, string title, string text,
        string first, Action accept, string second = null, Action decline = null)
    {
        var root = CanvasRoot("Survival dialogue", 800);
        var dim = Panel(root, "Backdrop", new Color(0.01f, 0.02f, 0.025f, 0.83f), 0, 0, 1, 1);
        dim.raycastTarget = true;
        var card = Panel(root, "Page", Ink, .17f, .15f, .66f, .70f).transform;
        Panel(card, "Rule", Gold, 0, .992f, 1, .008f);
        Label(card, font, 20, .06f, .85f, .88f, .08f, heading).color = Gold;
        Label(card, font, 40, .06f, .70f, .88f, .14f, title).fontStyle = FontStyles.Bold;
        Label(card, font, 25, .06f, .265f, .88f, .415f, text);
        bool closed = false;

        void Option(string caption, Action action, float left, float width)
        {
            var image = Panel(card, "Choice", Color.white, left, .07f, width, .135f);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            var colors = button.colors;
            colors.normalColor = new Color32(47, 65, 65, 255);
            colors.highlightedColor = colors.selectedColor = new Color32(92, 91, 62, 255);
            colors.pressedColor = new Color32(111, 86, 50, 255);
            button.colors = colors;
            Label(image.transform, font, 23, .035f, .05f, .93f, .9f, caption).alignment = TextAlignmentOptions.Center;
            button.onClick.AddListener(() =>
            {
                if (closed) return;
                closed = true;
                root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(root.gameObject);
                action?.Invoke();
            });
        }

        Option(first, accept, .06f, second == null ? .88f : .43f);
        if (second != null) Option(second, decline, .51f, .43f);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        return root.gameObject;
    }
}
