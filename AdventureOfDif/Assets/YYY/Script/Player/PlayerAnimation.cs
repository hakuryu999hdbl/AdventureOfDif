using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerAnimation : MonoBehaviour
{
    private const string AttackLayer = "Attack Layer";
    private static readonly int DashAttackState = Animator.StringToHash("Attack Layer.run_attack");

    [Header("联系玩家脚本")]
    public Animator anim;
    public PlayerController playerController;
    float moveSpeedValue;

    // Start is called before the first frame update
    void Start()
    {
        anim = GetComponent<Animator>();
    }

    // Update is called once per frame
    void Update()
    {
        Vector2 velocity = playerController.rb.velocity;
        moveSpeedValue = velocity.magnitude;

        anim.SetFloat("Speed", moveSpeedValue);
        anim.SetBool("isDead", playerController.isDead);
        anim.SetBool("isAttack", playerController.isAttack);
        anim.SetBool("isDashAttack", playerController.isDashAttack);
        anim.SetBool("IsGrabbing", playerController.isGrabbing);
    }

    public void PlayHurt()
    {
        anim.SetBool("hurt", true);
        anim.SetInteger("hurtType", Random.Range(1, 3));
    }
    public void PlayFly()
    {
        anim.SetBool("hurt", true);
        anim.SetInteger("hurtType", 3);
    }
    public void EndHurt()
    {
        anim.SetBool("hurt", false);
        anim.SetBool("down", false);
        anim.SetInteger("hurtType", 0);
    }

    public bool IsAttackLayerIdle()
    {
        int layer = anim.GetLayerIndex(AttackLayer);
        return layer >= 0 && !anim.IsInTransition(layer) &&
            anim.GetCurrentAnimatorStateInfo(layer).IsName("Attack Layer.Attack State");
    }

    public bool TryPlayDashAttack()
    {
        if (playerController.isGrabbing || !IsAttackLayerIdle())
            return false;

        int layer = anim.GetLayerIndex(AttackLayer);
        if (!anim.HasState(layer, DashAttackState))
        {
            return false;
        }

        anim.ResetTrigger("attack");
        anim.Play(DashAttackState, layer, 0f);
        return true;
    }

    public bool IsPlayingDashAttack()
    {
        int layer = anim.GetLayerIndex(AttackLayer);
        return layer >= 0 && anim.GetCurrentAnimatorStateInfo(layer).fullPathHash == DashAttackState;
    }

    public void ClearAttackTriggers()
    {
        anim.ResetTrigger("attack");
        anim.ResetTrigger("throw");
    }

    public void PlayAttack()
    {
        anim.SetTrigger("attack");
    }

    public void PlayThrow()
    {
        anim.ResetTrigger("attack");
        anim.SetTrigger("throw");
    }

}
