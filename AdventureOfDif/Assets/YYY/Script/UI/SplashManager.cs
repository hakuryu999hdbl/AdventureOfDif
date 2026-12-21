using UnityEngine;
using UnityEngine.SceneManagement;

public class SplashManager : MonoBehaviour
{
    public AudioSource audioS;
    public AudioClip FTgirl;
    public AudioClip NEKOUJI;

    private void Start()
    {
        // 片头没有 AudioManager，先恢复 Logo 音源连接的混音器。
        if (audioS != null && audioS.outputAudioMixerGroup != null)
            AudioManager.RestoreVolumes(audioS.outputAudioMixerGroup.audioMixer);
    }

    // Called by animation events in Start and FTgirl.
    private void PlayLogoSound(AudioClip clip) => audioS.PlayOneShot(clip);
    private void PlayFTgirl() => PlayLogoSound(FTgirl);
    private void PlayNEKOUJI() => PlayLogoSound(NEKOUJI);
    private void LoadMenu() => SceneManager.LoadScene("Menu");
}
