using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ShopManager : MonoBehaviour
{
    [Header("商店类别")]
    public Image ShopImage;
    public Image Shop_Line;
    [SerializeField] private GameObject healScreen;
    public Sprite Shop_Sex, Shop_Common_1, Shop_Common_2, Shop_Line_1, Shop_Line_2;

    [Header("本次上架")]
    public List<ShopItemUI> shopRows;
    public List<ItemData> shopPool;
    public List<ItemData> shopPool_Sex; // 装备商店预留
    public Vector2 priceCoefRange = new Vector2(1f, 1.5f);
    [SerializeField] private InputActionAsset inputActions;

    private InputAction cancel;
    private string locale;

    private void OnEnable()
    {
        // 使用当前 EventSystem 已启用的动作，离店时移除本场景的监听。
        cancel = inputActions.FindAction("UI/Cancel", true);
        cancel.performed += OnCancel;
    }

    private void OnDisable()
    {
        cancel.performed -= OnCancel;
    }

    private void Start()
    {
        locale = PlayerPrefs.GetInt("language") switch
        {
            0 => "ja",
            1 => "zhCN",
            2 => "zhTW",
            4 => "ko",
            _ => "en"
        };

        int type = GameFlowData.ShopType;
        ShopImage.sprite = type == 2 ? Shop_Common_2 : Shop_Common_1;
        Shop_Line.sprite = Shop_Line_1;

        var available = new List<ItemData>();
        if (type == 1 || type == 2)
        {
            foreach (ItemData item in shopPool)
                if (item != null && item.IsConsumable && !available.Contains(item))
                    available.Add(item);
        }

        foreach (ShopItemUI row in shopRows)
        {
            if (available.Count == 0)
            {
                row.gameObject.SetActive(false);
                continue;
            }

            int index = Random.Range(0, available.Count);
            ItemData item = available[index];
            available.RemoveAt(index);
            int price = Mathf.RoundToInt(item.Price * Random.Range(priceCoefRange.x, priceCoefRange.y));
            row.Setup(this, item, price);
        }

        RefreshRows();
    }

    private void RefreshRows()
    {
        foreach (ShopItemUI row in shopRows)
            if (row.isActiveAndEnabled)
                row.RefreshUI(locale, GameFlowData.playerVitals, BalanceManager.instance.Money);
    }

    public void Buy(ItemData item, int price)
    {
        if (SceneTransitionController.IsTransitioning) return;

        // 在副本上试算。满值或金币不足均不改变玩家状态。
        if (!(GameFlowData.playerVitals is PlayerVitals vitals) ||
            !vitals.TryRestore(item) || !BalanceManager.instance.TrySpend(price))
        {
            GameFlowData.suppressNextClickSound = true;
            AudioManager.Instance.PlayFX(AudioManager.Instance.SE_falldown);
            return;
        }

        GameFlowData.playerVitals = vitals;
        if (item.effectType == ItemEffectType.HealInstant)
        {
            // 连续购买时从头播放回血动画，结束后由动画事件隐藏。
            healScreen.SetActive(false);
            healScreen.SetActive(true);
        }
        RefreshRows();
    }

    private void OnCancel(InputAction.CallbackContext context) => CloseShop();

    public void CloseShop()
    {
        if (!SceneTransitionController.IsTransitioning)
            SceneTransitionController.Load("YYY");
    }
}
