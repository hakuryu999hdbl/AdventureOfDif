using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ItemOptionUI : MonoBehaviour,
    ISelectHandler,
    IDeselectHandler
{
    public string itemKey;           // 装备标识，读取存档时以 data.itemKey 为准
    public Animator highlightAnim;   // 或 GameObject highlightObj
    public bool unlocked;            // 有无获得（数量>0 等同解锁）
    public int quantity;             // 数量
    public Text Quantity;            // 数量显示

    public ItemData data;             // ← 改成引用数据


    public void RefreshFromSave()
    {
        quantity = data != null && data.category == ItemCategory.Equipment
            ? SaveManager.LoadGame(GameFlowData.CurrentPlayer).GetItem(data.itemKey) : 0;

        unlocked = quantity > 0;
        gameObject.SetActive(unlocked);
        SetHighlight(false);
        Quantity.text = quantity.ToString();
    }

    public void SetHighlight(bool on)
    {
        if (!highlightAnim) return;


        if (!highlightAnim.isActiveAndEnabled) return; // 物体未激活或组件被禁用
        if (highlightAnim.runtimeAnimatorController == null) return; // 没有控制器就别触发

        if (on && unlocked)
        {
            highlightAnim.SetTrigger("Pressed");
            // 把显示内容交给 UIManager
            UIManager.instance.ShowItemInfo(data, quantity);
        }
        else
        {
            highlightAnim.SetTrigger("Normal");
        }
    }

    // 保留原按钮绑定，仅预览装备，不扣除旧存档数量。
    public void UseItem() => SetHighlight(true);

    public void OnSelect(BaseEventData eventData)
    {
        SetHighlight(true);
    }
    public void OnDeselect(BaseEventData eventData)
    {
        SetHighlight(false);
    }
}
