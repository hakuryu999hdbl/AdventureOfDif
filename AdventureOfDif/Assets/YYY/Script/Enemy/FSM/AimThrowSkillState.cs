using UnityEngine;

public class AimThrowSkillState : EnemyBaseState
{
    private enum Phase
    {
        Ready,
        Throw,
        Laugh
    }

    private Phase phase;
    private float timer;
    private bool hasSpawned;

    public override void EnterState(EnemyController enemy)
    {
        enemy.SetStateColor(enemy.AimThrowSkillColor);


        phase = Phase.Ready;
        timer = enemy.throwAimTime;
        hasSpawned = false;

        enemy.CleanState();
        enemy.anim.ResetTrigger("catch");
    }

    public override void OnUpdate(EnemyController enemy)
    {
        if (enemy.isDead || enemy.isHurt) return;

        enemy.StopMove();
        if (phase != Phase.Ready)
            return;

        enemy.targetPoint = enemy.GetNearestTarget(enemy.attackList);
        if (enemy.targetPoint == null)
        {
            enemy.TransitionToState(enemy.patrolState);
            return;
        }

        UpdateReady(enemy);
    }

    private void UpdateReady(EnemyController enemy)
    {
        if (enemy is Enemy_2 thrower)
        {
            PlayerController player = enemy.targetPoint.GetComponent<PlayerController>();
            if (thrower.CanGrabDownedPlayer(player))
            {
                enemy.TransitionToState(enemy.attackState);
                return;
            }

            if (!thrower.CanAimThrowAt(player))
            {
                timer = enemy.throwAimTime;
                enemy.anim.SetInteger("skillState", 0);
                enemy.SetAnimState(0);
                if (enemy.throwAimTarget != null)
                    enemy.throwAimTarget.gameObject.SetActive(false);
                return;
            }
        }

        enemy.anim.SetInteger("skillState", 1);
        enemy.SetAnimState(4);
        timer -= Time.deltaTime;

        enemy.throwTargetPos = enemy.targetPoint.position;
        if (enemy.throwAimTarget != null)
        {
            enemy.throwAimTarget.position = enemy.throwTargetPos;
            enemy.throwAimTarget.gameObject.SetActive(true);
        }
        enemy.FaceToPosition(enemy.throwTargetPos);

        if (timer <= 0f)
        {
            phase = Phase.Throw;
            enemy.anim.SetInteger("skillState", 2);

            if (enemy.throwAimTarget != null)
                enemy.throwAimTarget.gameObject.SetActive(false);
        }
    }

    public void SpawnThrowExplosion(EnemyController enemy)
    {
        if (phase != Phase.Throw || hasSpawned) return;
        hasSpawned = true;

        if (enemy.throwExplosionPrefab != null && enemy.throwObject != null && enemy.throwPoint != null)
            enemy.throwObject.Launch(enemy.throwPoint.position, enemy.throwTargetPos);
    }

    public void StartLaugh(EnemyController enemy)
    {
        if (phase != Phase.Throw) return;

        phase = Phase.Laugh;
        enemy.anim.SetInteger("skillState", 3);
    }

    public bool IsLaughing => phase == Phase.Laugh;

    public override void ExitState(EnemyController enemy)
    {
        enemy.StopMove();
        enemy.anim.SetInteger("skillState", 0);
        enemy.SetAnimState(0);

        if (enemy.throwAimTarget != null)
            enemy.throwAimTarget.gameObject.SetActive(false);
    }
}
