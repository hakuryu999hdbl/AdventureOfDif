using UnityEngine;
using UnityEngine.UI;

public class BalanceManager : MonoBehaviour
{
    public static BalanceManager instance { get; private set; }

    [Header("金币")]
    public Text MoneyText;
    public int Money { get; private set; }

    private void Awake()
    {
        instance = this;
        Refresh(SaveManager.LoadGame(GameFlowData.CurrentPlayer).Money);
    }

    private void Refresh(int amount)
    {
        Money = amount;
        MoneyText.text = amount.ToString();
    }

    public bool TrySpend(int price)
    {
        return price >= 0 && ChangeMoney(-price);
    }

    public bool ChangeMoney(int amount)
    {
        // 清敌和区域出口也会更新同一存档。写入前取最新数据，保留这些进度。
        SaveData data = SaveManager.LoadGame(GameFlowData.CurrentPlayer);
        if (data.Money + amount < 0) return false;
        data.Money += amount;
        SaveManager.SaveGame(data);
        Refresh(data.Money);
        return true;
    }
}
