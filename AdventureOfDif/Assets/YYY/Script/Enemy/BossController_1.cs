using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Cinemachine;

public class BossController_1 : MonoBehaviour
{

 
    public enum BossPhase
    {
        Phase1_Battle,
        Phase2_Summon,
        Phase3_Barrage,
        Dead,
        ReturningFromBarrage
    }

    [Header("Boss位置")]
    public Transform truckPoint;
    [SerializeField] private SpriteRenderer truckCover;
    private SortingGroup truckBossSorting;
    private int groundSortingOrder;

    [Header("Boss")]
    public Boss_1 boss;
    public Character bossCharacter;
    public Transform BossTransform;

    [Header("区域清敌存档")]
    [SerializeField] private EncounterAreaId areaId;
    [SerializeField, Min(1)] private int encounterNumber = 1;
    [SerializeField, Tooltip("拖入两个 AreaExit 所属的 Go 根物体。")]
    private GameObject[] exits;

    [Header("AVG")]
    [SerializeField] private int introDialogue;
    [SerializeField] private int defeatedDialogue;

    [Header("阶段")]
    public BossPhase currentPhase = BossPhase.Phase1_Battle;



    [Header("阶段循环")]
    public float[] phaseHealthRates = { 0.75f, 0.5f, 0.25f };

    // 当前已经触发到第几次血量循环
    private int phaseCycleIndex = 0;

    [System.Serializable]
    private sealed class MinionWave
    {
        public GameObject[] enemies;
    }

    [SerializeField] private MinionWave[] minionWaves;
    public Transform[] minionSpawnPoints;

    private List<GameObject> aliveMinions = new List<GameObject>();

    private bool minionsSpawned = false;



    [Header("阶段3 弹幕")]
    public Transform barrageLeftPoint;
    public Transform barrageRightPoint;

    public int barrageRoundCount = 4;

    private int currentBarrageRound;
    private bool barrageGoingRight;



    private void Update()
    {
        if (boss == null || bossCharacter == null || boss.isAVGPaused || boss.isDead)
            return;

        switch (currentPhase)
        {
            case BossPhase.Phase1_Battle:

                CheckPhase1();
                break;


            case BossPhase.Phase2_Summon:

                CheckMinions();
                break;
        }
    }


    // =========================
    // Phase 1
    // =========================
    void CheckPhase1()
    {
        if (minionWaves == null || phaseCycleIndex >= phaseHealthRates.Length || phaseCycleIndex >= minionWaves.Length)
            return;

        if (bossCharacter.currentHealth <= bossCharacter.maxHealth * phaseHealthRates[phaseCycleIndex])
        {
            phaseCycleIndex++;

            StartPhase2();
        }
    }

    public float LimitHealthAfterHit(float healthAfterHit)
    {
        if (minionWaves == null || phaseCycleIndex >= phaseHealthRates.Length || phaseCycleIndex >= minionWaves.Length)
            return healthAfterHit;

        float threshold = bossCharacter.maxHealth * phaseHealthRates[phaseCycleIndex];
        return Mathf.Min(bossCharacter.currentHealth, Mathf.Max(healthAfterHit, threshold));
    }

    // =========================
    // Phase 2
    // =========================
    void StartPhase2()
    {

        currentPhase = BossPhase.Phase2_Summon;


        // 玩家不能操作
        player.DisableGameplayInput();
        player.rb.velocity = Vector2.zero;

        // 演出只移动动画对象，镜头跟随实际显示的 Boss。
        cameraControl.SetFollowTarget(boss.anim.transform);



        // ★Boss进入场外状态
        boss.isBossAir = true;
        boss.shadow.gameObject.SetActive(false);

        //★Boss清理自身巡逻/攻击/技能状态
        boss.CleanState();

        // Boss停止战斗
        boss.StopMove();

        // ★强制结束当前受击/击飞动画
        boss.ClearHitState();


        // ★Skill Layer开始跳走
        boss.anim.SetBool("truckMockeryOne", Random.Range(0, 2) == 0);
        boss.anim.SetTrigger("jumpOut");

        minionsSpawned = false;
    }

    // =========================
    // Phase 3
    // =========================
    public void StartPhase3()
    {
        currentPhase = BossPhase.Phase3_Barrage;

        boss.isBossAir = true;

        boss.CleanState();
        boss.StopMove();
        boss.ClearHitState();

        currentBarrageRound = 0;
        boss.Barrage.SetActive(false);

        // 第一站左边
        barrageGoingRight = false;

        boss.anim.SetTrigger("barrageJumpOut");
    }

    public void MoveBossToBarragePoint()
    {
        Transform point = barrageGoingRight
            ? barrageRightPoint
            : barrageLeftPoint;

        // ★整个Boss移动
        boss.transform.position = point.position;

        // ★动画器恢复自己正常的局部位置
        boss.anim.transform.localPosition =
            boss.animOriginalLocalPosition;


        // ★右边：朝左
        if (barrageGoingRight)
        {
            boss.transform.localScale =
                new Vector3(-1, 1, 1);
        }
        // ★左边：朝右
        else
        {
            boss.transform.localScale =
                new Vector3(1, 1, 1);
        }


    }
    public void PlayBarrageSweep(BossBarrage barrage)
    {
        Transform from = barrageGoingRight ? barrageRightPoint : barrageLeftPoint;
        Transform to = barrageGoingRight ? barrageLeftPoint : barrageRightPoint;
        barrage.PlaySweep(from.position, to.position);
    }

    public void BarrageAttackOver()
    {
        if (currentPhase != BossPhase.Phase3_Barrage)
            return;

        currentBarrageRound++;
        StartCoroutine(FinishBarrageRound());
    }

    private IEnumerator FinishBarrageRound()
    {
        BossBarrage barrage = boss.Barrage.GetComponent<BossBarrage>();
        yield return new WaitWhile(() => barrage.IsPlaying);

        if (currentPhase != BossPhase.Phase3_Barrage)
            yield break;

        // 达到次数，结束Phase3
        if (currentBarrageRound >= barrageRoundCount)
        {
            EndPhase3();
            yield break;
        }

        // 下一次换另一边
        barrageGoingRight = !barrageGoingRight;

        // 再次跳走
        boss.anim.SetTrigger("barrageJumpOut");
    }




    private void StartNextBarrage()
    {
        if (currentPhase != BossPhase.Phase3_Barrage)
            return;

        boss.anim.SetTrigger("barrageJumpOut");
    }




    public void SpawnMinions()
    {
        if (currentPhase != BossPhase.Phase2_Summon || minionsSpawned)
            return;

        aliveMinions.Clear();
        GameObject[] minionPrefabs = minionWaves[phaseCycleIndex - 1].enemies;

        for (int i = 0; i < minionPrefabs.Length; i++)
        {
            Transform point =
                minionSpawnPoints[i % minionSpawnPoints.Length];

            GameObject enemy = Instantiate(
                minionPrefabs[i],
                point.position,
                Quaternion.identity
            );

            aliveMinions.Add(enemy);
        }

        // ★确定真的召唤过了
        minionsSpawned = true;

        // ★镜头还给玩家
        cameraControl.FollowPlayer();

        // ★恢复操作
        player.EnableGameplayInput();
    }


    void CheckMinions()
    {
        // ★Boss还没完成召唤，不检测“全灭”
        if (!minionsSpawned)
            return;

        aliveMinions.RemoveAll(enemy => enemy == null);

        int skillLayer = boss.anim.GetLayerIndex("Skill Layer");
        if (aliveMinions.Count == 0 && boss.anim.GetCurrentAnimatorStateInfo(skillLayer).IsName("Skill Layer.normalstand"))
        {
            EndPhase2();
        }
    }

    public void ApplyTruckCover()
    {
        if (truckCover == null || truckBossSorting != null)
            return;

        truckBossSorting = boss.anim.GetComponentInParent<SortingGroup>();
        if (truckBossSorting == null)
            return;

        groundSortingOrder = truckBossSorting.sortingOrder;
        truckBossSorting.sortingOrder = truckCover.sortingOrder - 1;
    }


    void EndPhase2()
    {
        // 防止 Update 每帧重复调用
        minionsSpawned = false;

        if (truckBossSorting != null)
        {
            truckBossSorting.sortingOrder = groundSortingOrder;
            truckBossSorting = null;
        }

        // 恢复动画器出生时的局部位置
        boss.anim.transform.localPosition =
            boss.animOriginalLocalPosition;

        // Boss从卡车跳回场地
        boss.anim.SetTrigger("jumpIn");
    }


    void EndPhase3()
    {
        currentPhase = BossPhase.ReturningFromBarrage;
        // 弹幕动画所在状态没有 jumpIn 触发器转换，直接进入原有回场动画。
        boss.anim.Play("Skill Layer.jump_In", boss.anim.GetLayerIndex("Skill Layer"), 0f);
    }


    public void FinishPhase2()
    {
        if (currentPhase != BossPhase.Phase2_Summon && currentPhase != BossPhase.ReturningFromBarrage)
            return;

        boss.isBossAir = false;
        boss.shadow.gameObject.SetActive(true);

        // 前两波结束后保留弹幕，最后一波结束后直接回到地面战斗。
        if (currentPhase == BossPhase.Phase2_Summon && phaseCycleIndex < minionWaves.Length)
        {
            StartPhase3();
            return;
        }

        currentPhase = BossPhase.Phase1_Battle;

        boss.EnterBattleState();
    }


    [Header("Boss演出相机")]
    public CameraControl cameraControl;




    public PlayerController player;

    private void Awake()
    {
        bool cleared = SaveManager.IsEncounterCleared(areaId, encounterNumber);
        if (cleared)
        {
            currentPhase = BossPhase.Dead;
            BossTransform.gameObject.SetActive(false);
        }

        SetExitsActive(cleared);
    }

    private void Start()
    {
        if (currentPhase == BossPhase.Dead)
            return;

        player = RoomGenerator.instance.player;
        cameraControl = RoomGenerator.instance.cameraControl;

        if (bossCharacter != null)
        {
            bossCharacter.OnDie.AddListener(OnBossDefeated);
            UIManager.instance.SetBossHealthTarget(bossCharacter);
        }

        if (introDialogue > 0)
            UIManager.instance.OpenAVG(introDialogue, pauseEnemiesImmediately: true);
    }

    private void OnDestroy()
    {
        if (bossCharacter != null)
            bossCharacter.OnDie.RemoveListener(OnBossDefeated);
    }

    private void OnBossDefeated()
    {
        if (currentPhase == BossPhase.Dead)
            return;

        currentPhase = BossPhase.Dead;
        UIManager.instance.SetBossHealthTarget(null);
        SaveManager.SaveEncounterClear(areaId, encounterNumber);
        if (defeatedDialogue > 0)
            StartCoroutine(PlayDefeatedDialogue());
        else
            SetExitsActive(true);
    }

    private IEnumerator PlayDefeatedDialogue()
    {
        UIManager ui = UIManager.instance;
        yield return new WaitUntil(() => ui.CurrentChooseMenu != UIManager.AvgMenuState);
        ui.OpenAVG(defeatedDialogue, pauseEnemiesImmediately: true);
        yield return new WaitUntil(() => ui.CurrentChooseMenu != UIManager.AvgMenuState);
        SetExitsActive(true);
    }

    private void SetExitsActive(bool active)
    {
        if (exits == null)
            return;

        foreach (GameObject exit in exits)
        {
            if (exit != null)
                exit.SetActive(active);
        }
    }
}
