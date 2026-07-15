using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class SoloBilliardsUi
{
    public static RectTransform CreateNode(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.localScale = Vector3.one;
        return rect;
    }

    public static RectTransform Stretch(RectTransform rect, Vector2 offsetMin, Vector2 offsetMax)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = offsetMin;
        rect.offsetMax = offsetMax;
        rect.pivot = new Vector2(0.5f, 0.5f);
        return rect;
    }

    public static RectTransform Anchor(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 size, Vector2 anchoredPosition)
    {
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.sizeDelta = size;
        rect.anchoredPosition = anchoredPosition;
        return rect;
    }

    public static Image AddImage(RectTransform rect, Color color, Sprite sprite = null)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite ?? SoloBilliardsTheme.GetRoundedSprite();
        image.type = Image.Type.Sliced;
        image.raycastTarget = true;
        return image;
    }

    public static RawImage AddRawImage(RectTransform rect, Texture texture, Color color)
    {
        var rawImage = rect.gameObject.AddComponent<RawImage>();
        rawImage.texture = texture;
        rawImage.color = color;
        return rawImage;
    }

    public static RawImage AddAspectRawImage(RectTransform rect, Texture texture, Color color, float aspectRatio, AspectRatioFitter.AspectMode aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent)
    {
        var rawImage = AddRawImage(rect, texture, color);
        var fitter = rect.gameObject.AddComponent<AspectRatioFitter>();
        fitter.aspectMode = aspectMode;
        fitter.aspectRatio = Mathf.Max(0.01f, aspectRatio);
        return rawImage;
    }

    public static Text AddText(RectTransform rect, string value, int fontSize, TextAnchor anchor, Color color, FontStyle style = FontStyle.Normal)
    {
        var text = rect.gameObject.AddComponent<Text>();
        text.font = SoloBilliardsTheme.GetFont();
        text.fontSize = fontSize;
        text.color = color;
        text.alignment = anchor;
        text.fontStyle = style;
        text.text = value;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    public static Button AddButton(RectTransform rect, UnityAction onClick)
    {
        var button = rect.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1f, 1f, 1f, 0.94f);
        colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 0.88f);
        colors.selectedColor = Color.white;
        colors.fadeDuration = 0.06f;
        button.colors = colors;
        button.onClick.AddListener(onClick);
        return button;
    }

    public static Button CreateTextButton(Transform parent, string name, string label, Color bg, Color fg, int fontSize, UnityAction onClick)
    {
        var rect = CreateNode(name, parent);
        AddImage(rect, bg);
        var button = AddButton(rect, onClick);

        var labelRect = CreateNode("Label", rect);
        Stretch(labelRect, Vector2.zero, Vector2.zero);
        AddText(labelRect, label, fontSize, TextAnchor.MiddleCenter, fg, FontStyle.Bold);
        return button;
    }

    public static SoloBilliardsGestureRelay AddGestureRelay(RectTransform rect)
    {
        var relay = rect.gameObject.AddComponent<SoloBilliardsGestureRelay>();
        if (rect.GetComponent<Image>() == null)
        {
            AddImage(rect, new Color(1f, 1f, 1f, 0.001f), SoloBilliardsTheme.GetRoundedSprite());
        }

        return relay;
    }

    public static Outline AddOutline(Graphic graphic, Color color, Vector2 distance)
    {
        var outline = graphic.gameObject.AddComponent<Outline>();
        outline.effectColor = color;
        outline.effectDistance = distance;
        return outline;
    }

    public static Shadow AddShadow(Graphic graphic, Color color, Vector2 distance)
    {
        var shadow = graphic.gameObject.AddComponent<Shadow>();
        shadow.effectColor = color;
        shadow.effectDistance = distance;
        return shadow;
    }
}
