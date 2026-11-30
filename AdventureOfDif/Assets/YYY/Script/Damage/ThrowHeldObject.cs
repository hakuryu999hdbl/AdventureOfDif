using System.Collections.Generic;
using UnityEngine;
using static GrabbableObject;

public class ThrowHeldObject : MonoBehaviour
{
    private const float LaunchSpeed = 10f;
    private const float Gravity = 20f;
    private const float WallCheckDistance = 0.25f;
    private const float WallBounceDamping = 0.45f;

    public GameObject impactEffect;
    public SpriteRenderer spriteRenderer;
    public Sprite tanker, inbox;
    public GameObject Inbox;

    [SerializeField] private Collider2D damageCollider;
    [SerializeField, Min(0f)] private float damageHeight = 2f;

    [Header("是否不改变贴图")]
    public bool DoNotChangeImage = false;

    private Rigidbody2D body;
    private ContactFilter2D wallFilter;
    private readonly List<RaycastHit2D> wallHits = new List<RaycastHit2D>(4);
    private Vector3 groundSpritePosition;
    private GrabbableType heldItemType;
    private float height;
    private float verticalSpeed;
    private bool isFlying;
    private bool hasLanded;

    public void Launch(GrabbableType item)
    {
        if (!DoNotChangeImage)
            spriteRenderer.sprite = item == GrabbableType.Tanker ? tanker : inbox;

        // 刚体留在地面，只有贴图沿抛物线升降。
        body = GetComponent<Rigidbody2D>();
        body.constraints |= RigidbodyConstraints2D.FreezePositionY;
        body.velocity = new Vector2(body.velocity.x, 0f);
        wallFilter.SetLayerMask(LayerMask.GetMask("Map"));
        wallFilter.useTriggers = false;
        groundSpritePosition = spriteRenderer.transform.localPosition;

        heldItemType = item;
        verticalSpeed = LaunchSpeed;
        isFlying = true;
    }

    private void FixedUpdate()
    {
        if (!isFlying)
            return;

        if (hasLanded)
        {
            FinishLanding();
            return;
        }

        float step = Time.fixedDeltaTime;
        height = Mathf.Max(0f, height + (verticalSpeed - 0.5f * Gravity * step) * step);
        verticalSpeed -= Gravity * step;
        spriteRenderer.transform.localPosition = groundSpritePosition + Vector3.up * height;

        damageCollider.enabled = height <= damageHeight;
        if (height > 0f)
        {
            BounceOffWall(step);
            return;
        }

        // 落点保留一个物理步，让伤害碰撞体完成判定。
        hasLanded = true;
        body.velocity = Vector2.zero;
    }

    private void BounceOffWall(float step)
    {
        float speed = body.velocity.x;
        if (Mathf.Approximately(speed, 0f))
            return;

        Vector2 direction = speed > 0f ? Vector2.right : Vector2.left;
        float distance = Mathf.Max(WallCheckDistance, Mathf.Abs(speed) * step);
        Physics2D.Raycast(body.position, direction, wallFilter, wallHits, distance);

        foreach (RaycastHit2D hit in wallHits)
        {
            // 出生点若在碰撞体内，允许先离开，避免原地反复反弹。
            if (hit.fraction == 0f)
                continue;

            body.velocity = new Vector2(-speed * WallBounceDamping, 0f);
            return;
        }
    }

    private void FinishLanding()
    {
        isFlying = false;
        damageCollider.enabled = false;

        if (heldItemType == GrabbableType.Inbox)
        {
            GameObject obstacle = Instantiate(Inbox, transform.position, Quaternion.identity);
            GrabbableObject grabbable = obstacle.GetComponent<GrabbableObject>();
            grabbable.SetSkin(GrabbableType.Inbox);
            grabbable.isInitialized = true;
        }
        else if (impactEffect != null)
        {
            GameObject effect = Instantiate(impactEffect, transform.position, Quaternion.identity);
            Destroy(effect, 1.2f);
        }

        Destroy(gameObject);
    }
}
