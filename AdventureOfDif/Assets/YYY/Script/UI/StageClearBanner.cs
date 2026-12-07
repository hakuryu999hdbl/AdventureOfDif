using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Animator))]
public sealed class StageClearBanner : MonoBehaviour
{
    private static readonly int StageClearState = Animator.StringToHash("Base Layer.StageClear");

    [SerializeField] private RawImage title;
    [SerializeField] private Texture stageClearTitle;
    [SerializeField, Tooltip("按即将出场的波数排序，从第 1 波开始。")]
    private Texture[] waveTitles;
    [SerializeField] private Texture finalWaveTitle;

    public void Play()
    {
        PlayTitle(stageClearTitle);
    }

    public bool PlayWave(int waveNumber, bool isFinalWave)
    {
        if (isFinalWave && finalWaveTitle != null)
            return PlayTitle(finalWaveTitle);

        int index = waveNumber - 1;
        return waveTitles != null && index >= 0 && index < waveTitles.Length
            && PlayTitle(waveTitles[index]);
    }

    private bool PlayTitle(Texture artwork)
    {
        if (title == null || artwork == null)
            return false;

        title.texture = artwork;
        gameObject.SetActive(true);
        Animator animator = GetComponent<Animator>();
        animator.Play(StageClearState, 0, 0f);
        animator.Update(0f);
        return true;
    }

    // Called by the StageClear animation event.
    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
