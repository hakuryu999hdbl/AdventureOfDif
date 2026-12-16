using UnityEngine;
using UnityEngine.SceneManagement;

public class SplashManager : MonoBehaviour
{
    public AudioSource audioS;
    public AudioClip FTgirl;
    public AudioClip NEKOUJI;

    // Called by animation events in Start and FTgirl.
    private void PlayLogoSound(AudioClip clip) => audioS.PlayOneShot(clip);
    private void PlayFTgirl() => PlayLogoSound(FTgirl);
    private void PlayNEKOUJI() => PlayLogoSound(NEKOUJI);
    private void LoadMenu() => SceneManager.LoadScene("Menu");
}
