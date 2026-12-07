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
    public GameObject[] enemyPrefabs; // 敌人预制体数组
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

    void ActivateArea()
    {
        areaActivated = true;

        // 生成敌人
        foreach (GameObject enemyPrefab in enemyPrefabs)
        {
            int randomIndex = Random.Range(0, spawnPoints.Length);
            Transform spawnPoint = spawnPoints[randomIndex];

            Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(1.5f, 0.5f);
            Vector3 spawnPosition = spawnPoint.position + new Vector3(offset.x, offset.y, 0);

            GameObject enemy = Instantiate(enemyPrefab, spawnPosition, Quaternion.identity);
            Enemy_5 enemy5 = enemy.GetComponentInChildren<Enemy_5>();
            if (enemy5 != null)
                enemy5.SetLoopPoints(enemy5LoopPoints);
            aliveEnemies.Add(enemy);
        }

        // 4. 监听敌人是否全部死亡
        StartCoroutine(CheckEnemiesDead());
    }

    System.Collections.IEnumerator CheckEnemiesDead()
    {
        while (true)
        {
            yield return new WaitForSeconds(1f);

            aliveEnemies.RemoveAll(e => e == null);

            if (aliveEnemies.Count == 0)
            {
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
                yield break;
            }
        }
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
