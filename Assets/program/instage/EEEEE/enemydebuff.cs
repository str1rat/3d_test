using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class enemydebuffer : MonoBehaviour
{
    private NavMeshAgent navMeshAgent;

    [Header("ターゲット設定")]
    public Transform player; 

    [Header("移動設定")]
    public float updateInterval = 0.5f;
    public float keepDistance = 4f;    // プレイヤーからこの距離を保とうとする
    [Header("索敵設定")]
    public float detectionRange = 15f; // この範囲内に入ったら追いかける

    [Header("デバフ（弱体化）設定")]
    public float buffRadius = 8f;      // デバフが届く範囲
    public float buffInterval = 0.5f;
    public float debuffMultiplier = 0.75f; // プレイヤーの攻撃力を0.5倍にするなど

    // 現在デバフをかけているプレイヤーを管理
    private PlayerHealth targetPlayerHealth;

    void Start()
    {
        navMeshAgent = GetComponent<NavMeshAgent>();

        if (player != null)
        {
            targetPlayerHealth = player.GetComponent<PlayerHealth>();
        }

        StartCoroutine(ThinkRoutine());
        StartCoroutine(deBuffRoutine());
    }

    IEnumerator ThinkRoutine()
    {
        while (true)
        {
            if (player != null)
            {
                float distToPlayer = Vector3.Distance(transform.position, player.position);

                // ★索敵範囲内にプレイヤーがいるかチェック
                if (distToPlayer <= detectionRange)
                {
                    // 追いかける処理
                    if (distToPlayer > keepDistance)
                    {
                        navMeshAgent.isStopped = false;
                        Vector3 direction = (player.position - transform.position).normalized;
                        Vector3 stoppingPoint = player.position - (direction * keepDistance);
                        navMeshAgent.SetDestination(stoppingPoint);
                    }
                    else
                    {
                        navMeshAgent.isStopped = true;
                        navMeshAgent.velocity = Vector3.zero;
                    }
                }
                else
                {
                    // ★範囲外なら立ち止まる（またはパトロールさせる）
                    navMeshAgent.isStopped = true;
                    navMeshAgent.velocity = Vector3.zero;
                }
            }
            yield return new WaitForSeconds(updateInterval);
        }
    }
    IEnumerator deBuffRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(buffInterval);

            if (targetPlayerHealth != null)
            {
                float dist = Vector3.Distance(transform.position, player.position);

                if (dist <= buffRadius)
                {
                    // ★プレイヤーの攻撃力を半分（0.5倍）にする
                    targetPlayerHealth.attackMultiplier = 0.75f;
                    Debug.Log("<color=blue>プレイヤーの攻撃力を低下させています</color>");
                }
                else
                {
                    // 範囲外なら元に戻す
                    targetPlayerHealth.attackMultiplier = 1.0f;
                }
            }
        }
    }
    void OnDestroy()
    {
        RemoveDebuff();
    }

    // ★追加：エネミーが非アクティブになった時（シーン切り替え等）も解除
    void OnDisable()
    {
        RemoveDebuff();
    }

    // デバフを解除する共通処理
    void RemoveDebuff()
    {
        if (targetPlayerHealth != null)
        {
            targetPlayerHealth.attackMultiplier = 1.0f;
            Debug.Log("<color=green>デバッファー消滅によりデバフを解除しました</color>");
        }
    }
    void OnDrawGizmos()
    {
        Gizmos.color = Color.magenta;
        Gizmos.DrawWireSphere(transform.position, buffRadius);

        // 追跡範囲（青）
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, detectionRange);
    }
}