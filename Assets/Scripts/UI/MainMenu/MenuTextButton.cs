using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// В меню остаются только надписи: подсветка и размер меняются без фоновой плашки.
[RequireComponent(typeof(Button))]
public sealed class MenuTextButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
    ISelectHandler, IDeselectHandler, IPointerDownHandler, IPointerUpHandler
{
    private Button button;
    private TMP_Text caption;
    private TMP_Text shadow;
    private MenuHoneyGraphic underline;
    private float highlight;
    private Vector3 originalScale;
    private bool hovered, selected, pressed;
    private readonly Color normal = new Color32(255, 250, 236, 255);
    private readonly Color honey = new Color32(255, 205, 108, 255);

    private void Awake()
    {
        button = GetComponent<Button>();
        caption = transform.Find("Надпись")?.GetComponent<TMP_Text>() ?? GetComponentInChildren<TMP_Text>();
        originalScale = transform.localScale;
        // Отдельная тень сохраняет читаемость над облаками и листвой, не добавляя плашку.
        shadow = Instantiate(caption,caption.transform.parent);
        shadow.name="Тень надписи"; shadow.raycastTarget=false; shadow.enableVertexGradient=false;
        shadow.color=new Color(.18f,.095f,.05f,.8f);
        shadow.rectTransform.anchoredPosition+=new Vector2(1.5f,-2.8f);
        shadow.transform.SetSiblingIndex(caption.transform.GetSiblingIndex());
        var line=new GameObject("Медовый акцент",typeof(RectTransform),typeof(MenuHoneyGraphic));
        var rect=line.GetComponent<RectTransform>();rect.SetParent(transform,false);
        rect.anchorMin=rect.anchorMax=new Vector2(.5f,0);rect.pivot=new Vector2(.5f,.5f);
        rect.anchoredPosition=new Vector2(0,4);rect.sizeDelta=new Vector2(155,12);
        underline=line.GetComponent<MenuHoneyGraphic>();underline.Configure(MenuHoneyGraphic.Motif.Rule);underline.SetEmphasis(0);
    }

    private void Update()
    {
        bool enabledButton = button.IsInteractable();
        bool highlighted = enabledButton && (hovered || selected);
        float blend = 1f - Mathf.Exp(-16f * Time.unscaledDeltaTime);
        highlight=Mathf.Lerp(highlight,highlighted?1f:0f,blend);
        float size = highlighted ? (pressed ? .98f : 1.045f) : 1f;
        transform.localScale = Vector3.Lerp(transform.localScale, originalScale * size, blend);
        if (caption != null)
            caption.color = Color.Lerp(caption.color,
                !enabledButton ? new Color(.72f, .71f, .65f, .55f) : highlighted ? honey : button.name == "Играть" ? new Color(1f,.882f,.647f,1f) : normal, blend);
        shadow.text=caption.text;shadow.alpha=enabledButton ? .8f : .35f;
        underline.SetEmphasis(highlight);
        underline.rectTransform.sizeDelta=new Vector2(Mathf.Lerp(90,180,highlight),12);
    }

    public void OnPointerEnter(PointerEventData data) => hovered = true;
    public void OnPointerExit(PointerEventData data) { hovered = false; pressed = false; }
    public void OnSelect(BaseEventData data) => selected = true;
    public void OnDeselect(BaseEventData data) { selected = false; pressed = false; }
    public void OnPointerDown(PointerEventData data) { if (data.button == PointerEventData.InputButton.Left) pressed = true; }
    public void OnPointerUp(PointerEventData data) => pressed = false;
    private void OnDisable()
    {
        hovered = selected = pressed = false;
        transform.localScale = originalScale;
    }
}
