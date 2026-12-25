using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class SelectionRecoveryInputModule : InputSystemUIInputModule
{
    private const float MouseThreshold = 4f;
    private Vector2 mouseTravel;
    private Selectable selectionBeforePointerDeselect;

    internal bool MouseActive { get; private set; }
    internal GameObject MouseHover { get; private set; }

    // 仅供切换菜单时记住返回位置。确认、删除等操作仍只针对真正选中的对象。
    internal static GameObject SelectionToRemember
    {
        get
        {
            var system = EventSystem.current;
            if (system.currentSelectedGameObject != null)
                return system.currentSelectedGameObject;

            var module = system.currentInputModule as SelectionRecoveryInputModule;
            var previous = module?.selectionBeforePointerDeselect;
            return previous != null ? previous.gameObject : null;
        }
    }

    public override void ActivateModule()
    {
        base.ActivateModule();
        UseNavigation();
    }

    private void UseNavigation()
    {
        MouseActive = false;
        MouseHover = null;
        mouseTravel = Vector2.zero;
    }

    public override void Process()
    {
        GameObject selectedBefore = eventSystem.currentSelectedGameObject;
        var mouse = Mouse.current;
        bool mousePressed = mouse != null && (mouse.leftButton.wasPressedThisFrame
            || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame);
        bool navigate = eventSystem.sendNavigationEvents && (move?.action?.ReadValue<Vector2>().sqrMagnitude > 0f
            || move?.action?.WasPressedThisFrame() == true || submit?.action?.WasPressedThisFrame() == true
            || cancel?.action?.WasPressedThisFrame() == true);

        // 同帧导航优先。只累计实际位移，忽略切换场景时鼠标坐标的初始化。
        if (navigate || mouse == null || !eventSystem.isFocused)
            UseNavigation();
        else if (mousePressed || mouse.scroll.ReadValue() != Vector2.zero)
            MouseActive = true;
        else if (!MouseActive)
        {
            mouseTravel += mouse.delta.ReadValue();
            MouseActive = mouseTravel.sqrMagnitude >= MouseThreshold * MouseThreshold;
        }
        else if (selectedBefore != null && selectedBefore != MouseHover && mouse.delta.ReadValue() == Vector2.zero)
            UseNavigation(); // 新菜单设置了默认选中项，静止的鼠标不能覆盖它。

        bool pressedPointer = leftClick?.action?.WasPressedThisFrame() == true
            || rightClick?.action?.WasPressedThisFrame() == true
            || middleClick?.action?.WasPressedThisFrame() == true;

        // 被过滤的同帧鼠标按下不能当作点击空白，否则会取消刚选中的按钮。
        bool deselect = deselectOnBackgroundClick;
        if (!MouseActive && mousePressed)
            deselectOnBackgroundClick = false;
        try
        {
            base.Process();
        }
        finally
        {
            deselectOnBackgroundClick = deselect;
        }

        MouseHover = MouseActive ? GetHoveredControl(mouse) : null;
        GameObject selected = eventSystem.currentSelectedGameObject;
        if (selected != null)
        {
            selectionBeforePointerDeselect = null;
            // 点击打开子菜单时，回调设置的新焦点优先于点击前的射线结果。
            if (MouseActive && selected != selectedBefore && selected != MouseHover)
                UseNavigation();
            else if (MouseHover != null && MouseHover != selected)
            {
                // 只取消旧高亮。悬停本身不应触发另一个按钮的 OnSelect 逻辑。
                selectionBeforePointerDeselect = selected.GetComponent<Selectable>();
                eventSystem.SetSelectedGameObject(null);
            }
            return;
        }

        if (selectedBefore != null)
        {
            selectionBeforePointerDeselect = pressedPointer
                ? selectedBefore.GetComponent<Selectable>()
                : null;
            return;
        }

        if (selectionBeforePointerDeselect == null || !selectionBeforePointerDeselect.IsActive()
            || !selectionBeforePointerDeselect.IsInteractable())
        {
            selectionBeforePointerDeselect = null;
            return;
        }

        // 先处理输入再恢复，第一次按键只找回焦点，不跳项或误确认。
        if (navigate)
        {
            GameObject target = selectionBeforePointerDeselect.gameObject;
            selectionBeforePointerDeselect = null;
            eventSystem.SetSelectedGameObject(target);
        }
    }

    private GameObject GetHoveredControl(Mouse mouse)
    {
        GameObject hit = GetLastRaycastResult(mouse.deviceId).gameObject;
        var control = hit != null ? hit.GetComponentInParent<Selectable>() : null;
        return control != null && control.IsActive() && control.IsInteractable() ? control.gameObject : null;
    }

    protected override void OnDisable()
    {
        selectionBeforePointerDeselect = null;
        UseNavigation();
        base.OnDisable();
    }
}
