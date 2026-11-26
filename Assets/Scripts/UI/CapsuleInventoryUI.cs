using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static WorkshopStyle;

public sealed class CapsuleInventoryUI : MonoBehaviour
{
    public static bool BlocksClicks { get; private set; }

    public KeyCode toggleKey = KeyCode.I;

    private RectTransform layer;
    private RectTransform panel;
    private RectTransform toggleButton;
    private RectTransform listContent;
    private RectTransform tooltip;
    private TextMeshProUGUI tooltipText;
    private TextMeshProUGUI emptyText;
    private RectTransform closeBtnRect;

    private bool isOpen;
    private TMP_FontAsset font;
    private Canvas canvas;

    private sealed class RowData
    {
        public StoredColonyData Cap;
        public RectTransform Rect;
        public RectTransform ButtonRect;
    }
    private readonly List<RowData> rows = new List<RowData>();

    private void Awake()
    {
        font = TMP_Settings.defaultFontAsset;
        canvas = GetComponent<Canvas>();
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        BuildUI();
        Close();
    }

    private void Update()
    {
        var uiCamera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        // Обработка кнопки открытия (всегда)
        if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(toggleButton, Input.mousePosition, uiCamera))
        {
            if (ComputerOrdersScreen.BlocksGameInput) return;
            if (isOpen) Close(); else Open();
            return;
        }

        if (!isOpen)
        {
            BlocksClicks = false;
            return;
        }

        // Обработка кнопки закрытия
        if (Input.GetMouseButtonDown(0) && RectTransformUtility.RectangleContainsScreenPoint(closeBtnRect, Input.mousePosition, uiCamera))
        {
            Close();
            return;
        }

        // Проверка, находится ли мышь над панелью (чтобы не проваливаться кликам в игру)
        BlocksClicks = RectTransformUtility.RectangleContainsScreenPoint(panel, Input.mousePosition, uiCamera);

        // Обработка нажатий на кнопки "Заселить"
        if (Input.GetMouseButtonDown(0))
        {
            foreach (var row in rows)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(row.ButtonRect, Input.mousePosition, uiCamera))
                {
                    SeatCapsule(row.Cap);
                    return;
                }
            }
        }

        // Обработка наведения (Тултип)
        bool overAnyRow = false;
        foreach (var row in rows)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(row.Rect, Input.mousePosition, uiCamera))
            {
                overAnyRow = true;
                ShowTooltip(row.Cap);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, Input.mousePosition, uiCamera, out var local);
                tooltip.localPosition = local + new Vector2(15, -15);

                // Защита от выхода за экран
                if (tooltip.localPosition.x + 220 > layer.rect.width) tooltip.localPosition -= new Vector3(240, 0, 0);
                if (tooltip.localPosition.y - 180 < -layer.rect.height) tooltip.localPosition += new Vector3(0, 200, 0);
                break;
            }
        }

        if (!overAnyRow) tooltip.gameObject.SetActive(false);
    }

    private void Open()
    {
        isOpen = true;
        panel.gameObject.SetActive(true);
        panel.SetAsLastSibling();
        RefreshList();
    }

    private void Close()
    {
        isOpen = false;
        BlocksClicks = false;
        panel.gameObject.SetActive(false);
        tooltip.gameObject.SetActive(false);
    }

    private void BuildUI()
    {
        layer = NewRect("Инвентарь UI Layer", transform);
        layer.anchorMin = Vector2.zero;
        layer.anchorMax = Vector2.one;
        layer.offsetMin = layer.offsetMax = Vector2.zero;

        // 1. Кнопка открытия (В левом нижнем углу, на Y=73. Соты мы сдвинем выше в DachaTutorialView)
        toggleButton = Box(layer, "Кнопка инвентаря", 22, 73, 172, 45);
        toggleButton.anchorMin = toggleButton.anchorMax = toggleButton.pivot = Vector2.zero; // Привязка к левому нижнему углу
        AddFlatImage(toggleButton, Border);
        var btnFace = AddFlatImage(Box(toggleButton, "Фон", 1, 1, 170, 43), Paper);
        var btnText = Label(toggleButton, "Текст", 0, 0, 172, 45, 16, Headline, FontStyles.Bold);
        btnText.text = "Инвентарь (I)";
        btnText.alignment = TextAlignmentOptions.Center;

        // 2. Панель инвентаря (Справа от кнопки)
        panel = Box(layer, "Панель инвентаря", 22, 125, 360, 450);
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.zero;
        AddFlatImage(Box(panel, "Тень", 2, 4, 360, 450), PanelShadow);
        AddFlatImage(Box(panel, "Рамка", 0, 0, 360, 450), Border);
        AddFlatImage(Box(panel, "Бумага", 1, 1, 358, 448), Paper);
        AddFlatImage(Box(panel, "Красная кромка", 1, 1, 358, 5), Tomato);

        Label(panel, "Заголовок", 20, 15, 280, 30, 22, Headline, FontStyles.Bold).text = "Капсулы с пчёлами";

        // Кнопка закрытия (X)
        closeBtnRect = Box(panel, "Закрыть", 315, 15, 30, 30);
        var closeImg = AddFlatImage(closeBtnRect, Tomato);
        var closeTxt = Label(closeBtnRect, "X", 0, -2, 30, 30, 22, Color.white, FontStyles.Bold);
        closeTxt.alignment = TextAlignmentOptions.Center;

        AddFlatImage(Box(panel, "Линия", 20, 50, 320, 1), Rule);

        // 3. Скролл-лист
        var scroll = Box(panel, "Скролл", 20, 60, 320, 370);
        AddFlatImage(scroll, new Color(0, 0, 0, 0.03f));

        var scrollRect = scroll.gameObject.AddComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.vertical = true;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;

        var viewport = Box(scroll, "Viewport", 0, 0, 320, 370);
        viewport.gameObject.AddComponent<RectMask2D>();
        scrollRect.viewport = viewport;

        listContent = Box(viewport, "Content", 0, 0, 320, 0);
        listContent.anchorMin = new Vector2(0, 1);
        listContent.anchorMax = new Vector2(1, 1);
        listContent.pivot = new Vector2(0.5f, 1);

        var vlg = listContent.gameObject.AddComponent<VerticalLayoutGroup>();
        vlg.childControlHeight = false;
        vlg.childControlWidth = true;
        vlg.childForceExpandHeight = false;
        vlg.spacing = 6;
        vlg.padding = new RectOffset(0, 0, 5, 5);

        var csf = listContent.gameObject.AddComponent<ContentSizeFitter>();
        csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.content = listContent;

        emptyText = Label(panel, "Пусто", 20, 220, 320, 50, 16, Muted, FontStyles.Normal);
        emptyText.text = "Инвентарь пуст.\nКупи капсулы в магазине (ПК)\nили нажми F1 для админки.";
        emptyText.alignment = TextAlignmentOptions.Center;
        emptyText.textWrappingMode = TextWrappingModes.Normal;

        // 4. Тултип (подсказка при наведении)
        tooltip = Box(layer, "Тултип", 0, 0, 220, 180);
        tooltip.anchorMin = tooltip.anchorMax = tooltip.pivot = Vector2.zero;
        AddFlatImage(Box(tooltip, "Тень", 2, 2, 220, 180), PanelShadow);
        AddFlatImage(Box(tooltip, "Рамка", 0, 0, 220, 180), Border);
        AddFlatImage(Box(tooltip, "Бумага", 1, 1, 218, 178), Paper);

        tooltipText = Label(tooltip, "Текст", 12, 12, 196, 156, 14, Ink, FontStyles.Normal);
        tooltipText.textWrappingMode = TextWrappingModes.Normal;
        tooltip.gameObject.SetActive(false);
    }

    private void RefreshList()
    {
        foreach (Transform child in listContent) Destroy(child.gameObject);
        rows.Clear();

        var capsules = GameServices.Instance.Player.capsules;
        emptyText.gameObject.SetActive(capsules.Count == 0);

        foreach (var cap in capsules)
        {
            var row = NewRect("Капсула", listContent);
            row.sizeDelta = new Vector2(310, 56);

            AddFlatImage(row, Paper);
            AddFlatImage(Box(row, "Рамка", 0, 0, 310, 56), Rule);

            var txt = Label(row, "Текст", 10, 6, 180, 44, 14, Ink, FontStyles.Normal);
            txt.text = $"Пчелы: <b>{cap.colony.bees}</b>\nСумма статов: <b>{cap.SumStats}</b>";

            // Кнопка "Заселить"
            var btnRect = Box(row, "Заселить", 200, 8, 100, 40);
            AddFlatImage(btnRect, Green);
            var btnTxt = Label(btnRect, "Текст", 0, 0, 100, 40, 14, Color.white, FontStyles.Bold);
            btnTxt.text = "Заселить";
            btnTxt.alignment = TextAlignmentOptions.Center;

            rows.Add(new RowData { Cap = cap, Rect = row, ButtonRect = btnRect });
        }
    }

    private void ShowTooltip(StoredColonyData cap)
    {
        var c = cap.colony;
        tooltipText.text = $"Пчелы: {c.bees}\n\n" +
                           $"Плодовитость: {c.GetStat(StatType.FERTILITY)}\n" +
                           $"Продуктивность: {c.GetStat(StatType.PRODUCTIVITY)}\n" +
                           $"Расселение: {c.GetStat(StatType.DISPERSAL)}\n" +
                           $"Мутация: {c.GetStat(StatType.MUTATION)}\n" +
                           $"Долголетие: {c.GetStat(StatType.LONGEVITY)}\n\n" +
                           $"<color=#B84C39>Болезни: {(c.HasAnyDisease ? "Есть" : "Нет")}</color>";
        tooltip.gameObject.SetActive(true);
    }

    private void SeatCapsule(StoredColonyData cap)
    {
        var hives = FindObjectsByType<HiveRuntime>(FindObjectsSortMode.None);
        foreach (var hive in hives)
        {
            if (hive.Data != null && hive.Data.colony == null)
            {
                GameServices.Instance.Player.RemoveCapsule(cap);
                hive.Data.colony = cap.colony;
                hive.Data.beesFloat = -1f;

                GameServices.Instance.SaveGame();
                RefreshList();
                return;
            }
        }

        emptyText.text = "<color=#B84C39>Нет свободных ульев!</color>";
        emptyText.gameObject.SetActive(true);
    }

    // ── Утилиты UI ──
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
}