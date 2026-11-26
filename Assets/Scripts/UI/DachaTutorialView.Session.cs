using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static WorkshopStyle;

internal sealed partial class DachaTutorialView
{
    private enum SessionPage { Title, Playing, Pause, Restart, ReturnToTitle, NewGame }

    private static bool openFlowersAfterReload;
    private SessionPage sessionPage;
    private RectTransform sessionLayer, sessionOverlay, sessionCard, menuToggle;
    private Button playSession, quitSession, continueSession, restartSession, returnToTitle, confirmSession, cancelSession, newGameSession;
    private Button[] sessionButtons;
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
            () => ShowSessionPage(SessionPage.Pause), false);

        sessionOverlay = Rect(sessionLayer, "Фон главного меню", Center, Center, Vector2.zero, Vector2.zero);
        sessionOverlay.anchorMin = Vector2.zero;
        sessionOverlay.anchorMax = Vector2.one;
        Fill(sessionOverlay, new Color32(30, 39, 25, 154), true);

        sessionCard = Panel("Карточка меню", Center, Center, Vector2.zero, 392, 296);
        sessionCard.SetParent(sessionOverlay, false);
        Fill(Box(sessionCard, "Красная кромка", 1, 1, 390, 5), Tomato);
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
            () => ShowSessionPage(SessionPage.Playing));
        newGameSession = WorkshopButton(sessionCard, "Новая игра", 38, 222, 153, 38,
            () => ShowSessionPage(SessionPage.NewGame), false);
        quitSession = WorkshopButton(sessionCard, "Выход", 201, 222, 153, 38, Application.Quit, false);

        continueSession = WorkshopButton(sessionCard, "Продолжить", 38, 164, 316, 44,
            () => ShowSessionPage(SessionPage.Playing));
        restartSession = WorkshopButton(sessionCard, "Начать заново", 38, 222, 153, 38,
            () => ShowSessionPage(SessionPage.Restart), false);
        returnToTitle = WorkshopButton(sessionCard, "Главное меню", 201, 222, 153, 38,
            () => ShowSessionPage(SessionPage.ReturnToTitle), false);

        confirmSession = WorkshopButton(sessionCard, "Подтвердить", 38, 164, 316, 44, null);
        cancelSession = WorkshopButton(sessionCard, "Отмена", 38, 222, 316, 38,
            () => ShowSessionPage(SessionPage.Pause), false);

        sessionButtons = new[]
        {
            toggleButton, playSession, quitSession, continueSession, restartSession, returnToTitle, confirmSession, cancelSession, newGameSession
        };

        bool skipTitle = openFlowersAfterReload;
        openFlowersAfterReload = false;
        ShowSessionPage(skipTitle ? SessionPage.Playing : SessionPage.Title);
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

    private void ShowSessionPage(SessionPage page)
    {
        if (reloading) return;

        sessionPage = page;
        sessionClickFrame = Time.frameCount;
        bool titlePage = page == SessionPage.Title;
        bool pausePage = page == SessionPage.Pause;
        bool confirmation = page == SessionPage.Restart || page == SessionPage.ReturnToTitle || page == SessionPage.NewGame;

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

        root.gameObject.SetActive(!titlePage);
        sessionOverlay.gameObject.SetActive(page != SessionPage.Playing);

        playSession.gameObject.SetActive(titlePage);
        newGameSession.gameObject.SetActive(titlePage);
        quitSession.gameObject.SetActive(titlePage);

        continueSession.gameObject.SetActive(pausePage);
        restartSession.gameObject.SetActive(pausePage);
        returnToTitle.gameObject.SetActive(pausePage);

        confirmSession.gameObject.SetActive(confirmation);
        cancelSession.gameObject.SetActive(confirmation);

        sessionTitle.text = page switch
        {
            SessionPage.Restart => "Начать заново?",
            SessionPage.ReturnToTitle => "В главное меню?",
            SessionPage.NewGame => "Удалить прогресс?",
            SessionPage.Pause => "Пауза",
            _ => "HoneyPaws"
        };
        sessionDetail.text = confirmation
            ? (page == SessionPage.NewGame ? "Вся ваша пасека будет уничтожена." : "Текущий прогресс будет сброшен.")
            : titlePage ? "Обустраивай пасеку и выполняй заказы.\nЛКМ — идти. ПКМ — взаимодействовать."
            : "";

        confirmSession.onClick.RemoveAllListeners();
        if (page == SessionPage.NewGame)
            confirmSession.onClick.AddListener(StartNewGame);
        else
            confirmSession.onClick.AddListener(ReloadSession);
    }

    private void StartNewGame()
    {
        if (reloading) return;
        SaveSystem.DeleteSave();
        reloading = true;
        confirmSession.interactable = cancelSession.interactable = false;
        openFlowersAfterReload = true;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    internal void RefreshSessionMenu(bool pcOpen)
    {
        menuToggle.gameObject.SetActive(!pcOpen && sessionPage == SessionPage.Playing &&
            !warehouse.gameObject.activeSelf && !workbench.gameObject.activeSelf);
        sessionCard.localScale = Vector3.one * Fit(canvas.rect.size - new Vector2(30, 30), sessionCard.sizeDelta);
    }

    private void ReloadSession()
    {
        if (reloading) return;
        int buildIndex = SceneManager.GetActiveScene().buildIndex;
        if (buildIndex < 0)
        {
            sessionDetail.text = "Добавь игровую сцену в список сборки.";
            return;
        }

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