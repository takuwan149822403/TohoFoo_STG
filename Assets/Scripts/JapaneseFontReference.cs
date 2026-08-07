using UnityEngine;

[CreateAssetMenu(
    fileName = "JapaneseFontReference",
    menuName = "Game/Japanese Font Reference")]
public sealed class JapaneseFontReference : ScriptableObject
{
    private const string ResourcePath = "JapaneseFontReference";

    [SerializeField] private Font font;
    [SerializeField] private Font displayFont;

    private static Font cachedFont;
    private static Font cachedDisplayFont;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetCache()
    {
        cachedFont = null;
        cachedDisplayFont = null;
    }

    public static Font Get(int size)
    {
        if (cachedFont != null)
        {
            return cachedFont;
        }

        JapaneseFontReference reference =
            Resources.Load<JapaneseFontReference>(ResourcePath);
        if (reference != null && reference.font != null)
        {
            cachedFont = reference.font;
            return cachedFont;
        }

        cachedFont = Font.CreateDynamicFontFromOSFont(
            new[]
            {
                "Noto Sans CJK JP",
                "Noto Sans JP",
                "Droid Sans Fallback",
                "Yu Gothic UI",
                "Meiryo"
            },
            size);

        if (cachedFont == null)
        {
            cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        return cachedFont;
    }

    public static void ApplyTo(TextMesh textMesh)
    {
        ApplyFont(textMesh, Get(textMesh != null ? textMesh.fontSize : 16));
    }

    public static Font GetDisplay(int size)
    {
        if (cachedDisplayFont != null)
        {
            return cachedDisplayFont;
        }

        JapaneseFontReference reference =
            Resources.Load<JapaneseFontReference>(ResourcePath);
        if (reference != null && reference.displayFont != null)
        {
            cachedDisplayFont = reference.displayFont;
            return cachedDisplayFont;
        }

        cachedDisplayFont = Font.CreateDynamicFontFromOSFont(
            new[]
            {
                "Noto Serif CJK JP",
                "Yu Mincho",
                "Hiragino Mincho ProN",
                "MS Mincho"
            },
            size);

        if (cachedDisplayFont == null)
        {
            cachedDisplayFont = Get(size);
        }

        return cachedDisplayFont;
    }

    public static void ApplyDisplayTo(TextMesh textMesh)
    {
        ApplyFont(textMesh, GetDisplay(textMesh != null ? textMesh.fontSize : 16));
    }

    private static void ApplyFont(TextMesh textMesh, Font targetFont)
    {
        if (textMesh == null)
        {
            return;
        }

        if (targetFont == null)
        {
            return;
        }

        textMesh.font = targetFont;
        targetFont.RequestCharactersInTexture(
            textMesh.text ?? string.Empty,
            textMesh.fontSize,
            textMesh.fontStyle);

        MeshRenderer renderer = textMesh.GetComponent<MeshRenderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = targetFont.material;
        }
    }
}
