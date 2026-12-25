using System.Collections.Generic;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

public sealed class NavigationGraphicRaycaster : GraphicRaycaster
{
    public override void Raycast(PointerEventData eventData, List<RaycastResult> results)
    {
        // 让输入模块正常派发 PointerExit，同时保留触屏和手写笔的射线检测。
        if (eventData is ExtendedPointerEventData pointer && pointer.device is Mouse
            && eventData.currentInputModule is SelectionRecoveryInputModule module && !module.MouseActive)
            return;

        base.Raycast(eventData, results);
    }
}
