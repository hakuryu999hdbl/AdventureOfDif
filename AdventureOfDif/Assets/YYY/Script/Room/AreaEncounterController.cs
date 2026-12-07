using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum EncounterAreaId
{
    Unassigned = 0,
    Area_01 = 1,
    Area_02 = 2,
    Area_03 = 3,
    Area_04 = 4,
    Area_05 = 5,
    Area_06 = 6,
    Area_07 = 7
}

public class AreaEncounterController : MonoBehaviour
{
    [System.Serializable]
    private sealed class EnemyWave
    {
        public GameObject[] enemies;
    }

    [Header("区域清敌存档")]
    [SerializeField, Tooltip("同一个区域预设体上的生成器请选择相同的编号。")]
    private EncounterAreaId areaId;
    [SerializeField, Min(1), Tooltip("同一区域的每个生成器使用不同编号，从 1 开始。")]
    private int encounterNumber = 1;
    [SerializeField, Tooltip("读取到区域已清理时，需要关闭的 AVG 碰撞器。")]
    private Collider2D[] avgTriggersToDisableOnRevisit;

    [Tooltip("这组敌人清理后开放的普通出口和商店出口。")]
    public GameObject[] Go;
    [SerializeField] private int postClearDialogue;
    //public RoomGenerator RoomGenerator;//寻找RoomGenerator

    [Header("敌人生成")]
    [Tooltip("玩家进入区域后立即生成的开场敌人。")]
    public GameObject[] enemyPrefabs;
    [SerializeField, Tooltip("开场敌人清完后追加的波次，按出场顺序填写。每波至少放一个敌人。")]
    private EnemyWave[] waves;
    public Transform[] spawnPoints;   // 生成点数组
    [SerializeField, Tooltip("按顺时针或逆时针排列，首尾自动相连。")]
    private Transform[] enemy5LoopPoints;
    private List<GameObject> aliveEnemies = new List<GameObject>();

    private bool areaActivated = false;//是否被触发一遍
    private string EncounterKey => $"{(int)areaId}_{encounterNumber}";

    private void Awake()
    {
        // 区域实例化时先恢复清敌状态，再让碰撞回调处理玩家进入。
        string slotName = GameFlowData.CurrentPlayer;
        if (areaId == EncounterAreaId.Unassigned || string.IsNullOrEmpty(slotName))
            return;

        SaveData saveData = SaveManager.LoadGame(slotName);
        if (saveData.ClearedEncounters?.Contains(EncounterKey) != true &&
            saveData.ClearedEncounterAreas?.Contains(areaId) != true)
            return;

        areaActivated = true;
        if (avgTriggersToDisableOnRevisit != null)
        {
            foreach (Collider2D trigger in avgTriggersToDisableOnRevisit)
            {
                if (trigger != null)
                    trigger.enabled = false;
            }
        }

        UnlockExits();
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!areaActivated && collision.CompareTag("Player"))
        {
            ActivateArea();
        }
    }

    private void ActivateArea()
    {
        var encounterWaves = new List<GameObject[]> { EnemyPrefabsOnly(enemyPrefabs) };
        if (waves != null)
        {
            foreach (EnemyWave wave in waves)
            {
                GameObject[] enemies = EnemyPrefabsOnly(wave?.enemies);
                if (enemies.Length == 0)
                {
                    Debug.LogWarning($"第 {encounterWaves.Count} 波需要至少一个敌人。", this);
                    return;
                }

                encounterWaves.Add(enemies);
            }
        }

        Transform[] validSpawnPoints = System.Array.FindAll(
            spawnPoints ?? System.Array.Empty<Transform>(), point => point != null);
        if (validSpawnPoints.Length == 0 && (encounterWaves[0].Length > 0 || encounterWaves.Count > 1))
        {
            Debug.LogWarning("需要至少一个敌人生成点。", this);
            return;
        }

        areaActivated = true;
        StartCoroutine(RunEncounter(encounterWaves, validSpawnPoints));
    }

    private static GameObject[] EnemyPrefabsOnly(GameObject[] enemies)
    {
        return System.Array.FindAll(enemies ?? System.Array.Empty<GameObject>(), enemy => enemy != null);
    }

    private void SpawnWave(GameObject[] enemies, Transform[] validSpawnPoints)
    {
        foreach (GameObject enemyPrefab in enemies)
        {
            Transform spawnPoint = validSpawnPoints[Random.Range(0, validSpawnPoints.Length)];

            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(1.5f, 0.5f);
            Vector3 spawnPosition = spawnPoint.position + new Vector3(offset.x, offset.y, 0);

            GameObject enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
            Enemy_5 enemy5 = enemy.GetComponentInChildren<Enemy_5>();
            if (enemy5 != null)
                enemy5.SetLoopPoints(enemy5LoopPoints);
            aliveEnemies.Add(enemy);
        }
    }

    private IEnumerator RunEncounter(List<GameObject[]> encounterWaves, Transform[] validSpawnPoints)
    {
        var checkInterval = new WaitForSeconds(1f);
        for (int waveIndex = 0; waveIndex < encounterWaves.Count; waveIndex++)
        {
            if (waveIndex > 0)
            {
                StageClearBanner banner = RoomGenerator.instance.stageClearBanner;
                // 仅有一波追加敌人时，仍使用 WAVE 1 提示。
                bool isFinalWave = waveIndex > 1 && waveIndex == encounterWaves.Count - 1;
                if (banner != null && banner.PlayWave(waveIndex, isFinalWave))
                    yield return new WaitWhile(() => banner != null && banner.isActiveAndEnabled);
            }
            else if (encounterWaves[0].Length == 0 && encounterWaves.Count > 1)
            {
                continue;
            }

            SpawnWave(encounterWaves[waveIndex], validSpawnPoints);
            do
            {
                yield return checkInterval;
                aliveEnemies.RemoveAll(enemy => enemy == null);
            }
            while (aliveEnemies.Count > 0);
        }

        SaveEncounterClear();

        UIManager ui = UIManager.instance;
        OpenAVG introDialogue = ui.clearAVG;
        if (postClearDialogue > 0)
        {
            yield return new WaitUntil(() => ui.CurrentChooseMenu != UIManager.AvgMenuState);
            ui.OpenAVG(postClearDialogue);
            yield return new WaitUntil(() => ui.CurrentChooseMenu != UIManager.AvgMenuState);
        }
        else if (introDialogue != null && introDialogue.Number_2 != 0)
        {
            introDialogue.TriggerAVG();
        }

        UnlockExits();
        if (ui.CurrentChooseMenu == UIManager.AvgMenuState)
            yield return new WaitUntil(() => ui.CurrentChooseMenu != UIManager.AvgMenuState);

        RoomGenerator.instance.stageClearBanner?.Play();
    }

    private void SaveEncounterClear()
    {
        string slotName = GameFlowData.CurrentPlayer;
        if (areaId == EncounterAreaId.Unassigned || string.IsNullOrEmpty(slotName))
            return;

        SaveData saveData = SaveManager.LoadGame(slotName);
        if (saveData.ClearedEncounters == null)
            saveData.ClearedEncounters = new List<string>();
        if (saveData.ClearedEncounters.Contains(EncounterKey))
            return;

        saveData.ClearedEncounters.Add(EncounterKey);
        SaveManager.SaveGame(saveData);
    }

    private void UnlockExits()
    {
        if (Go == null)
            return;

        foreach (GameObject exit in Go)
        {
            if (exit != null)
                exit.SetActive(true);
        }
    }
}
