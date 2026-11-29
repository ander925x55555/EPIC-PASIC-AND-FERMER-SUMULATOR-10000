using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static WorkshopStyle;

internal sealed partial class DachaTutorialView
{
    private enum SessionPage { Title, Playing, Pause, Restart, ReturnToTitle, TinaFarewell }

    private static bool openFlowersAfterReload;
    private SessionPage sessionPage;
    private RectTransform sessionLayer, sessionOverlay, sessionCard, menuToggle;
    private Button playSession, quitSession, continueSession, restartSession, returnToTitle, confirmSession, cancelSession;
    private Button saveSession, loadSession, thanksTina;
    private RectTransform tinaFarewellCard;
    private Button[] sessionButtons;
    private MasterVolume sessionVolume;
    private RectTransform volumeRow, volumeTrack, volumeThumb;
    private TextMeshProUGUI volumeReadout;
    private bool adjustingVolume;
    private TextMeshProUGUI sessionTitle, sessionDetail;
    private bool ownsPause, reloading;
    private float previousTimeScale;
    private bool previousAudioPause;
    private int sessionClickFrame = -1;

    internal bool SessionBlocksInput => sessionPage != SessionPage.Playing || sessionClickFrame == Time.frameCount;

    internal void BuildSessionMenu()
    {
        sessionLayer = Rect(canvas, "Меню HoneyPaws", Center, Center, Vector2.zero, Vector2.zero);
        sessionLayer.anchorMin = Vector2.zero;
        sessionLayer.anchorMax = Vector2.one;

        menuToggle = Rect(sessionLayer, "Кнопка меню", TopRight, TopRight,
            new Vector2(-21, -78), new Vector2(88, 39));
        var toggleButton = WorkshopButton(menuToggle, "Меню", 0, 0, 88, 39,
            () => ShowSessionPage(SessionPage.Pause), false, honey: true);

        sessionOverlay = Rect(sessionLayer, "Фон главного меню", Center, Center, Vector2.zero, Vector2.zero);
        sessionOverlay.anchorMin = Vector2.zero;
        sessionOverlay.anchorMax = Vector2.one;
        Fill(sessionOverlay, new Color32(30, 39, 25, 154), true);

        sessionCard = Panel("Карточка меню", Center, Center, Vector2.zero, 392, 378);
        sessionCard.SetParent(sessionOverlay, false);
        Rounded(Fill(Box(sessionCard, "Красная закладка", 176, 16, 40, 3), Tomato));
        sessionTitle = Heading(sessionCard, "", 20, 25, 352, 55);
        sessionTitle.alignment = TextAlignmentOptions.Center;
        sessionTitle.fontSize = 36;
        sessionTitle.enableAutoSizing = true;
        sessionTitle.fontSizeMin = 25;
        sessionTitle.fontSizeMax = 36;
        sessionDetail = Text(sessionCard, "", 26, 86, 340, 57, 16, Muted,
            alignment: TextAlignmentOptions.Center);
        sessionDetail.textWrappingMode = TextWrappingModes.Normal;
        Fill(Box(sessionCard, "Линия", 38, 145, 316, 1), Rule);

        playSession = WorkshopButton(sessionCard, "Играть", 38, 164, 316, 44,
            () => ShowSessionPage(SessionPage.Playing), honey: true);
        quitSession = WorkshopButton(sessionCard, "Выход", 38, 264, 316, 34, Application.Quit, false);
        continueSession = WorkshopButton(sessionCard, "Продолжить", 38, 164, 316, 44,
            () => ShowSessionPage(SessionPage.Playing), honey: true);
        restartSession = WorkshopButton(sessionCard, "Начать заново", 38, 222, 153, 38,
            () => ShowSessionPage(SessionPage.Restart), false);
        returnToTitle = WorkshopButton(sessionCard, "Главное меню", 201, 222, 153, 38,
            () => ShowSessionPage(SessionPage.ReturnToTitle), false);
        confirmSession = WorkshopButton(sessionCard, "Подтвердить", 38, 164, 316, 44, ReloadSession);
        cancelSession = WorkshopButton(sessionCard, "Отмена", 38, 222, 316, 38,
            () => ShowSessionPage(SessionPage.Pause), false);

        saveSession = WorkshopButton(sessionCard, "Сохранить игру", 38, 264, 316, 34,
            () => sessionDetail.text = tutorial.TrySaveProgress()
                ? "Игра сохранена." : "Не удалось сохранить игру.", false);
        loadSession = WorkshopButton(sessionCard, "Загрузить игру", 38, 215, 316, 38, () =>
        {
            if (tutorial.TryLoadProgress()) ShowSessionPage(SessionPage.Playing);
            else sessionDetail.text = "Файл сохранения не удалось загрузить.";
        }, false);
        sessionVolume = UnityEngine.Object.FindAnyObjectByType<MasterVolume>();
        if (sessionVolume != null)
        {
            volumeRow = Box(sessionCard, "Настройка звука", 38, 314, 316, 48);
            Text(volumeRow, "Громкость", 0, 0, 170, 23, 15, Headline, true);
            volumeReadout = Text(volumeRow, "", 235, 0, 81, 23, 14, Muted, true, TextAlignmentOptions.Right);
            volumeTrack = Box(volumeRow, "Громкость · ползунок", 0, 24, 316, 24);
            WorkshopSkin.Button(Fill(Box(volumeTrack, "Направляющая", 0, 8, 316, 8), Rule));
            volumeThumb = Box(volumeTrack, "Бегунок", 0, 3, 18, 18);
            WorkshopSkin.Button(Fill(volumeThumb, Tomato));
        }

        tinaFarewellCard = Panel("Прощание с Тиной", Center, Center, Vector2.zero, 420, 278);
        tinaFarewellCard.SetParent(sessionOverlay, false);
        Picture(Box(tinaFarewellCard, "Портрет Тины", 24, 22, 76, 76), "Portraits/Tina Portrait", Color.white);
        Heading(tinaFarewellCard, "Тина", 118, 37, 278, 40);
        var farewell = Text(tinaFarewellCard,
            "Ну вот, первый заказ сдан! Теперь этот участок полностью твой, а я наконец перееду в город. Береги нашу пасеку!",
            25, 116, 370, 87, 18, Ink);
        farewell.textWrappingMode = TextWrappingModes.Normal;
        thanksTina = WorkshopButton(tinaFarewellCard, "Спасибо, Тина!", 25, 217, 370, 39,
            () => { tutorial.DismissTina(); ShowSessionPage(SessionPage.Playing); }, honey: true);
        sessionButtons = new[]
        {
            toggleButton, playSession, quitSession, continueSession, restartSession, returnToTitle, confirmSession, cancelSession, saveSession, loadSession, thanksTina
        };

        bool skipTitle = openFlowersAfterReload;
        openFlowersAfterReload = false;
        var launch = MenuLaunch.Consume();
        ShowSessionPage(skipTitle || launch != MenuStartMode.None ? SessionPage.Playing : SessionPage.Title);
        if (launch == MenuStartMode.LoadGame && !tutorial.TryLoadProgress())
        {
            ShowSessionPage(SessionPage.Title);
            sessionDetail.text = "Не удалось загрузить сохранение. Можно начать новую игру.";
            UISoundPlayer.Play(UISoundCue.Error);
        }
        RefreshSessionMenu(false);
    }

    internal void HandleSessionMouseDown(Vector2 cursor)
    {
        foreach (var button in sessionButtons)
        {
            if (!button.IsInteractable() || !Contains((RectTransform)button.transform, cursor)) continue;
            button.onClick.Invoke();
            return;
        }
    }

    internal void ShowTinaFarewell() => ShowSessionPage(SessionPage.TinaFarewell);

    private void ShowSessionPage(SessionPage page)
    {
        if (reloading) return;

        sessionPage = page;
        sessionClickFrame = Time.frameCount;
        bool titlePage = page == SessionPage.Title;
        bool pausePage = page == SessionPage.Pause;
        bool confirmation = page == SessionPage.Restart || page == SessionPage.ReturnToTitle;

        if (page == SessionPage.Playing)
            ReleaseSessionPause();
        else if (!ownsPause)
        {
            previousTimeScale = Time.timeScale;
            previousAudioPause = AudioListener.pause;
            ownsPause = true;
            Time.timeScale = 0;
            AudioListener.pause = true;
        }

        if (page != SessionPage.Playing)
            sessionLayer.SetAsLastSibling();

        root.gameObject.SetActive(!titlePage && page != SessionPage.TinaFarewell);
        sessionOverlay.gameObject.SetActive(page != SessionPage.Playing);
        sessionCard.gameObject.SetActive(page != SessionPage.TinaFarewell);
        tinaFarewellCard.gameObject.SetActive(page == SessionPage.TinaFarewell);
        playSession.gameObject.SetActive(titlePage);
        quitSession.gameObject.SetActive(titlePage);
        sessionCard.sizeDelta = new Vector2(392, pausePage ? 378 : 318);
        continueSession.gameObject.SetActive(pausePage);
        restartSession.gameObject.SetActive(pausePage);
        returnToTitle.gameObject.SetActive(pausePage);
        confirmSession.gameObject.SetActive(confirmation);
        cancelSession.gameObject.SetActive(confirmation);
        saveSession.gameObject.SetActive(pausePage && tutorial.HasSessionProgress);
        bool canLoad = titlePage && DachaSaveFile.Exists;
        loadSession.gameObject.SetActive(canLoad);
        ((RectTransform)quitSession.transform).anchoredPosition = new Vector2(38, canLoad ? -264 : -222);
        playSession.GetComponentInChildren<TMP_Text>().text = canLoad ? "Новая игра" : "Играть";
        if (volumeRow != null) volumeRow.gameObject.SetActive(pausePage);

        sessionTitle.text = page switch
        {
            SessionPage.Restart => "Начать заново?",
            SessionPage.ReturnToTitle => "В главное меню?",
            SessionPage.Pause => "Пауза",
            _ => "HoneyPaws"
        };
        sessionDetail.text = confirmation ? "Прогресс этой сессии будет сброшен. Сохранённая игра останется."
            : titlePage ? "Обустраивай пасеку и выполняй заказы.\nЛКМ — идти. ПКМ — взаимодействовать."
            : "";
    }

    internal void RefreshSessionMenu(bool pcOpen)
    {
        menuToggle.gameObject.SetActive(!pcOpen && sessionPage == SessionPage.Playing &&
            !warehouse.gameObject.activeSelf && !workbench.gameObject.activeSelf && !RemovalDialogOpen);
        UpdateVolumeControl();
        sessionCard.localScale = Vector3.one * Fit(canvas.rect.size - new Vector2(30, 30), sessionCard.sizeDelta);
        tinaFarewellCard.localScale = Vector3.one * Fit(canvas.rect.size - new Vector2(30, 30), tinaFarewellCard.sizeDelta);
    }

    private void UpdateVolumeControl()
    {
        if (volumeRow == null) return;
        if (adjustingVolume && (!Input.GetMouseButton(0) || !volumeRow.gameObject.activeInHierarchy))
        {
            adjustingVolume = false;
            sessionVolume.SavePreference();
        }
        if (!volumeRow.gameObject.activeInHierarchy) return;
        Vector2 cursor = Input.mousePosition;
        if (Input.GetMouseButtonDown(0)) adjustingVolume = Contains(volumeTrack, cursor);
        if (adjustingVolume && RectTransformUtility.ScreenPointToLocalPointInRectangle(volumeTrack, cursor,
                targetCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : targetCanvas.worldCamera, out var point))
            sessionVolume.SetMasterVolume(Mathf.InverseLerp(9, volumeTrack.rect.width - 9, point.x));
        float level = sessionVolume.Level;
        volumeThumb.anchoredPosition = new Vector2(level * (volumeTrack.rect.width - 18), -3);
        volumeReadout.SetText("{0:0}%", level * 100);
    }

    private void ReloadSession()
    {
        if (reloading) return;
        if (sessionPage == SessionPage.ReturnToTitle && Application.CanStreamedLevelBeLoaded(MenuLaunch.MenuScene))
        {
            reloading = true;
            ReleaseSessionPause();
            MenuLaunch.Clear();
            SceneManager.LoadScene(MenuLaunch.MenuScene);
            return;
        }
        int buildIndex = SceneManager.GetActiveScene().buildIndex;
        if (buildIndex < 0)
        {
            sessionDetail.text = "Добавь игровую сцену в список сборки.";
            return;
        }

        // Перезагрузка сцены очищает заказы, склад и обучение одной операцией.
        reloading = true;
        confirmSession.interactable = cancelSession.interactable = false;
        openFlowersAfterReload = sessionPage == SessionPage.Restart;
        SceneManager.LoadScene(buildIndex);
    }

    private void ReleaseSessionPause()
    {
        if (!ownsPause) return;
        ownsPause = false;
        Time.timeScale = previousTimeScale;
        AudioListener.pause = previousAudioPause;
    }
}
