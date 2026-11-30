using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Enemy_2 : EnemyController
{
    public override void EnterBattleState()
    {
        Transform target = GetNearestTarget(attackList);
        if (target == null)
        {
            TransitionToState(patrolState);
            return;
        }

        PlayerController player = target.GetComponent<PlayerController>();
        TransitionToState(CanGrabDownedPlayer(player) ? (EnemyBaseState)attackState : aimThrowSkillState);
    }

    protected override void ResumeAfterInterruption()
    {
        EnterBattleState();
    }

    public override void StartCatchPlayer(PlayerController player)
    {
        if (CanGrabDownedPlayer(player))
            base.StartCatchPlayer(player);
    }

    public bool CanGrabDownedPlayer(PlayerController player)
    {
        return player != null && !player.isDead && !player.isCaptured &&
            player.isHurt && player.hurtPhase == PlayerController.HurtPhase.Down;
    }

    public bool CanAimThrowAt(PlayerController player)
    {
        return player != null && !player.isDead && !player.isCaptured && !player.isHurt;
    }
}
