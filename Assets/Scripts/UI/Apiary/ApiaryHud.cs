using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static WorkshopStyle;

public sealed class ApiaryHud : MonoBehaviour
{
    [SerializeField] private Camera gameCamera;
    [SerializeField] private FlowerBed[] beds = new FlowerBed[0];

    private static readonly Color SheetInset = new Color32(255, 244, 219, 255);
    private static readonly Color Track = new Color32(235, 221, 196, 255);
    private static readonly Color Green = new Color32(82, 139, 67, 255);
    private static readonly Color Yellow = new Color32(205, 149, 42, 255);
    private static readonly Color Red = new Color32(184, 76, 57, 255);
    private static readonly Color Honey = new Color32(213, 151, 58, 255);

    private static readonly Color MapTrack = new Color32(37, 43, 29, 232);
    private static readonly Color MapHoney = new Color32(255, 191, 79, 255);

    private sealed class WorldMarker
    {
        public FlowerBed Bed;
        public HoneyHive Hive;
        public RectTransform Root;
        public RectTransform Track;
        public TextMeshProUGUI Status;
        public RectTransform Fill;
        public Image FillImage, Icon, Glint;

        public Vector3 WorldPosition => Hive != null
            ? Hive.transform.position + Vector3.up * 2.05f
            : Bed.MarkerPosition;
    }

    private BaseRaycaster raycaster;
    private RectTransform layer;
    private RectTransform panel;
    private RectTransform closeHitArea;
    private TMP_FontAsset font;
    private Sprite leaf, comb, ready, water, timer;
    private TMP_FontAsset headingFont;
    private readonly List<WorldMarker> markers = new List<WorldMarker>();
    private TextMeshProUGUI title, subtitle, readingLabel, reading, secondary, statsLeft, statsRight, colonyCount;
    private Image accent, cardFill;
    private RectTransform cardFillRect;
    private HoneyHive selectedHive;
    private HoneycombCarry selectedCarry;
    private float nextRefresh;
    private FlowerBed hoveredBed;

    internal RectTransform OpenHiveCard => selectedHive != null ? panel : null;

    private void Awake()
    {
        font = TMP_Settings.defaultFontAsset;
        leaf = Resources.Load<Sprite>(Art + "Markers/MarkerLeaf");
        comb = Resources.Load<Sprite>(Art + "Markers/MarkerComb");
        ready = Resources.Load<Sprite>(Art + "Markers/MarkerReady");
        water = Resources.Load<Sprite>(Art + "Markers/MarkerWater");
        timer = Resources.Load<Sprite>(Art + "Markers/MarkerTimer");
        headingFont = LoadHeading();
        layer = NewRect("Пасека UI", transform);
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = layer.offsetMax = Vector2.zero;
        raycaster = GetComponent<BaseRaycaster>();

        foreach (var bed in beds)
        {
            if (bed != null && bed.isActiveAndEnabled) Register(bed);
        }
        foreach (var hive in FindObjectsByType<HoneyHive>())
        {
            if (hive.Bed != null && Array.IndexOf(beds, hive.Bed) >= 0)
                Register(hive.Bed, hive);
        }
        BuildCard();
        Close();
    }

    public void Register(FlowerBed bed, HoneyHive hive = null)
    {
        foreach (var marker in markers)
            if (hive != null ? marker.Hive == hive : marker.Hive == null && marker.Bed == bed) return;

        markers.Add(CreateMarker(bed, hive));
    }

    internal void Unregister(Component target)
    {
        if (selectedHive != null && (selectedHive == target || selectedHive.Bed == target)) Close();
        for (int i = markers.Count - 1; i >= 0; i--)
        {
            var marker = markers[i];
            if (marker.Hive != target && (marker.Hive != null || marker.Bed != target)) continue;
            Destroy(marker.Root.gameObject);
            markers.RemoveAt(i);
        }
    }

    public void Toggle(HoneyHive hive, HoneycombCarry carry)
    {
        if (selectedHive == hive)
        {
            Close();
            return;
        }
        selectedHive = hive;
        selectedCarry = carry;
        Open();
    }

    private void Open()
    {
        panel.gameObject.SetActive(true);
        panel.SetAsLastSibling();
        RefreshCard();
    }

    private void Close()
    {
        selectedHive = null;
        selectedCarry = null;
        panel.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (selectedHive != null)
        {
            // Крестик работает и через тот же ввод мыши, что используется для объектов в сцене.
            bool clickedClose = Input.GetMouseButtonDown(0) &&
                RectTransformUtility.RectangleContainsScreenPoint(closeHitArea, Input.mousePosition,
                    raycaster != null ? raycaster.eventCamera : null);
            if (clickedClose || Input.GetKeyDown(KeyCode.Escape)) Close();
        }
        if (Time.unscaledTime < nextRefresh) return;
        // Значения обновляем несколько раз в секунду, а положение надписей — каждый кадр за камерой.
        nextRefresh = Time.unscaledTime + .12f;
        hoveredBed = null;
        if (gameCamera != null && Physics.Raycast(gameCamera.ScreenPointToRay(Input.mousePosition), out var hit,
                gameCamera.farClipPlane, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
        {
            var plot = hit.collider.GetComponentInParent<DachaPlot>();
            if (plot != null) hoveredBed = plot.Flowers;
        }
        foreach (var marker in markers) RefreshMarker(marker);
        if (selectedHive != null) RefreshCard();
    }

    private void LateUpdate()
    {
        if (gameCamera == null) return;
        float scale = Mathf.Clamp(Screen.width / 950f, .66f, 1f);
        panel.localScale = new Vector3(scale, scale, 1);
        foreach (var marker in markers)
        {
            Vector3 point = gameCamera.WorldToScreenPoint(marker.WorldPosition);
            bool visible = point.z > 0 && point.x > marker.Root.rect.width * .5f * scale && point.x < Screen.width - marker.Root.rect.width * .5f * scale
                && point.y > marker.Root.rect.height * .5f * scale && point.y < Screen.height - marker.Root.rect.height * .5f * scale;
            marker.Root.gameObject.SetActive(visible);
            if (!visible) continue;
            // Убираем дробный сдвиг надписей при движении камеры.
            var pixel = new Vector2(Mathf.Round(point.x), Mathf.Round(point.y));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, pixel, raycaster != null ? raycaster.eventCamera : null, out var local);
            marker.Root.localPosition = new Vector3(local.x, local.y, 0);
            marker.Root.localScale = new Vector3(scale, scale, 1);
        }
    }

    private WorldMarker CreateMarker(FlowerBed bed, HoneyHive hive = null)
    {
        var marker = new WorldMarker { Bed = bed, Hive = hive };
        marker.Root = NewRect(hive == null ? bed.FlowerName + " · пыльца" : hive.name + " · соты", layer);
        WorkshopSkin.Button(AddFlatImage(marker.Root, Border));
        var face = NewRect("Эмаль", marker.Root);
        face.anchorMin = Vector2.zero;
        face.anchorMax = Vector2.one;
        face.offsetMin = Vector2.one;
        face.offsetMax = -Vector2.one;
        WorkshopSkin.Button(AddFlatImage(face, Paper));

        marker.Icon = AddFlatImage(Box(marker.Root, "Значок", 5, 3, 19, 19), Color.white);
        marker.Status = Label(marker.Root, "Состояние", 27, 1, 104, 24, 16, Ink, FontStyles.Normal);
        marker.Status.font = headingFont != null ? headingFont : font;
        marker.Track = Box(marker.Root, "Шкала", 27, 7, 75, 11);
        WorkshopSkin.Button(AddFlatImage(marker.Track, MapTrack));
        var inner = Box(marker.Track, "Полоса", 2, 2, 71, 7);
        marker.Fill = BarFill(inner);
        marker.FillImage = AddFlatImage(marker.Fill, Green);
        WorkshopSkin.Button(marker.FillImage);
        marker.FillImage.pixelsPerUnitMultiplier = 2f;
        if (hive != null)
        {
            var glint = Box(marker.Fill, "Блик", 0, 0, 3, 3);
            glint.anchorMin = glint.anchorMax = glint.pivot = Vector2.one;
            glint.anchoredPosition = new Vector2(-1, -1);
            marker.Glint = AddFlatImage(glint, new Color32(255, 238, 186, 255));
        }
        RefreshMarker(marker);
        return marker;
    }

    private void RefreshMarker(WorldMarker marker)
    {
        string caption = "";
        Sprite icon;
        bool showBar = true;
        if (marker.Hive != null)
        {
            var hive = marker.Hive;
            icon = hive.IsFull ? ready : comb;
            caption = hive.Bed == null ? "Нет клумбы" : hive.IsFull ? "Соты готовы"
                : hive.IsRestingAtNight ? "Пчёлы спят" : "";
            SetBar(marker.Fill, marker.FillImage, hive.Fill, MapHoney);
            marker.Glint.enabled = hive.Fill > .14f;
        }
        else
        {
            var bed = marker.Bed;
            showBar = !bed.IsGrowing && !bed.IsRefilling;
            icon = showBar ? leaf : bed.NeedsWater ? water : timer;
            if (showBar)
            {
                float pollen = PollenFraction(bed);
                SetBar(marker.Fill, marker.FillImage, pollen, PollenColor(pollen));
            }
            else if (bed.NeedsWater)
            {
                var uiCamera = raycaster != null ? raycaster.eventCamera : null;
                bool hover = hoveredBed == bed || RectTransformUtility.RectangleContainsScreenPoint(marker.Root, Input.mousePosition, uiCamera);
                caption = hover ? "ПКМ · Полить" : "Полить";
            }
            else
            {
                // Фиксированная ширина цифр удерживает таймер на месте.
                string time = Clock(bed.IsGrowing ? bed.WateringRemaining : bed.RefillRemaining);
                caption = bed.IsGrowing
                    ? $"{bed.GrowthWateringsDone}/{FlowerBed.GrowthWaterings} · <mspace=0.63em>{time}</mspace>"
                    : $"<mspace=0.63em>{time}</mspace>";
            }
        }

        bool stacked = showBar && caption.Length > 0;
        marker.Root.sizeDelta = new Vector2(caption.Length > 0 ? 135 : 108, stacked ? 39 : 25);
        marker.Status.text = caption;
        marker.Icon.sprite = icon;
        marker.Track.gameObject.SetActive(showBar);
        marker.Track.anchoredPosition = new Vector2(27, stacked ? -24 : -7);
    }

    private void BuildCard()
    {
        panel = NewRect("Карточка пасеки", layer);
        panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0, 1);
        panel.anchoredPosition = new Vector2(20, -18);
        panel.sizeDelta = new Vector2(356, 282);
        WorkshopSkin.Sheet(AddFlatImage(Box(panel, "Тень", 2, 4, 356, 282), PanelShadow));
        WorkshopSkin.Sheet(AddFlatImage(panel, Border));

        var face = Box(panel, "Бумага", 1, 1, 354, 280);
        WorkshopSkin.Sheet(AddFlatImage(face, Paper));
        Label(face, "Тип", 21, 16, 233, 15, 12, Muted, FontStyles.Bold).text = "Улей";
        title = Label(face, "Название", 20, 30, 278, 33, 25, Headline, FontStyles.Normal);
        if (headingFont != null) title.font = headingFont;
        else title.fontStyle = FontStyles.Bold;
        accent = AddFlatImage(Box(face, "Цвет растения", 22, 69, 7, 7), Honey);
        subtitle = Label(face, "Подзаголовок", 35, 62, 290, 22, 14, Muted, FontStyles.Normal);
        var close = Box(face, "Закрыть", 303, 16, 32, 32);
        closeHitArea = close;
        var closeImage = AddFlatImage(close, SheetInset);
        WorkshopSkin.Button(closeImage);
        closeImage.raycastTarget = true;
        var button = close.gameObject.AddComponent<Button>();
        button.targetGraphic = closeImage;
        WorkshopButtonFeedback.Attach(closeImage, Tomato, button);
        button.onClick.AddListener(Close);
        var closeText = Label(close, "Крестик", 0, -1, 31, 31, 23, Ink, FontStyles.Normal);
        closeText.text = "×";
        closeText.alignment = TextAlignmentOptions.Center;

        AddFlatImage(Box(face, "Разделитель шапки", 20, 88, 314, 1), Rule);
        var resource = Box(face, "Ресурс", 20, 101, 314, 78);
        AddFlatImage(resource, SheetInset);
        readingLabel = Label(resource, "Название ресурса", 12, 7, 136, 20, 14, Ink, FontStyles.Bold);
        reading = Label(resource, "Число", 159, 7, 143, 20, 14, Headline, FontStyles.Bold);
        reading.alignment = TextAlignmentOptions.Right;
        var track = Box(resource, "Шкала", 12, 33, 290, 8);
        AddFlatImage(track, Track);
        cardFillRect = BarFill(track);
        cardFill = AddFlatImage(cardFillRect, Tomato);
        secondary = Label(resource, "Состояние", 12, 49, 290, 21, 13, Muted, FontStyles.Normal);

        AddFlatImage(Box(face, "Разделитель итогов", 20, 189, 314, 1), Rule);
        statsLeft = Label(face, "Характеристика слева", 20, 193, 156, 41, 14, Ink, FontStyles.Normal);
        statsRight = Label(face, "Характеристика справа", 181, 193, 153, 41, 14, Ink, FontStyles.Normal);
        statsLeft.alignment = statsRight.alignment = TextAlignmentOptions.Left;
        AddFlatImage(Box(face, "Граница карточки семьи", 20, 238, 314, 1), Rule);
        colonyCount = Label(face, "Пчелиная семья", 20, 245, 314, 25, 15, Headline, FontStyles.Bold);
    }

    private void RefreshCard()
    {
        var bed = selectedHive.Bed;
        if (bed == null)
        {
            Close();
            return;
        }
        accent.color = bed.FlowerColor;
        title.text = bed.HoneyName;
        subtitle.text = $"Клумба · {bed.FlowerName}";
        readingLabel.text = "Заполнение";
        reading.text = $"{selectedHive.PollenInHive} / {selectedHive.NeededPollen}";
        if (selectedHive.IsFull)
            secondary.text = "Соты готовы · ПКМ, чтобы забрать";
        else if (selectedHive.IsGathering)
            secondary.text = $"Пчёлы собирают · на клумбе {bed.Pollen} / {bed.Capacity}";
        else
            secondary.text = bed.NeedsWater ? "Цветы ждут полива · ПКМ по клумбе"
                : selectedHive.IsRestingAtNight ? "Пчёлы отдыхают до утра"
                : bed.IsGrowing ? $"Следующий полив через {Clock(bed.WateringRemaining)}"
                : bed.IsRefilling ? $"Пыльца восстановится через {Clock(bed.RefillRemaining)}"
                : "Пчела отдыхает перед вылетом";

        int collected = selectedCarry == null ? 0 : selectedCarry.CountFor(bed);
        statsLeft.text = $"Сот этого вида у кота\n{collected}";
        colonyCount.text = $"Пчелиная семья · {selectedHive.ColonyBees}/{HiveColony.Capacity}";
        statsRight.text = $"Цена за соту\n{bed.JarPrice} мон.";
        SetBar(cardFillRect, cardFill, selectedHive.Fill, Tomato);
    }

    private static float PollenFraction(FlowerBed bed) => (float)bed.Pollen / bed.Capacity;
    private static Color PollenColor(float fraction) => fraction < .5f
        ? Color.Lerp(Red, Yellow, fraction * 2) : Color.Lerp(Yellow, Green, (fraction - .5f) * 2);

    private static string Clock(float seconds)
    {
        int time = Mathf.CeilToInt(seconds);
        return $"{time / 60}:{time % 60:00}";
    }

    private static RectTransform NewRect(string name, Transform parent)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static RectTransform Box(RectTransform parent, string name, float x, float y, float width, float height)
    {
        var rect = NewRect(name, parent);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
        return rect;
    }

    private static Image AddFlatImage(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    private TextMeshProUGUI Label(RectTransform parent, string name, float x, float y, float width, float height, int size, Color color, FontStyles style)
    {
        var text = Box(parent, name, x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
        text.font = font;
        text.fontSize = size;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.color = color;
        text.fontStyle = style;
        text.alignment = TextAlignmentOptions.Left;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform BarFill(RectTransform track)
    {
        var rect = NewRect("Заполнение", track);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    private static void SetBar(RectTransform rect, Image image, float amount, Color color)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(amount, 1);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image.enabled = amount > 0;
        image.color = color;
    }
}
