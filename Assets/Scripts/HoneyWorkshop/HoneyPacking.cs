using UnityEngine;

internal sealed class HoneyPacking
{
    internal enum Stage { Choose, Press, Label, Lid, Done }

    private const int PressCount = 3;
    private const float PressSeconds = .85f;
    internal const int LabelSections = 5;
    internal const float FullTurn = 360f;
    private readonly DachaShed shed;
    private bool waitForRelease;
    private int presses;
    private int smoothedSections;

    internal Stage Current { get; private set; }
    internal FlowerBed Flowers { get; private set; }
    internal float Pressure { get; private set; }
    internal float Fill => (presses + Pressure) / PressCount;
    internal bool LabelAttached { get; private set; }
    internal float LidDegrees { get; private set; }

    internal HoneyPacking(DachaShed shed) => this.shed = shed;

    // Черновик банки можно сбросить в любой момент. Склад меняется только после закручивания крышки.
    internal void Reset()
    {
        Current = Stage.Choose;
        Flowers = null;
        presses = 0;
        Pressure = 0;
        waitForRelease = false;
        smoothedSections = 0;
        LabelAttached = false;
        LidDegrees = 0;
    }

    internal bool Begin(FlowerBed flowers)
    {
        if (Current != Stage.Choose || shed.Stock.CountFor(flowers) == 0 ||
            shed.Jars.TotalCount == DachaShed.JarCapacity) return false;
        Flowers = flowers;
        Current = Stage.Press;
        return true;
    }

    internal void UpdatePress(bool pressing, float seconds)
    {
        if (Current != Stage.Press) return;
        if (!pressing)
        {
            Pressure = 0;
            waitForRelease = false;
            return;
        }
        if (waitForRelease) return;

        Pressure = Mathf.Min(1, Pressure + seconds / PressSeconds);
        if (Pressure < 1) return;
        // Один нажим выжимает треть мёда. Для следующего сначала отпускаем пресс.
        presses++;
        Pressure = 0;
        waitForRelease = true;
        if (presses == PressCount) Current = Stage.Label;
    }

    internal void AttachLabel()
    {
        if (Current == Stage.Label) LabelAttached = true;
    }

    internal bool IsSectionSmooth(int section) => (smoothedSections & (1 << section)) != 0;

    internal void SmoothLabel(float from, float to)
    {
        if (Current != Stage.Label || !LabelAttached || Mathf.Abs(to - from) < .002f) return;
        float left = Mathf.Min(from, to);
        float right = Mathf.Max(from, to);
        // Проверяем весь отрезок мазка, чтобы быстрый проход не перескакивал участки.
        for (int i = 0; i < LabelSections; i++)
        {
            float mark = (i + .5f) / LabelSections;
            if (mark >= left && mark <= right) smoothedSections |= 1 << i;
        }
        if (smoothedSections == (1 << LabelSections) - 1) Current = Stage.Lid;
    }

    internal void TurnLid(float clockwiseDegrees)
    {
        if (Current != Stage.Lid) return;
        LidDegrees = Mathf.Clamp(LidDegrees + clockwiseDegrees, 0, FullTurn);
        // Только полный поворот убирает соту со склада и кладёт готовую банку на полку.
        if (LidDegrees >= FullTurn && shed.TryBottle(Flowers)) Current = Stage.Done;
    }
}
