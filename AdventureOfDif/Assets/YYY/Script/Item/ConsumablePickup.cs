using UnityEngine;

[RequireComponent(typeof(CircleCollider2D))]
public class ConsumablePickup : MonoBehaviour
{
    public ItemData data;
    [SerializeField] private SpriteRenderer icon;
    [SerializeField] private Transform marker;
    private Vector3 markerOrigin;

    private void Awake()
    {
        if (data == null || !data.IsConsumable)
        {
            Debug.LogWarning("掉落物没有配置消耗品。", this);
            gameObject.SetActive(false);
            return;
        }

        icon.sprite = data.icon;
        markerOrigin = marker.localPosition;
    }

    private void Update()
    {
        marker.localPosition = markerOrigin + Vector3.up * (0.04f * Mathf.Sin(Time.time * 4f));
    }

    private void OnTriggerEnter2D(Collider2D other) => TryPickUp(other);
    private void OnTriggerStay2D(Collider2D other) => TryPickUp(other);

    private void TryPickUp(Collider2D other)
    {
        // 只认脚下的实体碰撞体，忽略攻击框、交互范围和上身触发器。
        if (!isActiveAndEnabled || other.isTrigger || SceneTransitionController.IsTransitioning ||
            !other.TryGetComponent(out PlayerController player) || player.isDead || RoomGenerator.instance.gameOver)
            return;

        PlayerVitals vitals = new PlayerVitals(player);
        if (!vitals.TryRestore(data)) return;

        gameObject.SetActive(false);
        if (data.effectType == ItemEffectType.HealInstant)
            player.character.Heal(vitals.Health - player.character.currentHealth);
        else
            player.ChangeSex(vitals.Purity - player.currentSex);

        Destroy(gameObject);
    }
}
