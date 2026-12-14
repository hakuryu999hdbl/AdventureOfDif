using UnityEngine;

public class UIFloatLoop : MonoBehaviour
{
    [Header("位置漂浮")]
    public bool move = true;
    public float moveX = 5f;
    public float moveY = 8f;
    public float moveSpeed = 1f;

    [Header("旋转")]
    public bool rotate = false;
    public float rotateAngle = 1f;
    public float rotateSpeed = 0.8f;

    [Header("呼吸缩放")]
    public bool scale = false;
    public float scaleAmount = 0.015f;
    public float scaleSpeed = 1f;
    [Tooltip("贴边图片只在原尺寸和放大之间循环，避免缩小时露出边缘。")]
    public bool scaleUpOnly;

    [Header("初始相位（弧度）")]
    public float phase = 0f;

    private RectTransform rect;
    private Vector2 startPos;
    private Vector3 startScale;
    private Quaternion startRotation;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();

        startPos = rect.anchoredPosition;
        startScale = rect.localScale;
        startRotation = rect.localRotation;
    }

    private void Update()
    {
        float time = Time.unscaledTime;

        // --------------------
        // 位置
        // --------------------
        if (move)
        {
            float x = Mathf.Sin(time * moveSpeed + phase) * moveX;
            float y = Mathf.Sin(time * moveSpeed * 0.73f + phase) * moveY;

            rect.anchoredPosition = startPos + new Vector2(x, y);
        }

        // --------------------
        // 旋转
        // --------------------
        if (rotate)
        {
            float angle =
                Mathf.Sin(time * rotateSpeed + phase)
                * rotateAngle;

            rect.localRotation =
                startRotation * Quaternion.Euler(0, 0, angle);
        }

        // 贴边模式先还原基准，让入场动画可以在本帧写入缩放。
        if (scale)
        {
            float amount = scaleUpOnly ? 1f : 1f + Mathf.Sin(time * scaleSpeed + phase) * scaleAmount;
            rect.localScale = startScale * amount;
        }
    }

    private void LateUpdate()
    {
        if (!scale || !scaleUpOnly) return;

        // 在 Animator 更新后叠加呼吸效果，不改变入场动画的起始尺寸。
        float wave = Mathf.Sin(Time.unscaledTime * scaleSpeed + phase);
        rect.localScale *= 1f + (wave + 1f) * 0.5f * Mathf.Abs(scaleAmount);
    }
}
