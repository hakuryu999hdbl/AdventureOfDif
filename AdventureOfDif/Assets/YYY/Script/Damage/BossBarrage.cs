using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BossBarrage : MonoBehaviour
{
    [Header("预警")]
    public GameObject warningPrefab;

    [Header("爆炸")]
    public GameObject explosionPrefab;

    [Header("爆炸位置")]
    public Transform[] spawnPoints;

    [Header("阶段1双排弹幕")]
    [SerializeField, Min(0.01f)] private float localInterval = 0.13f;
    [SerializeField, Min(0.01f)] private float localWarningTime = 0.38f;

    [Header("阶段3扫射")]
    [SerializeField, Min(0.1f)] private float columnSpacing = 1.4f;
    [SerializeField, Min(0.01f)] private float sweepInterval = 0.16f;
    [SerializeField, Min(0.01f)] private float sweepWarningTime = 0.3f;
    [SerializeField, Min(0f)] private float edgeInset = 1f;
    [SerializeField, Min(0f), Tooltip("最后一列在场地中线前预留的距离。")]
    private float sweepCenterClearance = 0.75f;

    private readonly List<GameObject> activeWarnings = new List<GameObject>();
    private int activeLocalSweeps;
    public bool IsPlaying => gameObject.activeSelf;

    public void PlayLocal()
    {
        activeLocalSweeps++;
        gameObject.SetActive(true);
        Vector3 from = spawnPoints[0].position;
        Vector3 to = spawnPoints[spawnPoints.Length - 2].position;
        float secondRowOffset = spawnPoints[1].position.y - from.y;
        int steps = Mathf.CeilToInt(Mathf.Abs(to.x - from.x) / columnSpacing);
        StartCoroutine(Sweep(from, to, 0f, secondRowOffset, steps, includeMiddleRow: false));
    }

    public void PlaySweep(Vector3 from, Vector3 to)
    {
        if (IsPlaying)
            return;

        gameObject.SetActive(true);
        float firstRowOffset = spawnPoints[0].position.y - from.y;
        float lastRowOffset = spawnPoints[1].position.y - from.y;
        float width = Mathf.Abs(to.x - from.x);
        float inset = Mathf.Min(edgeInset, width * 0.5f);
        float direction = Mathf.Sign(to.x - from.x);
        float endDistance = Mathf.Max(inset, width * 0.5f - sweepCenterClearance);
        // 保留原有列数和节奏，缩短距离的同时保留跑位时间。
        int steps = Mathf.CeilToInt((width - 2f * inset) / columnSpacing);
        to.x = from.x + direction * endDistance;
        from.x += direction * inset;
        StartCoroutine(Sweep(from, to, firstRowOffset, lastRowOffset, steps, includeMiddleRow: true));
    }

    private IEnumerator Sweep(Vector3 from, Vector3 to, float firstRowOffset, float lastRowOffset, int steps, bool includeMiddleRow)
    {
        var intervalWait = new WaitForSeconds(includeMiddleRow ? sweepInterval : localInterval);
        var warningWait = new WaitForSeconds(includeMiddleRow ? sweepWarningTime : localWarningTime);

        for (int column = 0; column <= steps; column++)
        {
            float progress = steps == 0 ? 0f : (float)column / steps;
            Vector3 center = Vector3.Lerp(from, to, progress);
            IEnumerator strike = StrikeColumn(center, firstRowOffset, lastRowOffset, includeMiddleRow, warningWait);
            if (column == steps)
                yield return StartCoroutine(strike);
            else
            {
                StartCoroutine(strike);
                yield return intervalWait;
            }
        }

        if (includeMiddleRow || --activeLocalSweeps == 0)
            gameObject.SetActive(false);
    }

    private IEnumerator StrikeColumn(Vector3 center, float firstRowOffset, float lastRowOffset, bool includeMiddleRow, WaitForSeconds warningWait)
    {
        Vector3 first = center + Vector3.up * firstRowOffset;
        Vector3 last = center + Vector3.up * lastRowOffset;
        Vector3 middle = (first + last) * 0.5f;
        GameObject firstWarning = SpawnWarning(first);
        GameObject middleWarning = includeMiddleRow ? SpawnWarning(middle) : null;
        GameObject lastWarning = SpawnWarning(last);

        yield return warningWait;

        Strike(first, firstWarning);
        if (includeMiddleRow)
            Strike(middle, middleWarning);
        Strike(last, lastWarning);
    }

    private GameObject SpawnWarning(Vector3 position)
    {
        GameObject warning = Instantiate(warningPrefab, position, Quaternion.identity);
        activeWarnings.Add(warning);
        return warning;
    }

    private void Strike(Vector3 position, GameObject warning)
    {
        activeWarnings.Remove(warning);
        Destroy(warning);
        Destroy(Instantiate(explosionPrefab, position, Quaternion.identity), 1f);
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        activeLocalSweeps = 0;
        foreach (GameObject warning in activeWarnings)
        {
            if (warning != null)
                Destroy(warning);
        }
        activeWarnings.Clear();
    }
}
