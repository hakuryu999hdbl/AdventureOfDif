using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NpcController : MonoBehaviour, IInteractable
{
    public Animator anim;
    public int Number;
    [SerializeField] private int dialogueAfterSinQuestions;
    [SerializeField, Tooltip("本次进场再次交谈的剧情编号，0 表示重复原对话。")]
    private int repeatDialogue;
    private bool hasTalked;

    public void TriggerAction()
    {
        if (UIManager.instance.CurrentChooseMenu == UIManager.AvgMenuState)
            return;

        int dialogue = hasTalked && repeatDialogue > 0 ? repeatDialogue : Number;
        if (GameFlowData.SinQuestionsCompleted && dialogueAfterSinQuestions > 0)
            dialogue = dialogueAfterSinQuestions;
        UIManager.instance.OpenAVG(dialogue);
        hasTalked = true;

        anim.Play("talk", 0, 0f);
    }
}
