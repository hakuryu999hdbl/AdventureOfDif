using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AreaExit : MonoBehaviour, IInteractable
{


    //RoomGenerator RoomGenerator;//寻找RoomGenerator

    public String ExitName;

    public int ShopNumber = 0;//0离开场景出口   1超市一  2超市二   3涩情超市
    [SerializeField] private int blockedDialogueAfterSinQuestions;

    private bool isLoading;

    void Start() 
    {
        //寻找RoomGenerator
        //RoomGenerator = GameObject.FindGameObjectWithTag("RoomGenerator").GetComponent<RoomGenerator>();
    }


    public void TriggerAction()
    {
        if (isLoading || RoomGenerator.instance == null) return;
        UIManager ui = UIManager.instance;
        if (ui != null && ui.CurrentChooseMenu == UIManager.AvgMenuState)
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

        if (ShopNumber < 0 || ShopNumber > 3)
        {
            Debug.LogWarning($"{name}: 未知的 ShopNumber = {ShopNumber}", this);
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

        isLoading = true;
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
