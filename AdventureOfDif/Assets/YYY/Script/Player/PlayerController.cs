using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Events;

public class PlayerController : MonoBehaviour
{

    [Header("基础属性")]
    public CharacterSkin characterSkin;

    public Rigidbody2D rb;
    public float walkSpeed = 2.4f;

    public float runSpeed = 5f;
    public float grabSpeed = 2.4f;


    [Header("死亡判定")]
    public PlayerAnimation playerAnimation;

    [Header("冲刺攻击")]
    public float dashAttackSpeed = 2f;
    public float dashAttackMoveTime = 1.0f;

    public LayerMask mapLayer;

    private Vector2 dashDir;

    [Header("状态")]
    public bool isAttack = false;//攻击的时候不能XXX
    public bool isDashAttack = false;//冲刺攻击
    public bool isWalk = false;
    public bool isHurt = false;
    public bool isDead = false;
    public bool isGrabbing = false;

    void Start()
    {
        //character = GetComponent<Character>();
        rb = GetComponent<Rigidbody2D>();

        RoomGenerator.instance.player = this;
        UIManager.instance.UpdateSexBar(currentSex, maxSex);
    }


    public void Update()
    {

        inputDirection = inputControl.Gameplay.Move.ReadValue<Vector2>();


    }//输入用Update（听）

    public void FixedUpdate()
    {
        if (isCaptured && (catchingEnemy == null || !catchingEnemy.isActiveAndEnabled ||
            catchingEnemy.isDead || catchingEnemy.capturedPlayer != this))
            ExitCapturedState(Vector2.zero);

        if (isCritical)
        {
            ChangeCritical(-3);//自然下降爆气值（其实也是更新）
        }
        else 
        {
            ChangeCritical(-1);//自然下降爆气值（其实也是更新）
        }

      

        if (isDead || isCaptured)
        {
            rb.velocity = Vector2.zero;


            if (isStruggling)
            {
                //ChangeStruggle(-1);
            }//被捕获

            // 只要已经处于抓取循环，就增长淫乱值
            if (isCaptured && captureLoopStarted)
            {
                ChangeSex(-2);
            }


            return;
        }//被抓住/死亡后不能滑行


        // ChangeSex(1); // 暂停未堕落值的自然回复，保留玻璃爱心的恢复效果。
     

        if (isHurt)
        {
            rb.velocity = Vector2.zero;

            if (UpdateHurtMotion())
            {
                OnDamageOver();
            }

            return;
        }


        if (!isHurt && !isAttack)
        {
            Move();
        }
        else if (isAttack && !isDashAttack)
        {
            rb.velocity = Vector2.zero;//攻击的时候刚体清零
        }




        CheckState();

    }//每帧执行动作用FixedUpdate（做）





    private void Move()
    {
        if (isCaptured) return;//抓取封锁

        float movementSpeed = inputControl.Gameplay.WalkButton.IsPressed() ? walkSpeed : runSpeed;
        float currentSpeed = isGrabbing ? grabSpeed : movementSpeed;

        rb.velocity = inputDirection.normalized * currentSpeed;


        if (inputDirection.x > 0)
        {
            transform.localScale = new Vector3(1, 1, 1);
        }
        else if (inputDirection.x < 0)
        {
            transform.localScale = new Vector3(-1, 1, 1);
        }
    }


    void CheckState()
    {

    }


    public void OnDamageOver()
    {
        isHurt = false;
        hurtPhase = HurtPhase.None;

        playerAnimation.EndHurt();

        ResetFakeHeight();
        ResetShadow();

        RedScreen.SetActive(false);

    }//受伤后恢复



    /// <summary>
    /// 投掷系统
    /// </summary>
    #region
    [Header("投掷物品")]
    public GameObject Obstacle_Attack;

    GrabbableObject.GrabbableType heldItemType;

    public bool TryGrabObject(GrabbableObject.GrabbableType item)
    {
        if (isGrabbing || isAttack || isDashAttack || isHurt || isDead ||
            isCaptured || isStruggling || !playerAnimation.IsAttackLayerIdle())
            return false;

        attackPressPending = false;
        playerAnimation.ClearAttackTriggers();
        isGrabbing = true;
        heldItemType = item;
        characterSkin.ShowCurrentAll(heldItemType);
        frameEvents._Attack_pick();
        return true;
    }


    // grab_throw 动画事件
    public void ThrowHeldObject()
    {
        if (!isGrabbing) return;
        if (isHurt || isDead) return;

        SpawnHeldObject(4f, 2f);
    }

    // 受伤掉落
    public void ForceDropHeldObject()
    {
        if (!isGrabbing) return;

        SpawnHeldObject(2.5f, 1.5f);
    }

    private void SpawnHeldObject(float xSpeed, float ySpeed)
    {
        GameObject obj = Instantiate(Obstacle_Attack, transform.position, Quaternion.identity);

        float dir = transform.localScale.x > 0 ? 1f : -1f;

        Rigidbody2D rb = obj.GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.simulated = true;
            rb.velocity = new Vector2(xSpeed * dir, ySpeed);
        }

        ThrowHeldObject script = obj.GetComponent<ThrowHeldObject>();
        if (script != null)
        {
            script.Launch(heldItemType);
        }

        isGrabbing = false;
        playerAnimation.ClearAttackTriggers();

        // 如果以后有隐藏手持物
        // characterSkin.HideGrabObject();
    }


    #endregion


    /// <summary>
    /// 2.5D受击假物理
    /// </summary>
    #region
    [Header("2.5D受击假物理")]
    [Tooltip("Spine或显示用身体根节点。假高度只移动它，不移动Enemy本体。")]
    public Transform bodyRoot;
    [Tooltip("地面水平击退速度衰减。越大越快停。")]
    public float hurtGroundFriction = 8f;
    [Tooltip("假重力。越大落地越快。")]
    public float fakeGravity = 20f;
    [Tooltip("落地后倒地/硬直追加时间。")]
    public float knockDownTime = 0.35f;
    [Tooltip("是否检测墙壁反弹。")]
    public bool useWallBounce = true;
    [Tooltip("墙壁/障碍层。建议填Map/Obstacle。")]
    public LayerMask hurtWallMask;
    [Tooltip("墙壁检测距离。")]
    public float wallCheckDistance = 0.25f;
    [Tooltip("撞墙反弹保留速度比例。")]
    public float wallBounceDamping = 0.45f;

    private Vector3 bodyRootStartLocalPos;
    private Vector2 hurtGroundVelocity;
    private float fakeHeight;
    private float fakeVerticalVelocity;
    private float hurtTimer;
    private float downTimer;
    private bool hasLanded;
    private bool hasHitWall;//撞墙触发声音


    public void StartHurtMotion(Attack attack)
    {
        if (attack == null) return;

        //StopMove();

        isHurt = true;
        hasLanded = false;
        hasHitWall = false; // 新的一次受击允许播放一次撞墙声
        downTimer = 0f;

        float dir = transform.position.x >= attack.transform.position.x ? 1f : -1f;

        hurtGroundVelocity = new Vector2(dir * attack.knockbackX, 0f);
        fakeVerticalVelocity = attack.knockbackY;
        fakeHeight = 0.01f;
        hurtTimer = Mathf.Max(attack.hurtTime, 0.05f);

        if (attack.clearVelocity && rb != null)
            rb.velocity = Vector2.zero;

        if (bodyRoot != null)
            bodyRootStartLocalPos = bodyRoot.localPosition;
    }//受击飞起

    public bool UpdateHurtMotion()
    {
        UpdateAirSorting();
        UpdateHurtGroundMove();
        hurtTimer -= Time.deltaTime;


        UIManager.instance.UpdateDownRecoverBar(
       downTimer,
       knockDownTime
   );


        if (hurtPhase == HurtPhase.Hurt)
            return hurtTimer <= 0f;

        if (hurtPhase == HurtPhase.Fly)
        {
            UpdateFakeHeight();
            return false;
        }

        if (hurtPhase == HurtPhase.Down)
        {
            downTimer -= Time.deltaTime;

            if (downTimer <= 0f)
            {
                downTimer = 0f;

                // ★开始起身，倒地条立即消失
                UIManager.instance.HideDownRecover();

                hurtPhase = HurtPhase.GetUp;
                characterSkin.canAnimEndHurt = true;

                playerAnimation.anim.SetInteger("hurtType", 0);
                playerAnimation.anim.SetBool("down", false);
            }

            return false;
        }

        return false;
    }//这个是持续检测，目前好像只有受伤状态下会这样

    private void UpdateHurtGroundMove()
    {
        if (hurtGroundVelocity.sqrMagnitude <= 0.0001f) return;

        Vector2 move = hurtGroundVelocity * Time.deltaTime;

        if (useWallBounce && hurtWallMask.value != 0)
        {
            Vector2 dir = hurtGroundVelocity.normalized;
            RaycastHit2D hit = Physics2D.Raycast(transform.position, dir, wallCheckDistance, hurtWallMask);//打到墙上反弹一点

            if (hit.collider != null)
            {
                // 每次受击最多播放一次撞墙声音
                if (!hasHitWall)
                {
                    hasHitWall = true;

                    frameEvents._Attack_hit();

                }

                hurtGroundVelocity.x = -hurtGroundVelocity.x * wallBounceDamping;
                move = hurtGroundVelocity * Time.deltaTime;
            }
        }

        transform.position += (Vector3)move;

        hurtGroundVelocity = Vector2.MoveTowards(
            hurtGroundVelocity,
            Vector2.zero,
            hurtGroundFriction * Time.deltaTime
        );
    }//横向击退

    [Header("空中排序")]
    public Renderer spineRenderer;
    public int groundOrder = 0;
    public int airOrder = 1;

    private void UpdateAirSorting()
    {
        if (spineRenderer == null) return;

        if (fakeHeight > 0.01f)
            spineRenderer.sortingOrder = airOrder;
        else
            spineRenderer.sortingOrder = groundOrder;
    }//空中排序

    private void UpdateFakeHeight()
    {
        if (bodyRoot == null)
        {
            fakeHeight = 0f;
            fakeVerticalVelocity = 0f;
            return;
        }

        fakeVerticalVelocity -= fakeGravity * Time.deltaTime;
        fakeHeight += fakeVerticalVelocity * Time.deltaTime;

        if (fakeHeight <= 0f)
        {
            fakeHeight = 0f;
            fakeVerticalVelocity = 0f;

            if (hurtPhase == HurtPhase.Fly)
            {
                hurtPhase = HurtPhase.Down;
                downTimer = knockDownTime;

                playerAnimation.anim.SetBool("down", true);
                frameEvents._SE_falldown();//落地声
                                         

                // ★倒地恢复UI
                BeginRecoveryDirectionInput();
                UIManager.instance.ShowDownRecover();
                UIManager.instance.UpdateDownRecoverBar(
                    downTimer,
                    knockDownTime
                );
            }
        }

        Vector3 localPos = bodyRootStartLocalPos;
        localPos.y += fakeHeight;
        bodyRoot.localPosition = localPos;

        UpdateShadow();
    }//模拟高度

    private void ResetFakeHeight()
    {
        hurtGroundVelocity = Vector2.zero;
        fakeHeight = 0f;
        fakeVerticalVelocity = 0f;
        hurtTimer = 0f;
        downTimer = 0f;
        hasLanded = false;

        if (bodyRoot != null)
            bodyRoot.localPosition = bodyRootStartLocalPos;
    }//重置模拟高度


    [Header("影子控制")]
    public Transform shadow;
    public Vector2 shadowBaseScale = Vector2.one;
    public float shadowMinScale = 0.3f;
    public float maxJumpHeight = 3f;

    void UpdateShadow()
    {
        if (shadow == null)
            return;

        // 跟随敌人地面位置
        shadow.position = new Vector3(
            transform.position.x,
            shadow.position.y,
            transform.position.z
        );

        // 根据高度缩放
        float t = Mathf.Clamp01(fakeHeight / maxJumpHeight);

        float scale = Mathf.Lerp(
            1f,
            shadowMinScale,
            t
        );

        shadow.localScale = shadowBaseScale * scale;

        SpriteRenderer sr = shadow.GetComponent<SpriteRenderer>();

        if (sr != null)
        {
            Color c = sr.color;

            c.a = Mathf.Lerp(
                1f,
                0.5f,
                t
            );

            sr.color = c;
        }
    }

    private void ResetShadow()
    {
        if (shadow != null)
        {
            shadow.localScale = shadowBaseScale;

            SpriteRenderer sr = shadow.GetComponent<SpriteRenderer>();

            if (sr != null)
            {
                Color c = sr.color;
                c.a = 1f;
                sr.color = c;
            }
        }
    }

    #endregion




    /// <summary>
    /// 被抓住状态
    /// </summary>
    #region

    [Header("被敌人抓取")]
    public bool isCaptured;
    private bool captureLoopStarted;
    public Collider2D playerCollider;

    public void EnterCapturedState()
    {
        // 如果是从倒地状态被抓走，
        // 原来的受击/倒地生命周期在这里正式结束
        if (isHurt)
        {
            CancelHurtForCapture();
        }



        CancelDashAttack();



        isCaptured = true;
        captureLoopStarted = false;
        attackPressPending = false;

        inputDirection = Vector2.zero;
        rb.velocity = Vector2.zero;


        // 如果还有攻击/投掷状态，全部清掉
        isAttack = false;
        isGrabbing = false;


    }

    public void ExitCapturedState(Vector2 throwForce)
    {
        isCaptured = false;
        captureLoopStarted = false;

        //玩家变回不透明
        characterSkin.ShowSkeleton();
        EndStruggle();


        //rb.simulated = true;
        rb.velocity = Vector2.zero;
        rb.AddForce(throwForce, ForceMode2D.Impulse);
    }



    [Header("被抓挣扎")]
    public bool isStruggling;//状态似乎要和抓了就扔区别开
    private const float StruggleDirectionThreshold = 0.5f;
    private const int StruggleProgressPerInput = 100;
    private int nextStruggleDirection;
    private int heldStruggleDirection;

    public EnemyController catchingEnemy;

    public void StartStruggle(EnemyController enemy)
    {
        if (!isCaptured || catchingEnemy != enemy)
            return;

        captureLoopStarted = true;
        characterSkin.HideSkeleton();

        // 死亡状态只能等待淫乱值满，不能挣扎
        if (isDead)
        {
            isStruggling = false;
            currentStruggle = 0;

            UIManager.instance.ShowStruggleBar_Forbiden();
            return;
        }



        // 已经在挣扎了，不要重复清零
        if (isStruggling)
            return;


        isStruggling = true;
        currentStruggle = 0;
        catchingEnemy = enemy;
        BeginRecoveryDirectionInput();

        // 打开挣扎UI
        UIManager.instance.ShowStruggleBar();
        UIManager.instance.UpdateStruggleBar(
            currentStruggle,
            maxStruggle
        );

        //更新头像
        UIManager.instance.UpdateHeadIcon();

    }//开启挣扎

    public void EndStruggle()
    {
        isStruggling = false;
        currentStruggle = 0;


        //关闭UI
        UIManager.instance.HideStruggleBar();

        catchingEnemy = null;


        //更新头像
        UIManager.instance.UpdateHeadIcon();

    }//关闭挣扎

    [Header("挣扎值")]
    public int currentStruggle;
    public int maxStruggle;

    private static int GetStruggleDirection(float horizontal)
    {
        if (Mathf.Abs(horizontal) < StruggleDirectionThreshold)
            return 0;

        return horizontal < 0f ? -1 : 1;
    }

    private void BeginRecoveryDirectionInput()
    {
        nextStruggleDirection = -1;
        heldStruggleDirection = GetStruggleDirection(inputControl.Gameplay.Move.ReadValue<Vector2>().x);
        UIManager.instance.ShowRecoveryDirectionHints(nextStruggleDirection);
    }

    private void OnRecoveryMove(InputAction.CallbackContext context)
    {
        bool canStruggle = isCaptured && isStruggling;
        bool canRecover = !isCaptured && isHurt && hurtPhase == HurtPhase.Down && downTimer > 0f;
        if (isDead || (!canStruggle && !canRecover))
            return;

        int direction = GetStruggleDirection(context.ReadValue<Vector2>().x);
        if (direction == heldStruggleDirection)
            return;

        heldStruggleDirection = direction;
        if (direction != nextStruggleDirection ||
            (context.control is ButtonControl button && !button.isPressed))
            return;

        nextStruggleDirection = -nextStruggleDirection;
        UIManager.instance.UpdateStruggleDirection(nextStruggleDirection);
        if (canStruggle)
        {
            ChangeStruggle(StruggleProgressPerInput);
        }
        else
        {
            downTimer = Mathf.Max(0f, downTimer - UIManager.instance.downRecoverPerPress);
            UIManager.instance.UpdateDownRecoverBar(downTimer, knockDownTime);
        }
    }

    public void ChangeStruggle(int amount)
    {
        if (!isCaptured || !isStruggling || catchingEnemy == null)
            return;

        currentStruggle = Mathf.Clamp(currentStruggle + amount, 0, maxStruggle);
        UIManager.instance.UpdateStruggleBar(currentStruggle, maxStruggle);

        if (currentStruggle >= maxStruggle)
        {
            Debug.Log("挣扎成功");
            catchingEnemy.BreakFreeFromPlayer(this);

        }
    }

    [Header("淫乱值")]
    public int currentSex;
    public int maxSex;

    public void ChangeSex(int amount)
    {

        currentSex = Mathf.Clamp(currentSex + amount, 0, maxSex);
        UIManager.instance.UpdateSexBar(currentSex, maxSex);

        if (currentSex <= 0)
        {
            Debug.Log("触发结局CG");

            // ★这里结束整个关卡
            //RoomGenerator.instance.gameOver = true;
            RoomGenerator.instance.ShowEndCG(catchingEnemy);
        }
    }





    public void CancelHurtForCapture()
    {
        isHurt = false;
        hurtPhase = HurtPhase.None;

        rb.velocity = Vector2.zero;

        ResetFakeHeight();
        ResetShadow();

    
        // 清理 Animator 的受击参数
        playerAnimation.anim.SetBool("hurt", false);
        playerAnimation.anim.SetBool("down", false);
        playerAnimation.anim.SetInteger("hurtType", 0);

        characterSkin.canAnimEndHurt = false;

        RedScreen.SetActive(false);

        // ★被抓，倒地恢复条消失
        UIManager.instance.HideDownRecover();

    }//倒地状态被敌人抓，清理状态

    #endregion

    /// <summary>
    /// 受伤死亡
    /// </summary>
    #region
    [Header("受伤死亡")]
    public float hurtForce;
    public GameObject RedScreen, GreenScreen, WhiteScreen;
    public GameObject Effect_Blood;//受伤特效
    public GameObject Strike_Effect;//剑光特效
    public GameObject Hit_Effect;//打击特效


    [Header("主动触发声音")]
    public FrameEvents frameEvents;
    public Character character;//主要是非Attack类直接回血用






    public enum HurtPhase
    {
        None,
        Hurt,
        Fly,
        Down,
        GetUp
    }

    public HurtPhase hurtPhase;


    public void OnTakeDamage(Attack attack)
    {



        if (isDead) return;
        if (attack == null) return;

        if (isStruggling) return;


        if (isGrabbing)
        {
            ForceDropHeldObject();
        }//受伤把手上东西丢出去

        if (isCaptured) return;//抓取封锁

        switch (attack.hitEffectType)
        {
            case 0:
                // 打击特效
                Hit_Effect.SetActive(true);
                frameEvents._Attack_hit();//击打声音
                break;

            case 1:
                // 斩击特效
                Strike_Effect.transform.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-45f, 45f));
                Strike_Effect.SetActive(true);
                break;
        }

        characterSkin.FlashRed();//受伤闪红
        RedScreen.SetActive(true);
        PlayBloodEffect();
        UIManager.instance.UpdateHeadIcon();

        // 追击只结算伤害和反馈，当前受击阶段继续走完。
        if (isHurt) return;

        attackPressPending = false;
        CancelDashAttack();
        isAttack = false;
        rb.velocity = Vector2.zero;

        if (attack.knockbackY > 0)
        {
            characterSkin.canAnimEndHurt = false;//如果是击飞，由落地控制离开受伤状态
            hurtPhase = HurtPhase.Fly;
            playerAnimation.PlayFly();
        }
        else
        {
            characterSkin.canAnimEndHurt = true;//如果是击退，由动画结束控制离开受伤状态
            hurtPhase = HurtPhase.Hurt;
            playerAnimation.PlayHurt();
        }



        StartHurtMotion(attack);
    }

    void PlayBloodEffect()
    {
        GameObject blood = Instantiate(
            Effect_Blood,
            transform.position,
            Quaternion.identity
        );

        frameEvents._Attack_blood();


        Destroy(blood, 1f); // 1秒后销毁
    }



    public void PlayerDead()
    {
        attackPressPending = false;
        CancelDashAttack();

        if (isHurt)
        {
            OnDamageOver();
            characterSkin.canAnimEndHurt = false;
            UIManager.instance.HideDownRecover();
        }

        PlayBloodEffect();

        isDead = true;
        DisableGameplayInput();

        // ★这里先不要结束整个关卡
        //RoomGenerator.instance.gameOver = true;
    }


    #endregion


    /// <summary>
    /// UI条 暴击值
    /// </summary>
    #region
    [Header("UI条 暴击值")]
    public int currentCritical;
    public int maxCritical;
    public SpineGhostTrail spineGhostTrail;
    public bool isCritical = false;
    public GameObject CutIn;
    public void ChangeCritical(int amount)
    {
        currentCritical = Mathf.Clamp(currentCritical + amount, 0, maxCritical);
        UIManager.instance.UpdateCriticalBar(currentCritical, maxCritical);

        if (currentCritical>=maxCritical&&!isCritical) 
        {
            Debug.Log("爆气！");
            Invoke(nameof(Attack_3), 0.2f);

            playerAnimation.anim.SetTrigger("Rage");
            spineGhostTrail.enabled = true;
            isCritical = true;
            UIManager.instance.R.SetActive(true);

            CutIn.SetActive(true);

            

            //触发相机震动
            OnCritical?.Invoke();
        }

        if (isCritical&& currentCritical<=0)
        {
            spineGhostTrail.enabled = false;
            isCritical = false;
            UIManager.instance.R.SetActive(false);
        }
    }

    public UnityEvent OnCritical;

    void Attack_3() 
    {
        characterSkin.Attack_3();
    }

    #endregion


    /// <summary>
    /// 多端输入
    /// </summary>
    #region

    [Header("多端输入")]
    public PlayerInputControl inputControl;
    public Vector2 inputDirection;
    private void Awake()
    {
        inputControl = new PlayerInputControl();

        inputControl.Gameplay.Attack.started += OnAttackStarted;
        inputControl.Gameplay.Attack.canceled += OnAttackCanceled;
        inputControl.Gameplay.Move.performed += OnRecoveryMove;
        inputControl.Gameplay.Move.canceled += OnRecoveryMove;



        inputControl.Gameplay.Pause.started += OnPause;
        inputControl.UI.Cancel.started += OnCancel;
        inputControl.UI.Submit.started += OnUISubmit;

    }


    private void OnEnable()
    {
        MovementInputSettings.Changed += RefreshMovementBindings;
        RefreshMovementBindings();
        inputControl.Enable();
    }
    private void OnDisable()
    {
        MovementInputSettings.Changed -= RefreshMovementBindings;
        attackPressPending = false;
        CancelDashAttack();
        inputControl.Disable();
    }

    private void RefreshMovementBindings()
    {
        MovementInputSettings.FilterDirectionBindings(inputControl.Gameplay.Move);
    }
    public void EnableGameplayInput()
    {
        if (isDead)
            return;

        inputControl.Gameplay.Enable();
        inputControl.UI.Disable();
    }//UIManager暂停菜单关闭调用
    public void DisableGameplayInput()
    {
        attackPressPending = false;
        inputControl.Gameplay.Disable();
        inputControl.UI.Enable();

        // Pause 始终保持启用
        inputControl.Gameplay.Pause.Enable();
    }//UIManager暂停菜单打开调用







    #region  攻击触发
    [Header("攻击触发")]
    public float nextAttack = 0;//攻击冷却
    public float attackRate;//攻击频率
    private float attackPressTime;
    private bool attackPressPending;
    private Vector2 attackPressDirection;
    private float chargeThreshold = 0.35f;
    public GameObject attack_Collider_1;
    public GameObject attack_Collider_2;
    public GameObject attack_Collider_3;
    private void OnAttackStarted(InputAction.CallbackContext ctx)
    {
        attackPressPending = false;

        if (isStruggling)
            return;

        if (isDead || isCaptured || isHurt)
            return;

        if (isGrabbing)
        {
            if (!isAttack)
            {
                isAttack = true;
                playerAnimation.PlayThrow();
            }

            return;
        }

        attackPressPending = true;
        attackPressTime = Time.time;
        attackPressDirection = inputControl.Gameplay.Move.ReadValue<Vector2>();
    }

    private void OnAttackCanceled(InputAction.CallbackContext ctx)
    {
        if (!attackPressPending)
            return;

        attackPressPending = false;
        if (isDead || isCaptured || isStruggling || isHurt || isGrabbing)
            return;

        float holdTime = Time.time - attackPressTime;

        if (holdTime >= chargeThreshold)
        {
            ChargeAttack();//蓄力攻击
        }
        else
        {

            Vector2 direction = inputControl.Gameplay.Move.ReadValue<Vector2>();
            if (direction.sqrMagnitude <= 0.01f)
                direction = attackPressDirection;

            PlayerAttack(direction);
        }
    }
    public void ChargeAttack()
    {
        if (isDead) return;
        if (isHurt) return;
        if (isCaptured) return;//抓取封锁

        if (Time.time > nextAttack)
        {


            nextAttack = Time.time + attackRate;
        }
    }


    void PlayerAttack(Vector2 direction)
    {

        if (isDead) return;
        if (isHurt) return;
        if (isCaptured) return;//抓取封锁
        if (isGrabbing) return;

        if (direction.sqrMagnitude > 0.01f)
        {
            if (Time.time <= nextAttack || isAttack || dashAttackCoroutine != null ||
                !playerAnimation.TryPlayDashAttack())
                return;

            dashAttackCoroutine = StartCoroutine(DashAttack(direction.x));
            nextAttack = Time.time + attackRate;
        }
        else
        {
            //这里是普通四连击,冲刺期间不能普攻
            if (isDashAttack) { return; }

            playerAnimation.PlayAttack();
            isAttack = true;
        }



    }

    private Coroutine dashAttackCoroutine;//保存冲刺协程引用
    private IEnumerator DashAttack(float dirX)
    {
        isAttack = true;
        isDashAttack = true;

        // 如果没有明显横向输入，就使用当前朝向
        if (Mathf.Abs(dirX) < 0.1f)
        {
            dirX = transform.localScale.x > 0 ? 1f : -1f;
        }

        dashDir = dirX > 0 ? Vector2.right : Vector2.left;

        // 朝向
        if (dashDir.x > 0)
            transform.localScale = new Vector3(1, 1, 1);
        else
            transform.localScale = new Vector3(-1, 1, 1);

        // ★准备阶段：原地停顿
        rb.velocity = Vector2.zero;

        yield return new WaitForSeconds(0.5f);

        if (!playerAnimation.IsPlayingDashAttack())
        {
            FinishDashAttack();
            yield break;
        }

        // ★正式冲刺
        float timer = 0f;

        while (timer < dashAttackMoveTime)
        {
            if (CheckDashHitMap())
                break;

            rb.velocity = dashDir * dashAttackSpeed;

            timer += Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        FinishDashAttack();
    }//冲刺攻击

    public void CancelDashAttack()
    {
        if (dashAttackCoroutine == null)
            return;

        StopCoroutine(dashAttackCoroutine);
        FinishDashAttack();
        if (attack_Collider_2 != null)
            attack_Collider_2.SetActive(false);
    }

    private void FinishDashAttack()
    {
        dashAttackCoroutine = null;
        isAttack = false;
        isDashAttack = false;
        rb.velocity = Vector2.zero;
    }

    private bool CheckDashHitMap()
    {
        float checkDistance = 0.25f;

        RaycastHit2D hit = Physics2D.Raycast(
            rb.position,
            dashDir,
            checkDistance,
            mapLayer
        );





        return hit.collider != null;
    }

    #endregion




    private void OnPause(InputAction.CallbackContext ctx)
    {
        Debug.Log("【Dif】Pause输入触发：" + ctx.control.path);

        UIManager.instance.TogglePause();
    }
    public void OnCancel(InputAction.CallbackContext ctx)
    {
        // Esc / Start / Select 同时绑定了 Pause 和 UI.Cancel，交给 Pause 处理一次即可。
        foreach (var control in inputControl.Gameplay.Pause.controls)
            if (ctx.control == control) return;
        UIManager.instance.OnCancel();
    }
    private void OnUISubmit(InputAction.CallbackContext ctx)
    {
        if (UIManager.instance.CurrentChooseMenu == UIManager.AvgMenuState)
        {
            UIManager.instance.dialogSystem.ShowText();
        }
    }
    #endregion
}
