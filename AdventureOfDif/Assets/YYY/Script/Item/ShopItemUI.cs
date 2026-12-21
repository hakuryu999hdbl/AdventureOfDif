using UnityEngine;
using UnityEngine.UI;

public class ShopItemUI : MonoBehaviour
{
    public ItemData data;
    public Text priceText;
    public Text Name;
    public Text Introduce;
    public Image Item_Image;

    private ShopManager shop;
    private int finalPrice;

    private static readonly LocalizedText Purity = new LocalizedText
    {
        ja = "純潔値", zhCN = "未堕落值", zhTW = "未墮落值", en = "Purity", ko = "순결도"
    };
    private static readonly LocalizedText Full = new LocalizedText
    {
        ja = "満タン", zhCN = "已满", zhTW = "已滿", en = "Full", ko = "최대"
    };
    private static readonly LocalizedText NoMoney = new LocalizedText
    {
        ja = "所持金不足", zhCN = "金币不足", zhTW = "金幣不足", en = "Not enough coins", ko = "코인 부족"
    };

    public void Setup(ShopManager owner, ItemData item, int price)
    {
        shop = owner;
        data = item;
        finalPrice = price;
        Item_Image.sprite = item.icon;
        priceText.text = price.ToString();
        gameObject.SetActive(true);
    }

    public void RefreshUI(string locale, PlayerVitals? current, int money, SaveData owned)
    {
        Name.text = data.displayName.Get(locale);
        if (data.IsEquipment)
        {
            bool bought = owned.GetItem(data.itemKey) > 0;
            Introduce.text = EquipmentText.Effect(data, locale);
            priceText.text = bought ? EquipmentText.Local(locale, "已购", "已購", "Owned", "購入済", "보유") : finalPrice.ToString();
            if (bought)
            {
                priceText.font = Introduce.font;
                priceText.resizeTextForBestFit = true;
                priceText.resizeTextMinSize = 22;
                priceText.resizeTextMaxSize = 51;
            }
            priceText.color = bought ? new Color(0.52f, 1f, 0.78f) : money < finalPrice ? new Color(1f, 0.72f, 0.27f) : Color.white;
            Item_Image.color = bought ? Color.gray : Color.white;
            return;
        }
        bool heal = data.effectType == ItemEffectType.HealInstant;
        string stat = heal ? "HP" : Purity.Get(locale);
        Introduce.text = $"{stat} +{data.percent:0.##}%";
        if (!current.HasValue) return;

        PlayerVitals before = current.Value;
        PlayerVitals after = before;
        bool canRecover = after.TryRestore(data);
        float from = heal ? before.Health : before.Purity;
        float to = heal ? after.Health : after.Purity;
        float max = heal ? before.MaxHealth : before.MaxPurity;
        string detail = !canRecover ? $"{from:0.#}/{max:0.#}  {Full.Get(locale)}"
            : money < finalPrice ? NoMoney.Get(locale)
            : $"{from:0.#} → {to:0.#}/{max:0.#}";
        Introduce.text += "   " + detail;
        priceText.color = money < finalPrice ? new Color(1f, 0.72f, 0.27f) : Color.white;
        Item_Image.color = canRecover ? Color.white : Color.gray;
    }

    public void Buy()
    {
        if (isActiveAndEnabled && shop != null)
            shop.Buy(data, finalPrice);
    }
}
