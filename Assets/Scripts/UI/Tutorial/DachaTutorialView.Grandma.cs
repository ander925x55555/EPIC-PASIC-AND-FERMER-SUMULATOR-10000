using TMPro;
using UnityEngine;
using static WorkshopStyle;

internal sealed partial class DachaTutorialView
{
    private TextMeshProUGUI grandmaName, grandmaLine;
    private RectTransform grandmaPortrait;

    private void BuildGrandmaGuide()
    {
        grandmaPortrait = Box(prompt, "Портрет Тины", 12, 15, 76, 76);
        Rounded(Fill(grandmaPortrait, Rule));
        Picture(Box(grandmaPortrait, "Тина", 3, 3, 70, 70), "Portraits/Tina Portrait", Color.white);
        grandmaName = Text(prompt, "Тина", 101, 9, PromptWidth - 117, 26, 21, Headline, true);
        grandmaLine = Text(prompt, "", 101, 39, PromptWidth - 117, 74, 15, Ink);
        grandmaLine.textWrappingMode = TextWrappingModes.Normal;
    }

    private void RefreshGrandmaGuide(DachaTutorial.Step step, bool building)
    {
        bool visible = step != DachaTutorial.Step.ChooseFlowers && step < DachaTutorial.Step.Done && !building;
        grandmaName.gameObject.SetActive(visible);
        grandmaLine.gameObject.SetActive(visible);
        grandmaPortrait.gameObject.SetActive(visible);
        title.gameObject.SetActive(!visible);
        instruction.gameObject.SetActive(!visible);
        prompt.sizeDelta = new Vector2(PromptWidth, visible ? 123 : 96);
        title.rectTransform.anchoredPosition = new Vector2(23, -12);
        instruction.rectTransform.anchoredPosition = new Vector2(24, -52);
        grandmaLine.text = step switch
        {
            DachaTutorial.Step.PlaceBed => "Начнём с клумбы. Выбери свободную клетку и нажми ЛКМ, чтобы поставить её.",
            DachaTutorial.Step.PlaceHive => "Поставь улей рядом с клумбой — тоже ЛКМ. Оттуда пчёлы полетят к цветам.",
            DachaTutorial.Step.Water => "Полей клумбу: нажми по ней ПКМ. Кот подойдёт с лейкой, а пчёлы начнут собирать пыльцу.",
            DachaTutorial.Step.Harvest => tutorial.TutorialNeedsDeposit
                    ? $"Теперь ПКМ по сараю — отнесём соты. На складе {tutorial.StoredCombs}/3, с собой {tutorial.CarriedCombs}."
                    : $"ПКМ по полному улью — забрать соты. Для заказа нужно 3. На складе уже {tutorial.StoredCombs}/3.",
            DachaTutorial.Step.Deliver => "Первый заказ готов! Двойной ЛКМ по двери дома, затем ПКМ по компьютеру и «Сдать».",
            _ => ""
        };
    }
}
