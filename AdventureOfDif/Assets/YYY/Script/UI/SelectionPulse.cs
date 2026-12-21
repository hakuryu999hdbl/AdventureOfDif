using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 只在当前焦点上播放，暂停时也使用真实时间。滑杆只缩放标题，不移动可拖动区域。
[DisallowMultipleComponent]
public sealed class SelectionPulse : MonoBehaviour, ISelectHandler, IDeselectHandler
{
    [SerializeField] private Graphic accent;
    [SerializeField] private Outline focusOutline;
    [SerializeField] private Color selectedColor = new Color32(192, 105, 255, 255);
    [SerializeField, Range(0f, 0.15f)] private float scaleAmount = 0.06f;

    private Color idleColor;
    private Vector3 idleScale;
    private Coroutine animationRoutine;

    public void OnSelect(BaseEventData eventData)
    {
        if (animationRoutine != null) return;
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
