using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

public class SplashManager : MonoBehaviour
{
    public AudioSource audioS;
    public AudioClip FTgirl;
    public AudioClip NEKOUJI;

    private IDisposable skipInput;
    private bool isLoadingMenu;

    private void OnEnable()
    {
        skipInput = InputSystem.onAnyButtonPress.CallOnce(_ => LoadMenu());
    }

    private void OnDisable()
    {
        skipInput?.Dispose();
        skipInput = null;
    }

    private void Start()
    {
        // 片头没有 AudioManager，先恢复 Logo 音源连接的混音器。
        if (audioS != null && audioS.outputAudioMixerGroup != null)
            AudioManager.RestoreVolumes(audioS.outputAudioMixerGroup.audioMixer);
    }

    // Called by animation events in Start and FTgirl.
    private void PlayLogoSound(AudioClip clip)
    {
        if (!isLoadingMenu)
            audioS.PlayOneShot(clip);
    }

    private void PlayFTgirl() => PlayLogoSound(FTgirl);
    private void PlayNEKOUJI() => PlayLogoSound(NEKOUJI);

    // 任意键跳过和片头自然结束可能发生在同一帧。
    private void LoadMenu()
    {
        if (isLoadingMenu) return;

        isLoadingMenu = true;
        if (audioS != null) audioS.Stop();
        SceneManager.LoadScene("Menu");
    }
}
