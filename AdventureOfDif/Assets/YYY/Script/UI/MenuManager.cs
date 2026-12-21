using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class MenuManager : MonoBehaviour
{


    /// <summary>
    /// 菜单层面多端输入
    /// </summary>
    #region
    [Header("多端输入")]
    public GameObject newGameButton;//开头默认选中
    [SerializeField] private GameObject cgButton;
    public GameObject saveFirstSelected;//打开存档界面首个选中
    private PlayerInputControl inputControl;
    [SerializeField] private language keyboardOnlyModeLabel;

    // 早于场景中各个语言组件的 OnEnable，直接从编辑器启动菜单时也生效。
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void InitializePreferences()
    {
        bool initialized = PlayerPrefs.HasKey("language_initialized");
        int savedLanguage = PlayerPrefs.GetInt("language", -1);
        bool hasLanguage = savedLanguage >= 0 && savedLanguage <= 4;
        if (initialized && hasLanguage) return;

        // 旧版 Dif 没有初始化标记，但可能已经手动选过语言和分辨率。
        if (!hasLanguage)
            PlayerPrefs.SetInt("language", GetLanguageIndex(Application.systemLanguage));

        if (!initialized)
        {
            // 在第 1 项插入 2560×1600，旧索引 1～4 只迁移一次。
            int oldIndex = PlayerPrefs.GetInt(ResolutionIndexKey, -1);
            if (oldIndex >= 1 && oldIndex <= 4)
                PlayerPrefs.SetInt(ResolutionIndexKey, oldIndex + 1);
        }

        PlayerPrefs.SetInt("language_initialized", 1);
        PlayerPrefs.Save();
    }

    private static int GetLanguageIndex(SystemLanguage systemLanguage)
    {
        return systemLanguage switch
        {
            SystemLanguage.Japanese => 0,
            SystemLanguage.ChineseSimplified => 1,
            SystemLanguage.ChineseTraditional => 2,
            SystemLanguage.Korean => 4,
            _ => 3 // 英语
        };
    }

    private void Awake()
    {
        inputControl = new PlayerInputControl();
        inputControl.UI.Cancel.started += OnCancel;
        inputControl.UI.Delete.started += OnDeleteSave;
    }

    private void Start()
    {
        StartSetDisplayMode();

        AudioManager.Instance.PlayBGM(AudioManager.Instance.BGM_Theme, true);

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(newGameButton);//开头设置默认按钮

        Invoke(nameof(Hide_HomePageAnim), 1f);
    }
    private void OnEnable()
    {
        MovementInputSettings.Changed += RefreshKeyboardOnlyMode;
        RefreshKeyboardOnlyMode();
        inputControl.Enable();

    }

    private void OnDisable()
    {
        MovementInputSettings.Changed -= RefreshKeyboardOnlyMode;
        inputControl.Disable();
    }


    public Animator HomePage;//这个在大概1秒后禁用，为了让Main和Title的动画器能解放出来
    public void Hide_HomePageAnim()
    {
        HomePage.enabled=false;
    }





    public GameObject PlayList, SettingList, ExitList,SaveList;

    public void ChangeShowList(int Number) 
    {

        //不管现在在哪个二级菜单，
        //点击底部 PLAY / SETTING / EXIT 都直接强制关闭
        if (CurrentOpen == 6) return;

        ForceCloseAllSettingSubMenu();
        if (SaveList.activeSelf) SetSaveListVisible(false);

        switch (Number) 
        {
            case 0:
                PlayList.SetActive(true);
                SettingList.SetActive(false);
                ExitList.SetActive(false);

                CurrentOpen = 0;
                break;
            case 1:
                PlayList.SetActive(false);
                SettingList.SetActive(true);
                ExitList.SetActive(false);

                CurrentOpen = 1;
                break;
            case 2:
                PlayList.SetActive(false);
                SettingList.SetActive(false);
                ExitList.SetActive(true);

                CurrentOpen = -2;
                break;
        }
    }

 
    private void SetSaveListVisible(bool visible)
    {
        SaveList.SetActive(visible);
        newGameButton.SetActive(!visible);
        cgButton.SetActive(!visible);
    }

    public void OpenSave()
    {
        SetSaveListVisible(true);

        EventSystem.current.SetSelectedGameObject(null);
        GameFlowData.suppressNextSelectSound = true;//吞掉当前选中音
        EventSystem.current.SetSelectedGameObject(saveFirstSelected);

        CurrentSaveSlotUI = saveFirstSelected.GetComponent<SaveSlotUI>();

        CurrentOpen = -1;
    }

    public void CloseSave()
    {
        if (CurrentOpen != -1) return;

        SetSaveListVisible(false);
        CurrentOpen = 0;
        EventSystem.current.SetSelectedGameObject(newGameButton);
    }

    private void OnCancel(InputAction.CallbackContext ctx)
    {

        switch (CurrentOpen)
        {
            case -1:
                CloseSave();
                break;


            //设置二级菜单
            case 2:
            case 3:
            case 4:
            case 5:

                CloseSettingSubMenu();
                break;

            case 6:

                CancelDeleteSave();
                break;

        }


    }//退出到开始菜单
    private void OnDeleteSave(InputAction.CallbackContext ctx)
    {
        if (CurrentOpen !=-1) return;

        if (CurrentSaveSlotUI == null || EventSystem.current.currentSelectedGameObject != CurrentSaveSlotUI.gameObject) return;

        AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Click);


        CurrentSaveSlotUI.OnDeleteClicked();
    }//删除当前存档


    public void StartGame()
    {
        StartGame(null);
    }

    public void StartGame(string nextAreaId)
    {

        GameFlowData.ClearRunData();//进入新游戏前清空状态（假如有离开菜单回主菜单，再度重新进入游戏路径）
        GameFlowData.nextAreaId = string.IsNullOrEmpty(nextAreaId) ? "Area01_1" : nextAreaId;

        FindFirstObjectByType<SceneTransitionController>().StartGame("YYY");

        //SceneManager.LoadScene("YYY", LoadSceneMode.Single);



    }//开始游戏

    public void OpenCG()
    {
        SceneTransitionController.Instance.StartGame("CG");
    }


    public void Exit_Yes()
    {
        Application.Quit();
    }//退出游戏
    public void Exit_No()
    {

    }//返回进入游戏状态

    #endregion


    /// <summary>
    /// 设置二级菜单
    /// </summary>
    #region

    [Header("设置界面切换隐藏")]
    public GameObject CharacterRoot;
    public GameObject TitleRoot;


    public void PreviewSettingMenu(GameObject target)
    {
        ResetMenu.SetActive(false);
        ScreenMenu.SetActive(false);
        VoiceMenu.SetActive(false);
        LanguageMenu.SetActive(false);

        target.SetActive(true);
        CharacterRoot.SetActive(false);
        TitleRoot.SetActive(false);
    }

    public void HideSettingMenu() 
    {

        ResetMenu.SetActive(false);
        ScreenMenu.SetActive(false);
        VoiceMenu.SetActive(false);
        LanguageMenu.SetActive(false);


        CharacterRoot.SetActive(true);
        TitleRoot.SetActive(true);

    }


    [Header("设置二级菜单")]
    public GameObject ResetMenu;
    public GameObject ScreenMenu;
    public GameObject VoiceMenu;
    public GameObject LanguageMenu;

    [Header("二级菜单 Back")]
    public GameObject ResetBack;
    public GameObject ScreenBack;
    public GameObject VoiceBack;
    public GameObject LanguageBack;

    [Header("设置主页按钮")]
    public GameObject ResetButton;
    public GameObject ScreenButton;
    public GameObject VoiceButton;
    public GameObject LanguageButton;


    //当前打开的菜单

    //-2 是否退出
    //-1 存档界面
    //0 主菜单
    //1 设置主页
    //2 Reset
    //3 Screen
    //4 Voice
    //5 Language
    //6 确认是否删除存档
    private int CurrentOpen = 0;


    //打开 RESET
    public void OpenReset()
    {
        OpenSettingSubMenu(
            ResetMenu,
            ResetBack,
            2
        );
    }


    //打开 SCREEN
    public void OpenScreen()
    {
        OpenSettingSubMenu(
            ScreenMenu,
            ScreenBack,
            3
        );
    }


    //打开 VOICE
    public void OpenVoice()
    {
        OpenSettingSubMenu(
            VoiceMenu,
            VoiceBack,
            4
        );
    }


    //打开 LANGUAGE
    public void OpenLanguage()
    {
        OpenSettingSubMenu(
            LanguageMenu,
            LanguageBack,
            5
        );
    }


    //统一打开二级菜单
    private void OpenSettingSubMenu(
        GameObject menu,
        GameObject backButton,
        int menuNumber
    )
    {
        menu.SetActive(true);

        //设置角色隐藏
        //SettingList.SetActive(false);
        //CharacterRoot.SetActive(false);
        //TitleRoot.SetActive(false);


        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(backButton);

        CurrentOpen = menuNumber;
    }


    //关闭二级菜单
    public void CloseSettingSubMenu()
    {
        GameObject returnButton = null;

        switch (CurrentOpen)
        {
            case 2:

                ResetMenu.SetActive(false);
                returnButton = ResetButton;

                break;

            case 3:

                ScreenMenu.SetActive(false);
                returnButton = ScreenButton;

                break;

            case 4:

                VoiceMenu.SetActive(false);
                returnButton = VoiceButton;

                break;

            case 5:

                LanguageMenu.SetActive(false);
                returnButton = LanguageButton;

                break;
        }

        //设置角色显示
        //CharacterRoot.SetActive(true);
        //TitleRoot.SetActive(true);
        //SettingList.SetActive(true);

        EventSystem.current.SetSelectedGameObject(null);

        if (returnButton != null)
        {
            EventSystem.current.SetSelectedGameObject(returnButton);
        }

        CurrentOpen = 1;
    }

    private void ForceCloseAllSettingSubMenu()
    {
        ResetMenu.SetActive(false);
        ScreenMenu.SetActive(false);
        VoiceMenu.SetActive(false);
        LanguageMenu.SetActive(false);
    }// 强制关闭所有设置二级菜单//不处理选中对象，不修改CurrentOpen


    #endregion


    /// <summary>
    /// 确认删除存档菜单
    /// </summary>
    #region

    [Header("删除存档确认")]
    public GameObject DeleteConfirmMenu;
    public GameObject DeleteConfirmFirstSelected;
    public GameObject DeleteConfirmReturnSelected;

    private SaveSlotUI pendingDeleteSlot;

    public void OpenDeleteConfirm(SaveSlotUI slot)
    {
        if (slot == null)
            return;

        if (!SaveManager.Exists(slot.slotName))
            return;

        pendingDeleteSlot = slot;

        // 记录确认窗口关闭后，要重新选中的存档槽位
        DeleteConfirmReturnSelected =
            EventSystem.current.currentSelectedGameObject;

        DeleteConfirmMenu.SetActive(true);

        GameFlowData.suppressNextSelectSound = true;

        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(
            DeleteConfirmFirstSelected
        );

        CurrentOpen = 6;
    }//打开确认删除菜单
    public void CloseDeleteConfirm()
    {
        DeleteConfirmMenu.SetActive(false);

        pendingDeleteSlot = null;

        GameFlowData.suppressNextSelectSound = true;

        EventSystem.current.SetSelectedGameObject(null);

        EventSystem.current.SetSelectedGameObject(
              DeleteConfirmReturnSelected
          );

        CurrentOpen = -1; //回到存档界面
    }//关闭确认删除菜单


    public void ConfirmDeleteSave()
    {
        if (pendingDeleteSlot != null)
        {
            pendingDeleteSlot.DeleteSaveImmediately();
        }

        AudioManager.Instance.PlayFX(
            AudioManager.Instance.UI_Click
        );

        CloseDeleteConfirm();
    }//确认删除

    public void CancelDeleteSave()
    {
        AudioManager.Instance.PlayFX(
            AudioManager.Instance.UI_Select
        );

        CloseDeleteConfirm();
    }//不删除

    #endregion

    /// <summary>
    /// 頁面設置UI显示
    /// </summary>
    #region
    [Header("画面显示方法")]
    public GameObject DisplayMode_1;//全屏
    public GameObject DisplayMode_2;//窗口
    public Text ResolutionsText;

    private const string DisplayModeKey = "DisplayMode";
    private const string ResolutionIndexKey = "ResolutionIndex";
    private static readonly Vector2Int[] supportedResolutions =
    {
        new Vector2Int(3840, 2160),
        new Vector2Int(2560, 1600),
        new Vector2Int(2560, 1440),
        new Vector2Int(1920, 1080),
        new Vector2Int(1600, 900),
        new Vector2Int(1280, 720),
    };

    private bool isFullscreen = true;
    private Vector2Int selectedResolution;

    private void StartSetDisplayMode()
    {
        isFullscreen = PlayerPrefs.GetInt(DisplayModeKey, 1) == 1;
        int index = PlayerPrefs.GetInt(ResolutionIndexKey, -1);
        if (index >= 0 && index < supportedResolutions.Length)
        {
            selectedResolution = supportedResolutions[index];
        }
        else
        {
            var desktop = Screen.currentResolution;
            selectedResolution = new Vector2Int(desktop.width, desktop.height);
        }

        ApplyDisplaySettings();
    }

    private void ApplyDisplaySettings()
    {
        if (Application.platform != RuntimePlatform.Android)
            Screen.SetResolution(selectedResolution.x, selectedResolution.y, isFullscreen);

        DisplayMode_1.SetActive(isFullscreen);
        DisplayMode_2.SetActive(!isFullscreen);
        GetResolutionIndex_Text();
    }

    public void SetFullScreenOrWindowed()
    {
        SetDisplayMode(!isFullscreen);
    }

    public void SetDisplayMode(bool fullscreen)
    {
        isFullscreen = fullscreen;
        ApplyDisplaySettings();
        PlayerPrefs.SetInt(DisplayModeKey, isFullscreen ? 1 : 0);
        PlayerPrefs.Save();
    }

    public void SetResolutionByIndex(int index)
    {
        if (index < 0 || index >= supportedResolutions.Length) return;

        selectedResolution = supportedResolutions[index];
        ApplyDisplaySettings();
        PlayerPrefs.SetInt(ResolutionIndexKey, index);
        PlayerPrefs.Save();
    }

    public void ChangeResolution()
    {
        int index = System.Array.IndexOf(supportedResolutions, selectedResolution);
        SetResolutionByIndex((index + 1) % supportedResolutions.Length);
    }

    public void GetResolutionIndex_Text()
    {
        ResolutionsText.text = $"{selectedResolution.x}×{selectedResolution.y}";
    }

    #endregion



    /// <summary>
    /// 存档统合
    /// </summary>
    #region
    [Header("存档界面UI")]
    public SaveSlotUI CurrentSaveSlotUI;
    public SaveSlotUI Save_1, Save_2, Save_3;

    [Header("存档区域缩略图")]
    [SerializeField] private Sprite area01Thumbnail;
    [SerializeField] private Sprite area02Thumbnail;
    [SerializeField] private Sprite area03Thumbnail;
    [SerializeField] private Sprite area04Thumbnail;
    [SerializeField] private Sprite area05Thumbnail;
    [SerializeField] private Sprite area06Thumbnail;
    [SerializeField] private Sprite area07Thumbnail;

    public Sprite GetSaveAreaThumbnail(string nextAreaId)
    {
        // 未记录区域的旧存档从 Area01 开始。
        string areaId = string.IsNullOrEmpty(nextAreaId) ? "Area01" : nextAreaId;
        int separatorIndex = areaId.IndexOf('_');
        if (separatorIndex >= 0)
            areaId = areaId.Substring(0, separatorIndex);

        switch (areaId)
        {
            case "Area01": return area01Thumbnail;
            case "Area02": return area02Thumbnail;
            case "Area03": return area03Thumbnail;
            case "Area04": return area04Thumbnail;
            case "Area05": return area05Thumbnail;
            case "Area06": return area06Thumbnail;
            case "Area07": return area07Thumbnail;
            default: return null;
        }
    }


    public void OnConfirmNameInput()
    {
        if (CurrentSaveSlotUI != null)
        {

            // 新建存档
            SaveData newData = new SaveData(CurrentSaveSlotUI.slotName)
            {
                NextAreaId = "Area06_1"
            };


            SaveManager.SaveGame(newData);

            CurrentSaveSlotUI.Refresh();//更新当前存档内容
        }

    }//玩家确定这个存档名称


    public void OpenSaveURL()
    {
        Application.OpenURL(Application.persistentDataPath);
    }//打开存档位置文件夹


    private void Update()
    {
        if (Keyboard.current.f8Key.wasPressedThisFrame)
        {
            OpenSaveURL();
        }
    }



    private static void ResetPreferences()
    {
        PlayerPrefs.DeleteAll();
        InitializePreferences();
        MovementInputSettings.ReloadFromPreferences();
    }

    public void InitialSetup()
    {
        AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Click);

        ResetPreferences();

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        //Debug.Log("初始化");
    }//初始化设置

    public void ToggleKeyboardOnlyMode()
    {
        MovementInputSettings.SetMode(MovementInputSettings.KeyboardOnly
            ? MovementInputMode.GamepadEnabled
            : MovementInputMode.KeyboardOnly);
        AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Click);
    }

    private void RefreshKeyboardOnlyMode()
    {
        if (keyboardOnlyModeLabel == null)
            return;

        bool enabled = MovementInputSettings.KeyboardOnly;
        keyboardOnlyModeLabel.J = enabled ? "キーボード固定：オン" : "キーボード固定：オフ";
        keyboardOnlyModeLabel.C_1 = enabled ? "强制键盘模式：开启" : "强制键盘模式：关闭";
        keyboardOnlyModeLabel.C_2 = enabled ? "強制鍵盤模式：開啟" : "強制鍵盤模式：關閉";
        keyboardOnlyModeLabel.E = enabled ? "Keyboard-only movement: On" : "Keyboard-only movement: Off";
        keyboardOnlyModeLabel.K = enabled ? "키보드 이동 고정: 켜기" : "키보드 이동 고정: 끄기";
        keyboardOnlyModeLabel.Refresh();
    }

    public void Delete_All()
    {
        // 删除3个角色存档
        Save_1.DeleteSaveImmediately();
        Save_2.DeleteSaveImmediately();
        Save_3.DeleteSaveImmediately();

        GlobalSaveManager.DeleteGlobalSave();
        ResetPreferences();
     

        SceneManager.LoadScene(SceneManager.GetActiveScene().name);

        Debug.Log("已删除全部游戏数据");

    }//这是删除全部存档
    #endregion


    /// <summary>
    /// 转到外部网站
    /// </summary>
    #region
    public void OpenTwitter()
    {
        Application.OpenURL("https://x.com/Detective_ye");
    }
    public void OpenCi_en()
    {
        Application.OpenURL("https://ci-en.dlsite.com/creator/16247");
    }
    public void OpenPixiv()
    {
        Application.OpenURL("https://www.pixiv.net/users/38416908");
    }
    public void OpenDLsite()
    {
        Application.OpenURL("https://www.dlsite.com/maniax/work/=/product_id/RJ01296940.html");
    }
    public void OpenFanza()
    {
        Application.OpenURL("https://www.dmm.co.jp/dc/doujin/-/detail/=/cid=d_480255/?utm_source=twitter&utm_medium=social_tpost&utm_campaign=start&utm_term=d_480255&utm_content=doujin");
    }
    public void OpenSteam()
    {
        Application.OpenURL("https://store.steampowered.com/app/3297870/_/?beta=0");
    }
    #endregion
}
