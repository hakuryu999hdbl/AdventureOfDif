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
    public List<ItemData> shopPool_Sex;
    [SerializeField] private Button exitButton;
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
        bool equipment = type == 3;
        ShopImage.sprite = equipment ? Shop_Sex : type == 2 ? Shop_Common_2 : Shop_Common_1;
        Shop_Line.sprite = equipment ? Shop_Line_2 : Shop_Line_1;

        var available = new List<ItemData>();
        foreach (ItemData item in equipment ? shopPool_Sex : shopPool)
            if (item != null && (equipment ? item.IsEquipment : item.IsConsumable) && !available.Contains(item))
                available.Add(item);

        var buttons = new List<Button> { exitButton };
        foreach (ShopItemUI row in shopRows)
        {
            if (available.Count == 0)
            {
                row.gameObject.SetActive(false);
                continue;
            }

            int index = equipment ? 0 : Random.Range(0, available.Count);
            ItemData item = available[index];
            available.RemoveAt(index);
            int price = equipment ? item.Price : Mathf.RoundToInt(item.Price * Random.Range(priceCoefRange.x, priceCoefRange.y));
            row.Setup(this, item, price);
            buttons.Add(row.GetComponent<Button>());
        }

        // 三件装备只占三行，导航跳过隐藏的第四行。
        for (int i = 0; i < buttons.Count; i++)
        {
            Navigation nav = buttons[i].navigation;
            nav.selectOnUp = buttons[(i + buttons.Count - 1) % buttons.Count];
            nav.selectOnDown = buttons[(i + 1) % buttons.Count];
            buttons[i].navigation = nav;
        }

        RefreshRows();
    }

    private void RefreshRows()
    {
        SaveData owned = GameFlowData.ShopType == 3 ? SaveManager.LoadGame(GameFlowData.CurrentPlayer) : null;
        foreach (ShopItemUI row in shopRows)
            if (row.isActiveAndEnabled)
                row.RefreshUI(locale, GameFlowData.playerVitals, BalanceManager.instance.Money, owned);
    }

    public void Buy(ItemData item, int price)
    {
        if (SceneTransitionController.IsTransitioning) return;

        if (GameFlowData.ShopType == 3)
        {
            if (shopPool_Sex.Contains(item) && BalanceManager.instance.TryBuyEquipment(item, price))
                RefreshRows();
            else
                PurchaseFailed();
            return;
        }

        // 在副本上试算。满值或金币不足均不改变玩家状态。
        if (!(GameFlowData.playerVitals is PlayerVitals vitals) ||
            !vitals.TryRestore(item) || !BalanceManager.instance.TrySpend(price))
        {
            PurchaseFailed();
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

    private static void PurchaseFailed()
    {
        GameFlowData.suppressNextClickSound = true;
        AudioManager.Instance.PlayFX(AudioManager.Instance.SE_falldown);
    }

    private void OnCancel(InputAction.CallbackContext context) => CloseShop();

    public void CloseShop()
    {
        if (!SceneTransitionController.IsTransitioning)
            SceneTransitionController.Load("YYY");
    }
}
