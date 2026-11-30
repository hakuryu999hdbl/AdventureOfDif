using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class NpcController : MonoBehaviour, IInteractable
{
    public Animator anim;
    public int Number;
    [SerializeField] private int dialogueAfterSinQuestions;

    public void TriggerAction()
    {
        if (UIManager.instance.CurrentChooseMenu == UIManager.AvgMenuState)
            return;

      

        int dialogue = GameFlowData.SinQuestionsCompleted && dialogueAfterSinQuestions > 0
            ? dialogueAfterSinQuestions
            : Number;
        UIManager.instance.OpenAVG(dialogue);

        anim.Play("talk", 0, 0f);
    }
}
