using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class UISoundEmitter : MonoBehaviour, IPointerEnterHandler
{
    private Button button;
    private void OnEnable()
    {
        button = GetComponent<Button>();
        if (button != null) button.onClick.AddListener(PlayClick);
    }
    private void OnDisable() { if (button != null) button.onClick.RemoveListener(PlayClick); }
    public void OnPointerEnter(PointerEventData data)
    {
        if (GetComponent<WorkshopButtonFeedback>() == null && (button == null || button.IsInteractable()))
            UISoundPlayer.Play(UISoundCue.Hover);
    }
    // Эти методы можно выбрать в UnityEvent у любого нового окна или кнопки.
    public void PlayClick() { if (GetComponent<WorkshopButtonFeedback>() == null) UISoundPlayer.Play(UISoundCue.Click); }
    public void PlayConfirm() => UISoundPlayer.Play(UISoundCue.Confirm);
    public void PlayBack() => UISoundPlayer.Play(UISoundCue.Back);
    public void PlayOpen() => UISoundPlayer.Play(UISoundCue.Open);
    public void PlayClose() => UISoundPlayer.Play(UISoundCue.Close);
    public void PlayError() => UISoundPlayer.Play(UISoundCue.Error);
}
