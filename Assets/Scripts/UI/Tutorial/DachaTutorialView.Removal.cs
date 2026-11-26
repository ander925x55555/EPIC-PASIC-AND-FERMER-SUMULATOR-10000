using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static WorkshopStyle;

internal sealed partial class DachaTutorialView
{
    private Button moveToggle, removalToggle, confirmRemoval, cancelRemoval;
    private RectTransform removalOverlay, removalCard;
    private TextMeshProUGUI removalHeading, removalDescription;
    private Component removalTarget;

    internal bool RemovalDialogOpen => removalOverlay != null && removalOverlay.gameObject.activeSelf;

    private void BuildRemovalControls()
    {
        moveToggle = BuildToolButton("Переместить", "Tools/MoveTool", 18, tutorial.Expansion.ToggleMove);
        removalToggle = BuildToolButton("Удалить объект", "Tools/TrashTool", 69, tutorial.Expansion.ToggleRemoval);

        removalOverlay = Rect(root, "Предупреждение об удалении", Center, Center, Vector2.zero, Vector2.zero);
        removalOverlay.anchorMin = Vector2.zero;
        removalOverlay.anchorMax = Vector2.one;
        Fill(removalOverlay, new Color32(44, 32, 24, 153), true);
        removalCard = Panel("Подтверждение удаления", Center, Center, Vector2.zero, 392, 202);
        removalCard.SetParent(removalOverlay, false);
        removalHeading = Heading(removalCard, "", 25, 20, 342, 42);
        removalDescription = Text(removalCard, "", 25, 74, 342, 60, 16, Muted,
            alignment: TextAlignmentOptions.TopLeft);
        removalDescription.textWrappingMode = TextWrappingModes.Normal;
        cancelRemoval = WorkshopButton(removalCard, "Отмена", 25, 148, 160, 36, CloseRemovalWarning, false);
        confirmRemoval = WorkshopButton(removalCard, "Удалить", 194, 148, 173, 36, ConfirmRemoval);
        removalOverlay.gameObject.SetActive(false);
    }

    private Button BuildToolButton(string name, string icon, int x, UnityEngine.Events.UnityAction action)
    {
        var button = WorkshopButton(buildPanel, name, x, 275, 45, 37, action, showText: false);
        button.transition = Selectable.Transition.None;
        Picture(Box((RectTransform)button.transform, name, 12, 8, 21, 21), icon, Color.white);
        return button;
    }

    internal void OpenRemovalWarning(Component target)
    {
        removalTarget = target;
        bool bed = target is DachaPlot;
        removalHeading.text = bed ? "Удалить клумбу?" : "Удалить улей?";
        removalDescription.text = bed
            ? "Деньги не вернутся. Цветы и запас пыльцы пропадут."
            : "Деньги не вернутся. Соты в улье пропадут.";
        removalOverlay.SetAsLastSibling();
        removalOverlay.gameObject.SetActive(true);
        FitRemovalCard();
    }

    private void FitRemovalCard() =>
        removalCard.localScale = Vector3.one * Fit(canvas.rect.size - new Vector2(30, 30), removalCard.sizeDelta);

    private void ConfirmRemoval()
    {
        bool wasBed = removalTarget is DachaPlot;
        if (tutorial.Expansion.TryRemove(removalTarget))
            tutorial.ShowFeedback(wasBed ? "Клумба удалена." : "Улей удалён.");
        CloseRemovalWarning();
    }

    internal void CloseRemovalWarning()
    {
        removalTarget = null;
        removalOverlay.gameObject.SetActive(false);
        closedModalFrame = Time.frameCount;
    }

    private void HandleRemovalDialogClick(Vector2 cursor)
    {
        if (Contains((RectTransform)confirmRemoval.transform, cursor)) ConfirmRemoval();
        else if (Contains((RectTransform)cancelRemoval.transform, cursor)) CloseRemovalWarning();
    }
}
