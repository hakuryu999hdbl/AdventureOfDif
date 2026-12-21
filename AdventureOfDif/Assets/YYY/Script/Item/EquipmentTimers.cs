using System.Collections.Generic;
using UnityEngine;

// 一次游戏内按装备计时。换槽、换区和逛商店都不会重置已开始的计时。
public sealed class EquipmentTimers
{
    private sealed class Timer
    {
        public float remaining;
        public float elapsed;
        public int ticks;
    }

    private readonly Dictionary<string, Timer> running = new Dictionary<string, Timer>();

    public void Clear() => running.Clear();

    public float Remaining(ItemData item) =>
        item != null && running.TryGetValue(item.itemKey, out var timer) ? timer.remaining : 0;

    public bool Active(ItemData item) => item != null &&
        running.TryGetValue(item.itemKey, out var timer) && timer.ticks < item.duration;

    public bool TryActivate(ItemData item, PlayerController player)
    {
        if (item == null || !item.IsEquipment || running.ContainsKey(item.itemKey) ||
            player.isDead || player.character.currentHealth <= 0 || player.currentSex <= 0)
            return false;

        switch (item.effectType)
        {
            case ItemEffectType.HealOverTime:
                if (player.character.currentHealth >= player.character.maxHealth ||
                    player.currentSex <= item.purityCostPerSecond) return false;
                break;
            case ItemEffectType.RestorePurityOverTime:
                if (player.currentSex >= player.maxSex) return false;
                break;
            case ItemEffectType.RestorePurity:
                if (player.currentSex >= player.maxSex) return false;
                player.ChangeSex(Mathf.RoundToInt(player.maxSex * item.percent / 100f));
                break;
            default:
                return false;
        }

        running.Add(item.itemKey, new Timer { remaining = Mathf.Max(item.cooldown, item.duration) });
        return true;
    }

    public void Advance(ItemData item, PlayerController player, float delta)
    {
        if (!running.TryGetValue(item.itemKey, out var timer)) return;

        timer.remaining -= delta;
        timer.elapsed += delta;
        // 按完整秒结算，低帧率时也不会漏掉最后一跳。
        while (timer.ticks < Mathf.FloorToInt(item.duration) &&
               (timer.elapsed >= timer.ticks + 1 || timer.remaining <= 0))
        {
            timer.ticks++;
            if (item.effectType == ItemEffectType.HealOverTime)
            {
                // 满血不消耗未堕落值，也不能因香薰触发战败。
                if (player.character.currentHealth >= player.character.maxHealth ||
                    player.currentSex <= item.purityCostPerSecond) continue;

                player.ChangeSex(-item.purityCostPerSecond);
                player.character.Heal(item.amount);
            }
            else if (item.effectType == ItemEffectType.RestorePurityOverTime)
            {
                player.ChangeSex(item.amount);
            }
        }
        if (timer.remaining <= 0) running.Remove(item.itemKey);
    }
}
