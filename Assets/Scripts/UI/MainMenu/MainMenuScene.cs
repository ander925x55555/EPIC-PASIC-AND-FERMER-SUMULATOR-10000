using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class MainMenuScene : MonoBehaviour
{
    [SerializeField] private Button play, continueGame, quit;
    [SerializeField] private TMP_Text message;
    [SerializeField] private CanvasGroup controls;
    [SerializeField] private Image panel;
    [SerializeField] private bool textOnly;
    public bool IsLoading { get; private set; }

    private void Awake()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
        MenuLaunch.Clear();
        if (panel != null)
        {
            if (textOnly) panel.enabled = false;
            else WorkshopSkin.Sheet(panel);
        }
        foreach (var button in new[] { play, continueGame, quit })
        {
            if (textOnly)
            {
                button.transition = Selectable.Transition.None;
                button.gameObject.AddComponent<MenuTextButton>();
                button.gameObject.AddComponent<UISoundEmitter>();
                continue;
            }
            var face = button.GetComponent<Image>();
            WorkshopSkin.Button(face);
            WorkshopButtonFeedback.Attach(face, WorkshopStyle.Tomato, button);
            WorkshopSkin.HoneyFrame((RectTransform)button.transform, pale: button == play);
        }
        play.onClick.AddListener(NewGame);
        continueGame.onClick.AddListener(ContinueGame);
        quit.onClick.AddListener(Application.Quit);
    }

    private void Start()
    {
        bool hasSave = DachaSaveFile.Exists;
        continueGame.interactable = hasSave;
        if (!hasSave && !textOnly) continueGame.GetComponentInChildren<TMP_Text>().color = new Color(.4f,.36f,.3f,.55f);
        // У надписей теперь есть тень с собственным TMP; выбираем основную надпись явно.
        var playCaption = play.transform.Find("Надпись")?.GetComponent<TMP_Text>() ?? play.GetComponentInChildren<TMP_Text>();
        playCaption.text = hasSave ? "Новая игра" : "Играть";
        message.text = textOnly ? "" : hasSave ? "Сохранённый участок ждёт тебя." : "Твой участок. Твоя пасека.";
    }

    public void NewGame() => StartGame(MenuStartMode.NewGame);
    public void ContinueGame() { if (DachaSaveFile.Exists) StartGame(MenuStartMode.LoadGame); }

    private void StartGame(MenuStartMode mode)
    {
        if (IsLoading) return;
        if (!Application.CanStreamedLevelBeLoaded(MenuLaunch.GameScene))
        {
            message.text = "Игровая сцена не добавлена в сборку.";
            UISoundPlayer.Play(UISoundCue.Error);
            return;
        }
        StartCoroutine(LoadGame(mode));
    }

    private IEnumerator LoadGame(MenuStartMode mode)
    {
        IsLoading = true;
        controls.interactable = false;
        message.text = "Загружаем участок…";
        MenuLaunch.Queue(mode);
        yield return null;
        // Звуковой сервис живёт отдельно от сцены, поэтому щелчок не обрывается при переходе.
        var loading = SceneManager.LoadSceneAsync(MenuLaunch.GameScene);
        if (loading != null) { while (!loading.isDone) yield return null; }
        else
        {
            MenuLaunch.Clear(); IsLoading = false; controls.interactable = true;
            message.text = "Не удалось открыть участок.";
            UISoundPlayer.Play(UISoundCue.Error);
        }
    }
}
