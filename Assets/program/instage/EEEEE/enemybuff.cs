using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class SupportBuffer : MonoBehaviour
{
    private NavMeshAgent navMeshAgent;

    [Header("移動設定")]
    public float searchRadius = 20f;   // 他の敵を探す範囲
    public float updateInterval = 1.0f; // 目標地点を更新する間隔
    public float keepDistance = 5f;    // 味方に近づきすぎない距離

    [Header("バフ（強化）設定")]
    public float buffRadius = 8f;      // 強化が届く範囲
    public float buffInterval = 1.0f;  // 強化をチェックする間隔
    public float buffMultiplier = 1.5f; // ダメージ倍率

    // バフをかけている敵を管理するリスト
    private List<enemyshealth> currentBuffedEnemies = new List<enemyshealth>();

    void Start()
    {
        navMeshAgent = GetComponent<NavMeshAgent>();
        // 味方を探して移動を開始する
        StartCoroutine(ThinkRoutine());
        // 定期的にバフを管理する
        StartCoroutine(BuffRoutine());
    }

    IEnumerator ThinkRoutine()
    {
        while (true)
        {
            Vector3 bestPoint = FindDenseEnemyPoint();
            if (bestPoint != Vector3.zero)
            {
                // --- ★ここを修正：ターゲットと自分の間の距離をチェック ---
                float distToTarget = Vector3.Distance(transform.position, bestPoint);

                if (distToTarget > keepDistance)
                {
                    // 離れている場合は近づく
                    navMeshAgent.isStopped = false;

                    // ターゲット地点そのものではなく、少し手前で止まるように計算
                    Vector3 direction = (bestPoint - transform.position).normalized;
                    Vector3 stoppingPoint = bestPoint - (direction * keepDistance);

                    navMeshAgent.SetDestination(stoppingPoint);
                }
                else
                {
                    // 十分近い場合はその場で止まる
                    navMeshAgent.isStopped = true;
                    navMeshAgent.velocity = Vector3.zero;
                }
            }
            yield return new WaitForSeconds(updateInterval);
        }
    }
    Vector3 FindDenseEnemyPoint()
    {
        Collider[] colliders = Physics.OverlapSphere(transform.position, searchRadius);
        Vector3 sumPosition = Vector3.zero;
        int count = 0;

        foreach (var col in colliders)
        {
            if (col.gameObject != this.gameObject && col.CompareTag("Enemy"))
            {
                sumPosition += col.transform.position;
                count++;
            }
        }

        if (count > 0)
        {
            return sumPosition / count;
        }
        return Vector3.zero;
    }

    IEnumerator BuffRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(buffInterval);

            // 1. 現在、範囲内にいる敵をスキャン
            Collider[] colliders = Physics.OverlapSphere(transform.position, buffRadius);
            List<enemyshealth> enemiesInRange = new List<enemyshealth>();

            foreach (var col in colliders)
            {
                enemyshealth health = col.GetComponent<enemyshealth>();
                // 自分以外の、enemyshealthを持った敵を見つけた場合
                if (health != null && col.gameObject != this.gameObject)
                {
                    enemiesInRange.Add(health);
                    // 範囲内にいるのでバフを適用
                    health.damageMultiplier = buffMultiplier;
                }
            }

            // 2. 「前回までリストにいた」けど「今回は範囲外になった」敵を解除
            for (int i = currentBuffedEnemies.Count - 1; i >= 0; i--)
            {
                enemyshealth oldEnemy = currentBuffedEnemies[i];

                // 敵がまだ存在していて、かつ今回の範囲内リストに含まれていない場合
                if (oldEnemy != null)
                {
                    if (!enemiesInRange.Contains(oldEnemy))
                    {
                        oldEnemy.damageMultiplier = 1.0f; // 解除
                    }
                }
            }

            // 3. 最後に、現在のリストを最新のものに置き換える
            currentBuffedEnemies = enemiesInRange;
        }
    }

    // 支援役が倒された時の後処理
    void OnDestroy()
    {
        if (currentBuffedEnemies != null)
        {
            foreach (var enemy in currentBuffedEnemies)
            {
                if (enemy != null)
                {
                    enemy.damageMultiplier = 1.0f;
                    Debug.Log($"支援役消滅により {enemy.name} のバフを解除しました");
                }
            }
            currentBuffedEnemies.Clear();
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, searchRadius);
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, buffRadius);
    }
}