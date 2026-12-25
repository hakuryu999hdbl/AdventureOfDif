using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;
using UnityEngine.UI;

public class EquipmentMenu : MonoBehaviour
{
    [Serializable]
    public class Slot
    {
        public Button button;
        public Image icon;
        public Sprite keyboardFrame, gamepadFrame;
        public Image shade;
        public Text key;
        public Text seconds;
        public GameObject active;

        public void Show(ItemData item, string label, bool gamepad)
        {
            icon.sprite = item?.icon;
            icon.enabled = item != null;
            if (key != null) key.text = label;
            if (keyboardFrame != null) button.image.sprite = gamepad ? gamepadFrame : keyboardFrame;
            countdown = -1;
            Refresh(item);
        }

        private int countdown;
        public void Refresh(ItemData item)
        {
            EquipmentTimers timers = GameFlowData.equipmentTimers;
            float left = timers.Remaining(item);
            int remaining = Mathf.CeilToInt(left);
            if (remaining != countdown)
            {
                countdown = remaining;
                seconds.text = remaining > 0 ? remaining.ToString() : "";
                shade.enabled = remaining > 0;
            }
            if (left > 0) shade.fillAmount = left / item.cooldown;
            bool on = timers.Active(item);
            if (active.activeSelf != on) active.SetActive(on);
        }
    }

    [Serializable]
    public class Entry
    {
        public ItemData item;
        public EquipmentButton button;
        public Image icon;
        public GameObject badge;
    }

    public GameObject hud, pause, dimmer, bag;
    public RectTransform layout;
    public Slot[] hudSlots, bagSlots;
    public EquipmentButton[] tabs;
    public Text[] tabLabels;
    public Entry[] entries;
    public Text title, itemName, effect;
    public Image preview;

    private UIManager ui;
    private PlayerController player;
    private SaveData owned;
    private readonly ItemData[] equipped = new ItemData[2];
    private int page, current;
    private string locale;
    private bool gamepad, playStation;
    private bool Open => pause.activeSelf;
    private EquipmentTimers Timers => GameFlowData.equipmentTimers;

    public void Initialize(UIManager owner)
    {
        ui = owner;
        // 在场景中展开 Pause 调整版面时，也能直接进入正常游戏。
        Hide();
        player = owner.playerController;
        locale = ui.currentLocale;
        owned = SaveManager.LoadGame(GameFlowData.CurrentPlayer);
        equipped[0] = FindOwned(owned.equipmentLeft);
        equipped[1] = FindOwned(owned.equipmentRight);
        if (equipped[0] == equipped[1]) equipped[1] = null;
        // 已购买的装备按图鉴顺序靠前排列，空格只显示底圈。
        ItemData[] items = Array.ConvertAll(entries, entry => entry.item);
        int count = 0;
        foreach (ItemData item in items)
            if (Owns(item)) entries[count++].item = item;
        int next = count;
        foreach (ItemData item in items)
            if (!Owns(item)) entries[next++].item = item;
        int selectable = Mathf.Max(1, count);

        tabLabels[0].text = T("背包", "背包", "Inventory", "バッグ", "가방");
        tabLabels[1].text = T("地图", "地圖", "Map", "マップ", "지도");
        tabLabels[2].text = T("选项", "選項", "Options", "オプション", "옵션");
        title.text = T("详细内容", "詳細內容", "Details", "詳細", "상세 정보");
        for (int i = 0; i < tabs.Length; i++)
        {
            int index = i;
            tabs[i].focused = () => ShowPage(index);
            tabs[i].onClick.AddListener(() => EnterPage(index));
        }
        for (int i = 0; i < entries.Length; i++)
        {
            int index = i;
            entries[i].button.focused = () => Choose(index);
            entries[i].button.onClick.AddListener(() => Choose(index));
            entries[i].icon.sprite = entries[i].item.icon;
            entries[i].icon.enabled = i < count;
            entries[i].button.interactable = i < selectable;
            Navigation nav = entries[i].button.navigation;
            nav.selectOnLeft = entries[(i + selectable - 1) % selectable].button;
            nav.selectOnRight = entries[(i + 1) % selectable].button;
            entries[i].button.navigation = nav;
        }
        for (int i = 0; i < equipped.Length; i++)
        {
            int slot = i;
            hudSlots[i].button.onClick.AddListener(() => Use(slot));
            bagSlots[i].button.onClick.AddListener(() =>
            {
                Assign(slot);
                Focus(entries[current].button);
            });
        }
        SetVertical(ui.optionsFirst, tabs[2], false);
        SetVertical(tabs[2], ui.Resume.GetComponent<Button>(), true);
        SetVertical(tabs[0], entries[current].button, true);
        RefreshSlots();
        player.inputControl.Equipment.Left.performed += Left;
        player.inputControl.Equipment.Right.performed += Right;
        InputSystem.onActionChange += OnDevice;
    }

    private void OnDestroy()
    {
        InputSystem.onActionChange -= OnDevice;
        if (player == null) return;
        player.inputControl.Equipment.Left.performed -= Left;
        player.inputControl.Equipment.Right.performed -= Right;
    }

    private string T(string zh, string tw, string en, string ja, string ko) =>
        EquipmentText.Local(locale, zh, tw, en, ja, ko);

    private ItemData FindOwned(string key) =>
        Array.Find(entries, e => e.item.itemKey == key && Owns(e.item))?.item;

    private bool Owns(ItemData item) => item != null && item.IsEquipment && owned.GetItem(item.itemKey) > 0;

    private void OnDevice(object obj, InputActionChange change)
    {
        if (change != InputActionChange.ActionStarted || !(obj is InputAction action)) return;
        InputDevice device = action.activeControl?.device;
        if (!(device is Keyboard || device is Gamepad)) return;
        bool pad = device is Gamepad;
        bool ps = device is DualShockGamepad;
        if (gamepad == pad && playStation == ps) return;
        gamepad = pad;
        playStation = ps;
        RefreshSlots();
    }

    private string KeyName(int slot) => !gamepad ? (slot == 0 ? "Q" : "F") :
        playStation ? (slot == 0 ? "L1" : "R1") : (slot == 0 ? "LB" : "RB");

    private static void SetVertical(Selectable from, Selectable to, bool down)
    {
        Navigation nav = from.navigation;
        if (down) nav.selectOnDown = to;
        else nav.selectOnUp = to;
        from.navigation = nav;
    }

    private static void Focus(Selectable button) => EventSystem.current.SetSelectedGameObject(button.gameObject);

    public void Show()
    {
        hud.SetActive(false);
        pause.SetActive(true);
        ShowPage(0);
        Focus(entries[current].button);
        RefreshSlots();
    }

    public void Hide()
    {
        pause.SetActive(false);
        ui.PauseMenu.SetActive(false);
    }

    public void Back()
    {
        if (EventSystem.current.currentSelectedGameObject == tabs[page].gameObject)
            ui.ClosePauseMenu();
        else
            Focus(tabs[page]);
    }

    private void ShowPage(int index)
    {
        page = index;
        for (int i = 0; i < tabs.Length; i++)
        {
            tabLabels[i].color = i == page ? Color.white : new Color(0.65f, 0.63f, 0.63f);
        }
        ui.PauseMenu.SetActive(page == 2);
        dimmer.SetActive(page != 2);
        bag.SetActive(page == 0);
        if (page == 0) Choose(current);
    }

    private void EnterPage(int index)
    {
        if (page != index) ShowPage(index);
        if (page == 0) Focus(entries[current].button);
        if (page == 2) Focus(ui.Resume.GetComponent<Button>());
    }

    private void Choose(int index)
    {
        current = index;
        SetVertical(tabs[0], entries[current].button, true);
        ItemData item = entries[current].item;
        bool visible = Owns(item);
        preview.enabled = visible;
        preview.sprite = item.icon;
        itemName.text = visible ? item.displayName.Get(locale) : T("未持有装备", "未持有裝備", "No equipment", "装備なし", "장비 없음");
        effect.text = visible ? EquipmentText.Details(item, locale) :
            T("可在装备店购买", "可在裝備店購買", "Available at the equipment shop", "装備店で購入", "장비 상점에서 구매");
    }

    private void RefreshSlots()
    {
        for (int i = 0; i < equipped.Length; i++)
        {
            hudSlots[i].Show(equipped[i], KeyName(i), gamepad);
            bagSlots[i].Show(equipped[i], KeyName(i), gamepad);
        }
        foreach (Entry entry in entries)
            entry.badge.SetActive(Array.IndexOf(equipped, entry.item) >= 0);
        if (Open && page == 0) Choose(current);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (layout == null) return;
        float scale = Mathf.Min(1f, ((RectTransform)transform).rect.width / 1276f);
        if (scale > 0 && !Mathf.Approximately(layout.localScale.x, scale))
            layout.localScale = new Vector3(scale, scale, 1);
    }

    private void Left(InputAction.CallbackContext context) => Press(0);
    private void Right(InputAction.CallbackContext context) => Press(1);

    private void Press(int slot)
    {
        if (!Open) Use(slot);
        else if (page == 0 && EventSystem.current.currentSelectedGameObject == entries[current].button.gameObject)
            Assign(slot);
    }

    private void Assign(int slot)
    {
        ItemData item = entries[current].item;
        if (!Owns(item))
        {
            AudioManager.Instance.PlayFX(AudioManager.Instance.SE_falldown);
            return;
        }

        // 同键解除。若装备在另一槽，交换两槽，不复制装备或计时器。
        int other = 1 - slot;
        if (equipped[other] == item) equipped[other] = equipped[slot];
        equipped[slot] = equipped[slot] == item ? null : item;
        owned = SaveManager.LoadGame(GameFlowData.CurrentPlayer);
        owned.equipmentLeft = equipped[0]?.itemKey;
        owned.equipmentRight = equipped[1]?.itemKey;
        SaveManager.SaveGame(owned);
        RefreshSlots();
        AudioManager.Instance.PlayFX(AudioManager.Instance.UI_Click);
    }

    private bool Playing => ui.CurrentChooseMenu == 0 && Time.timeScale > 0 && !player.isDead &&
        !RoomGenerator.instance.gameOver && !SceneTransitionController.IsTransitioning;

    private void Use(int slot)
    {
        if (!Playing || !ui.CanInteract || equipped[slot] == null) return;
        bool used = Timers.TryActivate(equipped[slot], player);
        AudioManager.Instance.PlayFX(used ? AudioManager.Instance.UI_Click : AudioManager.Instance.SE_falldown);
        hudSlots[slot].Refresh(equipped[slot]);
    }

    private void LateUpdate()
    {
        // 悬停时由输入模块记住原来的位置，不能在同一帧又点亮另一格。
        if (!Open) return;
        var system = EventSystem.current;
        if (system.currentSelectedGameObject != null ||
            (system.currentInputModule is SelectionRecoveryInputModule module && module.MouseHover != null)) return;

        // 点击空白后仍保留原来的默认焦点。
        if (page == 0) Focus(entries[current].button);
        else Focus(tabs[page]);
    }

    private void Update()
    {
        bool playing = Playing;
        if (hud.activeSelf != playing) hud.SetActive(playing);
        if (!playing) return;
        foreach (Entry entry in entries)
            Timers.Advance(entry.item, player, Time.deltaTime);
        for (int i = 0; i < equipped.Length; i++)
            hudSlots[i].Refresh(equipped[i]);
    }
}
