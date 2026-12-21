using UnityEngine;

public class AreaExit : MonoBehaviour, IInteractable
{
    public string ExitName;
    public int ShopNumber; // 0 普通出口，1、2 超市，3 装备商店（预留）
    [SerializeField] private int blockedDialogueAfterSinQuestions;

    public void TriggerAction()
    {
        if (RoomGenerator.instance == null || SceneTransitionController.IsTransitioning) return;
        UIManager ui = UIManager.instance;
        if (ui != null && ui.CurrentChooseMenu != 0)
            return;

        if (blockedDialogueAfterSinQuestions > 0 && GameFlowData.SinQuestionsCompleted && ui != null)
        {
            ui.OpenAVG(blockedDialogueAfterSinQuestions);
            return;
        }

        if (string.IsNullOrEmpty(ExitName))
        {
            Debug.LogWarning($"{name}: AreaExit 的 ExitName 未设置", this);
            return;
        }

        if (ShopNumber < 0 || ShopNumber > 2)
        {
            Debug.LogWarning($"{name}: 商店 {ShopNumber} 尚未开放", this);
            return;
        }

        GameFlowData.nextAreaId = ExitName;
        string currentSlot = GameFlowData.CurrentPlayer;
        if (!string.IsNullOrEmpty(currentSlot))
        {
            SaveData saveData = SaveManager.LoadGame(currentSlot);
            saveData.NextAreaId = GameFlowData.nextAreaId;
            SaveManager.SaveGame(saveData);
        }

        if (ShopNumber == 0)
        {
            RoomGenerator.instance.LoadNextArea();
        }
        else
        {
            GameFlowData.ShopType = ShopNumber;
            RoomGenerator.instance.LoadShop();
        }
    }
}
