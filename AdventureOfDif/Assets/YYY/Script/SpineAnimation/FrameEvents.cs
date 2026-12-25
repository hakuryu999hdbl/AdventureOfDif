using System.Collections;
using UnityEngine;

public class FrameEvents : MonoBehaviour
{
    private PlayerController player;

    void Start()
    {
        AudioManager = GameObject.FindGameObjectWithTag("GameController").GetComponent<AudioManager>();
        if (loopAudioS != null)
            player = GetComponentInParent<PlayerController>();
    }

    /// <summary>
    /// 声音
    /// </summary>
    #region
    [Header("声音")]
    public AudioManager AudioManager;
    public AudioSource audioS;
    [SerializeField, Tooltip("Dif 的语音专用音源，与打击、落地等音效分开。")]
    private AudioSource voiceAudioS;
    [SerializeField, Tooltip("Dif 的循环音源，单次语音播放时暂停并保留进度。")]
    private AudioSource loopAudioS;
    [SerializeField, Tooltip("AVG 的对白音源，播放时暂停 Dif 的循环音。")]
    private AudioSource dialogueAudioS;
    private bool IsDialogueSpeaking => dialogueAudioS != null && dialogueAudioS.isPlaying;
    private Coroutine battleVoice;

    // 优先级：动画帧语音 > 战斗台词 > 循环音。
    private void PlayFrameVoice(AudioClip clip)
    {
        if (clip == null) return;
        PauseVoiceLoop();
        StopBattleVoice();
        voiceAudioS.PlayOneShot(clip);
    }

    private void PlayBattleVoice(AudioClip clip)
    {
        if (clip == null) return;
        PauseVoiceLoop();
        StopBattleVoice();
        battleVoice = StartCoroutine(PlayBattleVoiceWhenReady(clip));
    }

    private IEnumerator PlayBattleVoiceWhenReady(AudioClip clip)
    {
        // 当前动作说完再播台词，等待期间遇到新动作也会取消。
        while (voiceAudioS.isPlaying)
            yield return null;

        voiceAudioS.clip = clip;
        voiceAudioS.Play();
        while (voiceAudioS.isPlaying)
            yield return null;

        voiceAudioS.clip = null;
        battleVoice = null;
    }

    private void StopBattleVoice()
    {
        if (battleVoice == null) return;

        StopCoroutine(battleVoice);
        battleVoice = null;
        // 只有战斗台词占用 clip，等待中的台词不能打断 PlayOneShot 的动作语音。
        if (voiceAudioS.clip != null)
        {
            voiceAudioS.Stop();
            voiceAudioS.clip = null;
        }
    }

    private void OnDisable()
    {
        StopBattleVoice();
        StopVoiceLoop();
        if (voiceAudioS != null)
            voiceAudioS.Stop();
    }

    #region 人物循环音

    private enum VoiceLoopType { None, LowHealth, Down, Licking, Milking, BearHug, Fera, Trampling }
    private VoiceLoopType currentLoop;
    private bool loopPaused;
    private EnemyController captureOwner;

    // 双人动画每轮都会触发 OnStartPlayerStruggle，同一次抓取只开启一次。
    internal void StartCaptureLoop(EnemyController enemy)
    {
        if (captureOwner == enemy) return;

        VoiceLoopType type = enemy switch
        {
            Enemy_1 => VoiceLoopType.Licking,
            Enemy_2 => VoiceLoopType.Milking,
            Enemy_3 => VoiceLoopType.BearHug,
            Enemy_4 => VoiceLoopType.Fera,
            Enemy_5 => VoiceLoopType.Trampling,
            _ => VoiceLoopType.None
        };
        if (type == VoiceLoopType.None) return;

        // 只给实际抓住玩家的敌人添加独立音源，不打断抓取、打击等效果音。
        if (loopAudioS == null)
        {
            loopAudioS = gameObject.AddComponent<AudioSource>();
            loopAudioS.playOnAwake = false;
            loopAudioS.outputAudioMixerGroup = audioS.outputAudioMixerGroup;
            loopAudioS.volume = audioS.volume;
            loopAudioS.spatialBlend = audioS.spatialBlend;
            loopAudioS.minDistance = audioS.minDistance;
            loopAudioS.maxDistance = audioS.maxDistance;
        }

        captureOwner = enemy;
        currentLoop = type;
    }

    private VoiceLoopType GetPlayerLoop()
    {
        if (player.isDead || player.isCaptured || player.character.currentHealth <= 0f || RoomGenerator.instance.gameOver)
            return VoiceLoopType.None;

        if (player.hurtPhase == PlayerController.HurtPhase.Down)
            return VoiceLoopType.Down;

        return player.character.IsLowHealth ? VoiceLoopType.LowHealth : VoiceLoopType.None;
    }

    private void LateUpdate()
    {
        FrameEvents speaker = this;
        if (player != null)
        {
            // 清场后可能直接进入 AVG，等有配音的句子开始才打断战斗语音。
            if (IsDialogueSpeaking)
            {
                StopBattleVoice();
                if (voiceAudioS.isPlaying) voiceAudioS.Stop();
            }

            VoiceLoopType nextLoop = GetPlayerLoop();
            if (currentLoop != nextLoop)
            {
                StopVoiceLoop();
                currentLoop = nextLoop;
            }
        }
        else if (currentLoop != VoiceLoopType.None)
        {
            PlayerController victim = captureOwner != null ? captureOwner.capturedPlayer : null;
            if (victim == null || !victim.isCaptured || victim.catchingEnemy != captureOwner ||
                !captureOwner.isActiveAndEnabled || captureOwner.isDead || !captureOwner.isCatching ||
                RoomGenerator.instance.gameOver)
            {
                StopVoiceLoop();
                return;
            }

            // 双人语音从敌人身上播放，仍然让位给 Dif 的动作语音和单次台词。
            speaker = victim.frameEvents;
        }

        if (currentLoop == VoiceLoopType.None) return;
        if (speaker.battleVoice != null || speaker.voiceAudioS.isPlaying || speaker.IsDialogueSpeaking)
        {
            PauseVoiceLoop();
            return;
        }

        if (loopPaused)
        {
            loopAudioS.UnPause();
            loopPaused = false;
        }
        else if (!loopAudioS.isPlaying)
        {
            // 每条自然播完才重新选，不按固定秒数计时。
            loopAudioS.clip = GetLoopClip();
            loopAudioS.Play();
        }
    }

    private AudioClip GetLoopClip()
    {
        if (currentLoop == VoiceLoopType.LowHealth)
        {
            switch (Random.Range(0, 2))
            {
                case 0: return AudioManager.Dif_breath_low_health1;
                case 1: return AudioManager.Dif_breath_low_health2;
            }
        }
        else if (currentLoop == VoiceLoopType.Down)
        {
            switch (Random.Range(0, 3))
            {
                case 0: return AudioManager.Dif_breath_down1;
                case 1: return AudioManager.Dif_breath_down2;
                case 2: return AudioManager.Dif_breath_down3;
            }
        }
        else if (currentLoop == VoiceLoopType.Licking)
        {
            switch (Random.Range(0, 3))
            {
                case 0: return AudioManager.Dif_Licking1;
                case 1: return AudioManager.Dif_Licking2;
                case 2: return AudioManager.Dif_Licking3;
            }
        }
        else if (currentLoop == VoiceLoopType.Milking)
        {
            switch (Random.Range(0, 3))
            {
                case 0: return AudioManager.Dif_Milking1;
                case 1: return AudioManager.Dif_Milking2;
                case 2: return AudioManager.Dif_Milking3;
            }
        }
        else if (currentLoop == VoiceLoopType.BearHug)
        {
            switch (Random.Range(0, 3))
            {
                case 0: return AudioManager.Dif_BearHug1;
                case 1: return AudioManager.Dif_BearHug2;
                case 2: return AudioManager.Dif_BearHug3;
            }
        }
        else if (currentLoop == VoiceLoopType.Fera)
        {
            switch (Random.Range(0, 3))
            {
                case 0: return AudioManager.Dif_Fera1;
                case 1: return AudioManager.Dif_Fera2;
                case 2: return AudioManager.Dif_Fera3;
            }
        }
        else if (currentLoop == VoiceLoopType.Trampling)
        {
            switch (Random.Range(0, 3))
            {
                case 0: return AudioManager.Dif_Trampling1;
                case 1: return AudioManager.Dif_Trampling2;
                case 2: return AudioManager.Dif_Trampling3;
            }
        }

        return null;
    }

    private void PauseVoiceLoop()
    {
        if (loopAudioS == null || !loopAudioS.isPlaying) return;
        loopAudioS.Pause();
        loopPaused = true;
    }

    private void StopVoiceLoop()
    {
        if (currentLoop == VoiceLoopType.None) return;
        loopAudioS.Stop();
        loopAudioS.clip = null;
        loopPaused = false;
        currentLoop = VoiceLoopType.None;
        captureOwner = null;
    }

    #endregion

    //------------效果音
    //public void _BGM_Theme() { audioS.PlayOneShot(AudioManager.BGM_Theme); }//Spine帧事件没有，由敌人或玩家或者其他挂着FrameEvent脚本直接使用

    #region Attack/Bullet 战斗系音效


    public void _Attack_blood()
    {

        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Attack_blood1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Attack_blood2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.Attack_blood3);
                break;
        }
    }//这个由Player和Enemy中代码各自调用


    public void _Attack_sword_clash()
    {

        switch (Random.Range(0, 3))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Attack_sword_clash1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Attack_sword_clash2);
                break;
            case 2:
                audioS.PlayOneShot(AudioManager.Attack_sword_clash3);
                break;
        }
    }//这个由Player和Enemy中代码各自调用



    public void _Attack_hit() 
    {
        switch (Random.Range(0, 2))
        {
            case 0:
                audioS.PlayOneShot(AudioManager.Attack_hit1);
                break;
            case 1:
                audioS.PlayOneShot(AudioManager.Attack_hit2);
                break;
        }
    }


    public void _Attack_pick() 
    {
        audioS.PlayOneShot(AudioManager.Attack_hit3);
    }//这个因为非常像抓取的声音

    #endregion


    #region 人物音效

    public void _Dif_attack_light()
    {
        switch (Random.Range(0, 4))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_attack_light1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_attack_light2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_attack_light3);
                break;
            case 3:
                PlayFrameVoice(AudioManager.Dif_attack_light4);
                break;
        }
    }

    public void _Dif_attack_medium()
    {
        switch (Random.Range(0, 4))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_attack_medium1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_attack_medium2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_attack_medium3);
                break;
            case 3:
                PlayFrameVoice(AudioManager.Dif_attack_medium4);
                break;
        }
    }

    public void _Dif_attack_heavy()
    {
        switch (Random.Range(0, 4))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_attack_heavy1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_attack_heavy2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_attack_heavy3);
                break;
            case 3:
                PlayFrameVoice(AudioManager.Dif_attack_heavy4);
                break;
        }
    }

    public void _Dif_attack_charge()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_attack_charge1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_attack_charge2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_attack_charge3);
                break;
        }
    }

    public void _Dif_attack_throw()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_attack_throw1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_attack_throw2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_attack_throw3);
                break;
        }
    }

    public void _Dif_damage()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                _Dif_damage_light();
                break;
            case 1:
                _Dif_damage_medium();
                break;
            case 2:
                _Dif_damage_heavy();
                break;
        }
    }

    public void _Dif_damage_light()
    {
        switch (Random.Range(0, 5))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_damage_light1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_damage_light2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_damage_light3);
                break;
            case 3:
                PlayFrameVoice(AudioManager.Dif_damage_light4);
                break;
            case 4:
                PlayFrameVoice(AudioManager.Dif_damage_light5);
                break;
        }
    }

    public void _Dif_damage_medium()
    {
        switch (Random.Range(0, 5))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_damage_medium1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_damage_medium2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_damage_medium3);
                break;
            case 3:
                PlayFrameVoice(AudioManager.Dif_damage_medium4);
                break;
            case 4:
                PlayFrameVoice(AudioManager.Dif_damage_medium5);
                break;
        }
    }

    public void _Dif_damage_heavy()
    {
        switch (Random.Range(0, 5))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_damage_heavy1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_damage_heavy2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_damage_heavy3);
                break;
            case 3:
                PlayFrameVoice(AudioManager.Dif_damage_heavy4);
                break;
            case 4:
                PlayFrameVoice(AudioManager.Dif_damage_heavy5);
                break;
        }
    }

    public void _Dif_damage_knocked_back()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_damage_knocked_back1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_damage_knocked_back2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_damage_knocked_back3);
                break;
        }
    }

    public void _Dif_damage_fall()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_damage_fall1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_damage_fall2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_damage_fall3);
                break;
        }
    }

    public void _Dif_die()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_die1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_die2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_die3);
                break;
        }
    }

    public void _Dif_getup()
    {
        // 被抓走也会清掉 down 参数，但这时玩家没有主动起身。
        if (player != null && player.isCaptured) return;

        switch (Random.Range(0, 3))
        {
            case 0:
                PlayFrameVoice(AudioManager.Dif_getup1);
                break;
            case 1:
                PlayFrameVoice(AudioManager.Dif_getup2);
                break;
            case 2:
                PlayFrameVoice(AudioManager.Dif_getup3);
                break;
        }
    }

    #endregion

    #region 战斗台词（由生成器和结局代码调用）

    public void _Dif_battle_start()
    {
        switch (Random.Range(0, 5))
        {
            case 0:
                PlayBattleVoice(AudioManager.Dif_battle_start1);
                break;
            case 1:
                PlayBattleVoice(AudioManager.Dif_battle_start2);
                break;
            case 2:
                PlayBattleVoice(AudioManager.Dif_battle_start3);
                break;
            case 3:
                PlayBattleVoice(AudioManager.Dif_battle_start4);
                break;
            case 4:
                PlayBattleVoice(AudioManager.Dif_battle_start5);
                break;
        }
    }

    public void _Dif_battle_victory()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                PlayBattleVoice(AudioManager.Dif_battle_victory1);
                break;
            case 1:
                PlayBattleVoice(AudioManager.Dif_battle_victory2);
                break;
            case 2:
                PlayBattleVoice(AudioManager.Dif_battle_victory3);
                break;
        }
    }

    public void _Dif_battle_defeat()
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                PlayBattleVoice(AudioManager.Dif_battle_defeat1);
                break;
            case 1:
                PlayBattleVoice(AudioManager.Dif_battle_defeat2);
                break;
            case 2:
                PlayBattleVoice(AudioManager.Dif_battle_defeat3);
                break;
        }
    }

    #endregion

    #region SE 泛用场景内音效
    public void _SE_falldown()
    {
        audioS.PlayOneShot(AudioManager.SE_falldown);
    }//这个由Player和Enemy中代码各自调用

    #endregion




    #endregion
}
