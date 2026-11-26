using UnityEngine;
using UnityEngine.UI;

internal static class WorkshopSkin
{
    private static Sprite buttonShape, paperShape, glintShape;

    internal static void Button(Image image)
    {
        if (buttonShape == null) buttonShape = MakeShape("Скруглённая кнопка", true);
        Apply(image, buttonShape);
    }

    internal static void Sheet(Image image)
    {
        if (paperShape == null) paperShape = MakeShape("Край бумаги", false);
        Apply(image, paperShape);
    }

    internal static Image HoneyFrame(RectTransform button, bool hoverOnly = false, bool pale = false)
    {
        var frame = Overlay(button, hoverOnly ? "Медовый контур" : "Медовая рамка");
        frame.sprite = hoverOnly ? Resources.Load<Sprite>(WorkshopStyle.Art + "Frames/" + (pale ? "HoneyRimPale" : "HoneyRim"))
            : ButtonFrame(pale);
        frame.type = Image.Type.Sliced;
        frame.fillCenter = false;
        var rect = frame.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(0, hoverOnly ? 0 : -7f);
        rect.offsetMax = Vector2.zero;
        var feedback = button.GetComponent<WorkshopButtonFeedback>();
        if (hoverOnly)
        {
            feedback.SetHoverArt(frame, false);
            return frame;
        }

        var shine = Overlay(button, "Блик");
        if (glintShape == null) glintShape = MakeGlint();
        shine.sprite = glintShape;
        var highlight = shine.rectTransform;
        highlight.anchorMin = highlight.anchorMax = highlight.pivot = new Vector2(0, 1);
        highlight.sizeDelta = new Vector2(23, 6);
        highlight.anchoredPosition = new Vector2(8, -3);
        feedback.SetHoverArt(shine, true);
        return frame;
    }

    private static Sprite amberFrame, paleFrame;

    internal static Sprite ButtonFrame(bool pale)
    {
        if (pale) return paleFrame ??= Resources.Load<Sprite>(WorkshopStyle.Art + "Frames/HoneyFramePale");
        return amberFrame ??= Resources.Load<Sprite>(WorkshopStyle.Art + "Frames/HoneyFrame");
    }

    private static Image Overlay(RectTransform parent, string name)
    {
        var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        image.transform.SetParent(parent, false);
        image.raycastTarget = false;
        return image;
    }

    private static void Apply(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
    }

    private static Sprite MakeShape(string name, bool isButton)
    {
        const int width = 96, height = 48;
        var pixels = new Color32[width * height];
        float radius = isButton ? 10 : 9;
        float wave = isButton ? 0f : .9f;
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float nx = x / (width - 1f);
            float ny = y / (height - 1f);
            // Небольшой изгиб верхней и нижней кромки. Девять срезов сохраняют углы.
            float dy = y - (height - 1f) * .5f + wave * Mathf.Sin(nx * 14.1f + ny * 2.6f);
            float dx = x - (width - 1f) * .5f + wave * .5f * Mathf.Sin(ny * 8.9f);
            Vector2 edge = new Vector2(Mathf.Abs(dx) - (width * .5f - (isButton ? .5f : 2) - radius),
                Mathf.Abs(dy) - (height * .5f - (isButton ? .5f : 3) - radius));
            float distance = new Vector2(Mathf.Max(edge.x, 0), Mathf.Max(edge.y, 0)).magnitude +
                Mathf.Min(Mathf.Max(edge.x, edge.y), 0) - radius;
            float luminance = isButton ? Mathf.Lerp(.91f, 1f, ny) : 1f;
            float bevel = Mathf.Lerp(.89f, 1f, Mathf.Clamp01(-distance * .65f));
            byte shade = (byte)Mathf.RoundToInt(255 * luminance * Mathf.Lerp(1, bevel, 1 - ny));
            pixels[y * width + x] = new Color32(shade, shade, shade,
                (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(.65f - distance)));
        }
        return MakeSprite(name, width, height, pixels, new Vector4(20, 13, 20, 13));
    }

    private static Sprite MakeGlint()
    {
        const int width = 72, height = 18;
        var pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float line = Mathf.Pow((x - 26) / 24f, 2) + Mathf.Pow((y - 9 - x * .065f) / 4f, 2);
            float dot = Mathf.Pow((x - 61) / 6f, 2) + Mathf.Pow((y - 12) / 3.2f, 2);
            float alpha = Mathf.Clamp01(2 - 2 * Mathf.Min(line, dot));
            pixels[y * width + x] = new Color32(255, 249, 219, (byte)(210 * alpha));
        }
        return MakeSprite("Свет на глазури", width, height, pixels, Vector4.zero);
    }

    private static Sprite MakeSprite(string name, int width, int height, Color32[] pixels, Vector4 border)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
        {
            name = name,
            hideFlags = HideFlags.HideAndDontSave,
            wrapMode = TextureWrapMode.Clamp
        };
        texture.SetPixels32(pixels);
        texture.Apply(false, true);
        var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), Vector2.one * .5f,
            100, 0, SpriteMeshType.FullRect, border);
        sprite.name = name;
        sprite.hideFlags = HideFlags.HideAndDontSave;
        return sprite;
    }
}
