using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;

[DefaultExecutionOrder(-100)] // 在主菜单的 Start 播放 BGM 前恢复音量
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    #region 声音控制
    public AudioMixer Mixer;

    public Slider masterSlider;
    public Slider bgmSlider;
    public Slider fxSlider;

    private const string MasterVolume = "MasterVolume";
    private const string BGMVolume = "BGMVolume";
    private const string FXVolume = "FXVolume";
    private bool volumeSavePending;
    private double volumeSaveAt;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        RestoreVolumes(Mixer, masterSlider, bgmSlider, fxSlider);
    }

    internal static void RestoreVolumes(AudioMixer mixer, Slider master = null, Slider bgm = null, Slider fx = null)
    {
        RestoreVolume(MasterVolume, master);
        RestoreVolume(BGMVolume, bgm);
        RestoreVolume(FXVolume, fx);

        void RestoreVolume(string parameter, Slider slider)
        {
            float value = PlayerPrefs.GetFloat(parameter, 0f);
            mixer.SetFloat(parameter, value);
            if (slider != null)
                slider.SetValueWithoutNotify(value);
        }
    }

    public void SetMasterVolume(float value) => SetVolume(MasterVolume, value);
    public void SetBGMVolume(float value) => SetVolume(BGMVolume, value);
    public void SetFXVolume(float value) => SetVolume(FXVolume, value);

    private void SetVolume(string parameter, float value)
    {
        Mixer.SetFloat(parameter, value);
        PlayerPrefs.SetFloat(parameter, value);

        // 拖动时只更新内存，停下后统一写盘。暂停菜单中 timeScale 为 0。
        volumeSavePending = true;
        volumeSaveAt = Time.unscaledTimeAsDouble + 0.5;
    }

    private void Update()
    {
        if (volumeSavePending && Time.unscaledTimeAsDouble >= volumeSaveAt)
            FlushVolumes();
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused) FlushVolumes();
    }

    private void OnDisable() => FlushVolumes();

    private void FlushVolumes()
    {
        if (!volumeSavePending) return;
        PlayerPrefs.Save();
        volumeSavePending = false;
    }
    #endregion

    public AudioSource bgmSource;
    public AudioSource fxSource;

    // 🎵 播放BGM（可循环）
    public void PlayBGM(AudioClip clip, bool loop = true)
    {
        if (clip == null) return;

        bgmSource.clip = clip;
        bgmSource.loop = loop;
        bgmSource.Play();
    }

    // 🔊 播放音效（不打断）
    public void PlayFX(AudioClip clip)
    {
        if (clip == null) return;

        fxSource.PlayOneShot(clip);
    }//这个主要由UI层按键触发，局内通过FrameEvent自带的AuidoSoure播放范围音效）



    /// <summary>
    /// 声音
    /// </summary>
    #region
    [Header("效果音")]
    public AudioClip BGM_Theme;
    public AudioClip BGM_Level_1;

    public AudioClip Attack_blood1, Attack_blood2, Attack_blood3;
    public AudioClip Attack_sword_clash1, Attack_sword_clash2, Attack_sword_clash3;
    public AudioClip Attack_hit1, Attack_hit2, Attack_hit3;


    public AudioClip Dif_attack_light1, Dif_attack_light2, Dif_attack_light3, Dif_attack_light4;
    public AudioClip Dif_attack_medium1, Dif_attack_medium2, Dif_attack_medium3, Dif_attack_medium4;
    public AudioClip Dif_attack_heavy1, Dif_attack_heavy2, Dif_attack_heavy3, Dif_attack_heavy4;
    public AudioClip Dif_attack_charge1, Dif_attack_charge2, Dif_attack_charge3;

    public AudioClip Dif_attack_throw1, Dif_attack_throw2, Dif_attack_throw3;



    public AudioClip Dif_damage_light1, Dif_damage_light2, Dif_damage_light3, Dif_damage_light4, Dif_damage_light5;
    public AudioClip Dif_damage_medium1, Dif_damage_medium2, Dif_damage_medium3, Dif_damage_medium4, Dif_damage_medium5;
    public AudioClip Dif_damage_heavy1, Dif_damage_heavy2, Dif_damage_heavy3, Dif_damage_heavy4, Dif_damage_heavy5;


    public AudioClip Dif_damage_knocked_back1, Dif_damage_knocked_back2, Dif_damage_knocked_back3;
    public AudioClip Dif_damage_fall1, Dif_damage_fall2, Dif_damage_fall3;

    public AudioClip Dif_die1, Dif_die2, Dif_die3;
    public AudioClip Dif_breath_low_health1, Dif_breath_low_health2;
    public AudioClip Dif_breath_down1, Dif_breath_down2, Dif_breath_down3;
    public AudioClip Dif_getup1, Dif_getup2, Dif_getup3;

    public AudioClip Dif_battle_start1, Dif_battle_start2, Dif_battle_start3, Dif_battle_start4, Dif_battle_start5;
    public AudioClip Dif_battle_victory1, Dif_battle_victory2, Dif_battle_victory3;
    public AudioClip Dif_battle_defeat1, Dif_battle_defeat2, Dif_battle_defeat3;

    [Header("Dif 双人动画循环音（Enemy_1 至 Enemy_5）")]
    public AudioClip Dif_Licking1, Dif_Licking2, Dif_Licking3;
    public AudioClip Dif_Milking1, Dif_Milking2, Dif_Milking3;
    public AudioClip Dif_BearHug1, Dif_BearHug2, Dif_BearHug3;
    public AudioClip Dif_Fera1, Dif_Fera2, Dif_Fera3;
    public AudioClip Dif_Trampling1, Dif_Trampling2, Dif_Trampling3;

    [Header("界面和场景音效")]
    public AudioClip UI_Click, UI_Select;

    public AudioClip SE_falldown;
    #endregion




}
