using UnityEngine;

// 战斗中从玩家读取，商店中使用跨场景快照。两边的恢复量、上限和满值判定一致。
public struct PlayerVitals
{
    public float Health { get; private set; }
    public float MaxHealth { get; }
    public int Purity { get; private set; }
    public int MaxPurity { get; }

    public PlayerVitals(PlayerController player)
    {
        Health = player.character.currentHealth;
        MaxHealth = player.character.maxHealth;
        Purity = player.currentSex;
        MaxPurity = player.maxSex;
    }

    public bool TryRestore(ItemData item)
    {
        if (item == null || !item.IsConsumable || Health <= 0 || Purity <= 0)
            return false;

        if (item.effectType == ItemEffectType.HealInstant)
        {
            if (Health >= MaxHealth) return false;
            Health = Mathf.Min(MaxHealth, Health + MaxHealth * item.percent / 100f);
        }
        else
        {
            if (Purity >= MaxPurity) return false;
            int amount = Mathf.Max(1, Mathf.RoundToInt(MaxPurity * item.percent / 100f));
            Purity = Mathf.Min(MaxPurity, Purity + amount);
        }
        return true;
    }
}
