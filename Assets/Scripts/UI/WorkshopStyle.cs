using TMPro;
using UnityEngine;

internal static class WorkshopStyle
{
    public const string Art = "TutorialWorkshop/";
    public static readonly Color Paper = new Color32(255, 250, 236, 255);
    public static readonly Color Ink = new Color32(41, 42, 37, 255);
    public static readonly Color Muted = new Color32(73, 61, 49, 255);
    public static readonly Color Tomato = new Color32(203, 67, 49, 255);
    public static readonly Color Headline = new Color32(142, 45, 33, 255);
    public static readonly Color Border = new Color32(80, 71, 57, 255);
    public static readonly Color Rule = new Color32(212, 193, 166, 255);
    public static readonly Color PanelShadow = new Color32(39, 38, 28, 80);

    public static TMP_FontAsset LoadHeading() => Resources.Load<TMP_FontAsset>(Art + "Workshop Headline");
}
