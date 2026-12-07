using UnityEngine;

[RequireComponent(typeof(Animator))]
public sealed class StageClearBanner : MonoBehaviour
{
    private static readonly int StageClearState = Animator.StringToHash("Base Layer.StageClear");

    public void Play()
    {
        gameObject.SetActive(true);
        Animator animator = GetComponent<Animator>();
        animator.Play(StageClearState, 0, 0f);
        animator.Update(0f);
    }

    // Called by the StageClear animation event.
    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
