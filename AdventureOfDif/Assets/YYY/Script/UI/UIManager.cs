using NUnit.Framework.Interfaces;
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
//using Unity.Android.Gradle.Manifest;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.UI;
using static Pathfinding.RaycastModifier;
using static UnityEngine.Analytics.IAnalytic;
using UnityEngine.SceneManagement;


public class UIManager : MonoBehaviour
{
    public static UIManager instance { get; private set; }
    void Awake()
    {
        instance = this;


    }


    public string currentLocale = "zhCN"; // "ja","zhCN","zhTW","en","ko"

    public void Getlanguage()
    {
        switch (PlayerPrefs.GetInt("language"))
        {
            case 0: currentLocale = "ja"; break;
            case 1: currentLocale = "zhCN"; break;
            case 2: currentLocale = "zhTW"; break;
            case 3: currentLocale = "en"; break;
            case 4: currentLocale = "ko"; break;

        }

    }

    /// <summary>
    /// 血条等各种值
    /// </summary>
    #region
    [Header("淫乱值")]
    public Image SexBar;

    [Header("暴击值")]
    public Image CriticalBar;
    public GameObject R;

    [Header("挣扎值")]
    public Image StruggleBar;
    public GameObject Struggle;
    public GameObject Struggle_Forbiden;
    [SerializeField] private Transform struggleDirectionHints;
    [SerializeField] private SpriteRenderer struggleLeftHint;
    [SerializeField] private SpriteRenderer struggleRightHint;

    [Header("倒地恢复")]
    public GameObject DownRecover;
    public Image DownRecoverBar;

    // 每次有效的左右交替输入减少多少秒倒地时间。
    public float downRecoverPerPress = 0.5f;

    [Header("头像")]
    public Image HeadIcon;
    public Sprite HeadIcon_1, HeadIcon_2, HeadIcon_3;


    // 用于闪烁控制
    //private float flashTimer = 0f;
    //private bool flashOn = false;

    public void UpdateHeadIcon()
    {
        if (HeadIcon == null || playerController == null)
            return;

        if (playerController.isStruggling)
        {
            HeadIcon.sprite = HeadIcon_2;
            return;
        }

        if (playerController.character.currentHealth <
            playerController.character.maxHealth * 0.5f)
        {
            HeadIcon.sprite = HeadIcon_1;
            return;
        }

        HeadIcon.sprite = HeadIcon_3;
    }


    public void UpdateSexBar(int curAmount, int maxAmount)
    {
        float percent = Mathf.Clamp01((float)curAmount / (float)maxAmount);

        // 确保使用的是材质实例（不共享全局材质）
        if (SexBar.material != null)
        {
            SexBar.material.SetFloat("_SexValue", percent);
        }
    }

    public void UpdateCriticalBar(int curAmount, int maxAmount)
    {
        float fillPercent = (float)curAmount / (float)maxAmount;



        CriticalBar.fillAmount = fillPercent;

        // 多段颜色插值：蓝 → 绿 → 黄 → 红
        //Color baseColor;
        //
        //if (fillPercent < 0.33f) // 0%~33%：蓝到绿
        //{
        //    baseColor = Color.Lerp(new Color(0f, 0.5f, 1f), Color.green, fillPercent / 0.33f);
        //}
        //else if (fillPercent < 0.66f) // 33%~66%：绿到黄
        //{
        //    baseColor = Color.Lerp(Color.green, Color.yellow, (fillPercent - 0.33f) / 0.33f);
        //}
        //else // 66%~100%：黄到红
        //{
        //    baseColor = Color.Lerp(Color.yellow, Color.red, (fillPercent - 0.66f) / 0.34f);
        //}

        // 高暴击值闪烁（红黄闪）
        //if (fillPercent > 0.9f)
        //{
        //    //flashTimer += Time.deltaTime * 4f; // 闪烁速度
        //    //float alpha = Mathf.Abs(Mathf.Sin(flashTimer));
        //    //Color flashColor = Color.Lerp(baseColor, Color.blue, alpha); 
        //    //CriticalBar.color = flashColor;
        //
        //
        //}
        //else
        //{
        //    //CriticalBar.color = baseColor;
        //
        //}


    }


    public void UpdateStruggleBar(int curAmount, int maxAmount)
    {
        StruggleBar.fillAmount = (float)curAmount / (float)maxAmount;


    }

    public void ShowStruggleBar_Forbiden()
    {
        Struggle.SetActive(false);
        if (struggleDirectionHints != null)
            struggleDirectionHints.gameObject.SetActive(false);
        // 敌人的抓取循环会重复发送动画事件，保持提示开启即可。
        if (Struggle_Forbiden != null && !Struggle_Forbiden.activeSelf)
            Struggle_Forbiden.SetActive(true);
    }

    public void ShowStruggleBar()
    {
        Struggle.SetActive(true);
    }

    public void ShowRecoveryDirectionHints(int nextDirection)
    {
        UpdateStruggleDirection(nextDirection);
        if (struggleDirectionHints != null)
        {
            // 抵消玩家朝向的翻转，保持提示的左右位置。
            Vector3 scale = struggleDirectionHints.localScale;
            scale.x = Mathf.Sign(struggleDirectionHints.parent.TransformVector(Vector3.right).x);
            struggleDirectionHints.localScale = scale;
            struggleDirectionHints.gameObject.SetActive(true);
        }
    }

    public void UpdateStruggleDirection(int nextDirection)
    {
        const float dimAlpha = 0.35f;
        if (struggleLeftHint != null)
        {
            Color color = struggleLeftHint.color;
            color.a = nextDirection < 0 ? 1f : dimAlpha;
            struggleLeftHint.color = color;
        }

        if (struggleRightHint != null)
        {
            Color color = struggleRightHint.color;
            color.a = nextDirection > 0 ? 1f : dimAlpha;
            struggleRightHint.color = color;
        }
    }

    public void HideStruggleBar()
    {
        Struggle.SetActive(false);
        if (struggleDirectionHints != null)
            struggleDirectionHints.gameObject.SetActive(false);
        if (Struggle_Forbiden != null)
            Struggle_Forbiden.SetActive(false);
    }



    public void ShowDownRecover()
    {
        if (DownRecover != null)
            DownRecover.SetActive(true);
    }//单独显示恢复

    public void HideDownRecover()
    {
        if (DownRecover != null)
            DownRecover.SetActive(false);
        if (struggleDirectionHints != null)
            struggleDirectionHints.gameObject.SetActive(false);
    }//单独隐藏恢复

    public void UpdateDownRecoverBar(float currentTime, float maxTime)
    {
        if (DownRecoverBar == null)
            return;

        if (maxTime <= 0f)
        {
            DownRecoverBar.fillAmount = 1f;
            return;
        }

        DownRecoverBar.fillAmount =
            1f - Mathf.Clamp01(currentTime / maxTime);
    }

    #endregion



    /// <summary>
    /// 区域背景音乐（Start在这里）
    /// </summary>
    #region

    private void Start()
    {
        Getlanguage();
        equipmentMenu.Initialize(this);
        AudioManager.Instance.PlayBGM(AudioManager.Instance.BGM_Level_1, true);
    }

    #endregion




    /// <summary>
    /// 暂停菜单、背包与选项
    /// </summary>
    #region

    [Header("暂停菜单")]
    public GameObject PauseMenu;
    public GameObject Resume;
    public Slider optionsFirst;
    [SerializeField] private EquipmentMenu equipmentMenu;
    private const int PauseState = -1;

    public GameObject firstSelected;//打开暂停第一个选中
    private int menuBeforePause;
    private int resumeFrame = -1;
    // B 同时是取消和场景交互，关闭暂停的当帧不能再次进店。
    public bool CanInteract => CurrentChooseMenu == 0 && Time.frameCount != resumeFrame;

    public void OpenPauseMenu()
    {
        if (CurrentChooseMenu == PauseState || CurrentChooseMenu == DefeatMenuState ||
            SceneTransitionController.IsTransitioning || playerController.isDead) return;

        menuBeforePause = CurrentChooseMenu;
        firstSelected = CurrentChooseMenu == 0 ? null : SelectionRecoveryInputModule.SelectionToRemember;
        CurrentChooseMenu = PauseState;
        Time.timeScale = 0;
        playerController.DisableGameplayInput();
        equipmentMenu.Show();
    }

    public void ClosePauseMenu()
    {
        if (CurrentChooseMenu != PauseState) return;
        resumeFrame = Time.frameCount;
        equipmentMenu.Hide();
        EventSystem.current.SetSelectedGameObject(null);
        if (firstSelected != null && firstSelected.activeInHierarchy)
        {
            GameFlowData.suppressNextSelectSound = true;
            EventSystem.current.SetSelectedGameObject(firstSelected);
        }
        Time.timeScale = 1;
        CurrentChooseMenu = menuBeforePause;
        if (CurrentChooseMenu == 0) playerController.EnableGameplayInput();
    }

    public void _BackToMenu()
    {
        Time.timeScale = 1;

        SceneManager.LoadScene("Menu", LoadSceneMode.Single);
    }

    public void RestartScene()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex, LoadSceneMode.Single);
    }



    private IDisposable defeatReturnInput;

    public void OpenDefeatMenu(Animator endCGAnimator)
    {
        CurrentChooseMenu = DefeatMenuState;
        playerController.DisableGameplayInput();
        EventSystem.current?.SetSelectedGameObject(null);

        // 关卡暂停时，战败 CG 的入场动画继续播放。
        endCGAnimator.updateMode = AnimatorUpdateMode.UnscaledTime;
        Time.timeScale = 0f;
        StartCoroutine(WaitForDefeatReturnInput());
    }

    private IEnumerator WaitForDefeatReturnInput()
    {
        // 从下一帧开始接收输入，避免触发战败的同一帧直接退出。
        yield return null;
        defeatReturnInput = InputSystem.onAnyButtonPress.CallOnce(_ => _BackToMenu());
    }
    [Header("玩家")]
    public PlayerController playerController;

    #endregion

    #region 菜单输入
    public const int AvgMenuState = -3;
    public const int DefeatMenuState = -2;
    public int CurrentChooseMenu; // -3 对话，-2 战败，-1 暂停，0 游戏

    private void OnEnable() => healthEventOn();

    private void OnDisable()
    {
        defeatReturnInput?.Dispose();
        defeatReturnInput = null;
        healthEventOff();
        StopAllCoroutines();
    }

    public void OnCancel()
    {
        switch (CurrentChooseMenu)
        {
            case PauseState:
                equipmentMenu.Back();
                break;
            case AvgMenuState:
                dialogSystem.ChangeStory();
                break;
            default:
                return;
        }

        AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Select);
    }

    public void TogglePause() 
    {
        if (CurrentChooseMenu == DefeatMenuState || SceneTransitionController.IsTransitioning)
            return;

        if (lastPauseFrame == Time.frameCount) return;
        lastPauseFrame = Time.frameCount;

        if (CurrentChooseMenu == PauseState)
        {
            ClosePauseMenu();
        }
        else
        {
            OpenPauseMenu();
        }

        //AudioManager.instance.AudioPlay(AudioManager.instance.SE_Clothes);
    }

    private int lastPauseFrame = -1;






    #endregion



    /// <summary>
    /// 启动AVG对话
    /// </summary>
    #region
    [Header("战后AVG")]
    public OpenAVG clearAVG;

    public void SaveOpenAVG(OpenAVG AVG) 
    {
        clearAVG = AVG;
    }


    public DialogSystem dialogSystem;

    public void OpenAVG(int Number, bool pauseEnemiesImmediately = false)
    {
        CurrentChooseMenu = AvgMenuState;

        playerController.DisableGameplayInput();

        dialogSystem.animation_number = Number;
        dialogSystem.gameObject.SetActive(true);

        if (pauseEnemiesImmediately)
            SuspendAllEnemiesForAVG();
        else
            Invoke(nameof(SuspendAllEnemiesForAVG), 0.5f);
    }




    private readonly List<EnemyController> avgPausedEnemies =
    new List<EnemyController>();


    private void SuspendAllEnemiesForAVG()
    {
        avgPausedEnemies.Clear();

        EnemyController[] enemies = FindObjectsByType<EnemyController>(FindObjectsSortMode.None);

        foreach (EnemyController enemy in enemies)
        {
            if (enemy == null || enemy.isAVGPaused)
                continue;

            enemy.SuspendForAVG();
            avgPausedEnemies.Add(enemy);

            Debug.Log(
            "暂停敌人：" + enemy.name +
            " / paused=" + enemy.isAVGPaused +
            " / AI=" + enemy.aiPath.canMove +
            " / AnimSpeed=" + enemy.anim.speed
        );
        }
    }// 寻找场景中所有其他敌人，设置围观

    private void ResumeAllEnemiesFromAVG()
    {
        foreach (EnemyController enemy in avgPausedEnemies)
        {
            if (enemy != null)
                enemy.ResumeFromAVG();
        }

        avgPausedEnemies.Clear();
    } // 清空所有围观敌人状态




    public void CloseAVG() 
    {
        CancelInvoke(nameof(SuspendAllEnemiesForAVG));

        ResumeAllEnemiesFromAVG();

        playerController.EnableGameplayInput();
        CurrentChooseMenu = 0;
    }


    #endregion




    /// <summary>
    /// 生命值，体力值等UI
    /// </summary>
    #region

    [Header("事件监听")]
    public CharacterEventSO healthEvent;

    private void healthEventOn()
    {
        healthEvent.OnEventRaised += OnHealthEvent;
        if (currentBoss != null)
            SetBossHealthTarget(currentBoss);
    }

    private void healthEventOff()
    {
        healthEvent.OnEventRaised -= OnHealthEvent;
        if (currentBoss != null)
            currentBoss.OnHealthChange.RemoveListener(UpdateBossHealth);
        if (bossHealthBar != null)
            bossHealthBar.SetActive(false);
    }

    void OnHealthEvent(Character character)
    {
        var persentage = character.currentHealth / character.maxHealth;//将百分比传输
        OnHealthChange(persentage);

    }






    public Image healthImage;
    public Image healthDelayImage;
 

    public void OnHealthChange(float persentage)
    {
        healthImage.fillAmount = persentage;
    }

    [Header("Boss 血条")]
    [SerializeField] private GameObject bossHealthBar;
    [SerializeField] private Image bossHealthFill;
    private Character currentBoss;

    public void SetBossHealthTarget(Character boss)
    {
        if (currentBoss != null)
            currentBoss.OnHealthChange.RemoveListener(UpdateBossHealth);

        currentBoss = boss;
        if (currentBoss == null || !isActiveAndEnabled)
        {
            bossHealthBar.SetActive(false);
            return;
        }

        // Character.Start 可能先于或晚于 Boss 控制器执行。
        currentBoss.OnHealthChange.AddListener(UpdateBossHealth);
        UpdateBossHealth(currentBoss);
    }

    private void UpdateBossHealth(Character boss)
    {
        bossHealthFill.fillAmount = boss.maxHealth > 0f ? boss.currentHealth / boss.maxHealth : 0f;
    }

    private void Update()
    {
        if (healthDelayImage.fillAmount > healthImage.fillAmount)
        {
            healthDelayImage.fillAmount -= Time.deltaTime * 1.2f;//可以调整速度
        }

        bool showBossHealth = currentBoss != null && currentBoss.currentHealth > 0f &&
            CurrentChooseMenu == 0 && !playerController.isDead && !SceneTransitionController.IsTransitioning;
        if (bossHealthBar.activeSelf != showBossHealth)
            bossHealthBar.SetActive(showBossHealth);
    }
    #endregion


}
