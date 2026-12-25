using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 只在当前焦点上播放，暂停时也使用真实时间。滑杆只缩放标题，不移动可拖动区域。
[DisallowMultipleComponent]
public sealed class SelectionPulse : MonoBehaviour, ISelectHandler, IDeselectHandler,
    IPointerEnterHandler, IPointerExitHandler
{
    [SerializeField] private Graphic accent;
    [SerializeField] private Outline focusOutline;
    [SerializeField] private Color selectedColor = new Color32(192, 105, 255, 255);
    [SerializeField, Range(0f, 0.15f)] private float scaleAmount = 0.06f;

    private Color idleColor;
    private Vector3 idleScale;
    private Coroutine animationRoutine;

    // 背包格子和页签没有内置悬停效果。只播放高亮，不触发选中时的切页逻辑。
    public void OnPointerEnter(PointerEventData eventData)
    {
        if (TryGetComponent(out Selectable control) && control.IsActive() && control.IsInteractable())
            Play();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (EventSystem.current == null || EventSystem.current.currentSelectedGameObject != gameObject)
            Restore();
    }

    public void OnSelect(BaseEventData eventData) => Play();

    private void Play()
    {
        if (animationRoutine != null)
        {
            // 悬停后点击页签会更新底色，取消高亮时应还原新的颜色。
            if (accent.color != selectedColor) idleColor = accent.color;
            accent.color = selectedColor;
            return;
        }
        idleColor = accent.color;
        idleScale = accent.rectTransform.localScale;
        accent.color = selectedColor;
        if (focusOutline != null) focusOutline.enabled = true;
        animationRoutine = StartCoroutine(Pulse());
    }

    private IEnumerator Pulse()
    {
        float start = Time.unscaledTime;
        while (true)
        {
            float phase = (Time.unscaledTime - start) * (2f * Mathf.PI / 1.35f);
            float scale = 1f + scaleAmount * (0.65f + 0.35f * Mathf.Cos(phase));
            accent.rectTransform.localScale = idleScale * scale;
            yield return null;
        }
    }

    public void OnDeselect(BaseEventData eventData) => Restore();
    private void OnDisable() => Restore();

    private void Restore()
    {
        if (animationRoutine == null) return;
        StopCoroutine(animationRoutine);
        animationRoutine = null;
        accent.color = idleColor;
        accent.rectTransform.localScale = idleScale;
        if (focusOutline != null) focusOutline.enabled = false;
    }
}
