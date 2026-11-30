using System.Collections.Generic;
using UnityEngine;
using Cinemachine;

public class AreaEncounterController : MonoBehaviour
{
    public GameObject[] Go;//清理区域解锁下一个场景入口
    [SerializeField] private int postClearDialogue;
    //public RoomGenerator RoomGenerator;//寻找RoomGenerator

    [Header("敌人生成")]
    public GameObject[] enemyPrefabs; // 敌人预制体数组
    public Transform[] spawnPoints;   // 生成点数组
    [SerializeField, Tooltip("按顺时针或逆时针排列，首尾自动相连。")]
    private Transform[] enemy5LoopPoints;
    private List<GameObject> aliveEnemies = new List<GameObject>();

    private bool areaActivated = false;//是否被触发一遍

  

    private void Start()
    {
        //寻找RoomGenerator
        //RoomGenerator = GameObject.FindGameObjectWithTag("RoomGenerator").GetComponent<RoomGenerator>();

    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (!areaActivated && collision.CompareTag("Player"))
        {
            //Invoke("ActivateArea", 0.5f);//有些场景直接出来会碰到来不及触发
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











                RoomGenerator.instance.GoGo.SetActive(true);//提示清理完毕

                if (Go != null)
                {
                    foreach (GameObject g in Go)
                    {
                        if (g != null)
                            g.SetActive(true);
                    }
                }//离开场景入口展示

                //Destroy(gameObject); // 删除这个触发器（可选）
                yield break;
            }
        }
    }




  
}
