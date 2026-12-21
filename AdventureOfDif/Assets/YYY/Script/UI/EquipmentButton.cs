using System;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// 鼠标、键盘和手柄共用 EventSystem 的焦点，移动到格子就更新预览。
public class EquipmentButton : Button
{
    public Action focused;

    public override void OnSelect(BaseEventData eventData)
    {
        base.OnSelect(eventData);
        focused?.Invoke();
    }
}
