using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class enemybrute : MonoBehaviour
{
    public Transform player;
    private float speed = 5.0f;
    private NavMeshAgent navMeshAgent;
    private float chaseDistance = 20f;

    // --- 攻撃用の設定 ---
    public float attackDistance = 4.0f;
    public int damageAmount = 30;
    public float attackRate = 3.0f;
    private float nextAttackTime = 0;
    private float attackTimer = 0;
    public float attackDelay = 2.0f;
    private PlayerHealth playerHealth;
    private bool isAttacking = false;

    void Start()
    {
        navMeshAgent = GetComponent<NavMeshAgent>();
        navMeshAgent.speed = speed;

        if (player != null)
        {
            playerHealth = player.GetComponent<PlayerHealth>();
        }
    }

    void Update()
    {
        if (player == null) return;

        // 1. 攻撃動作（溜め）中の場合は、その処理を優先して終了する
        if (isAttacking)
        {
            HandleAttackMotion();
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        // 2. 攻撃中でない場合のみ、次の行動を判定する
        if (distanceToPlayer <= attackDistance)
        {
            // 攻撃の「溜め」を開始
            isAttacking = true;
            attackTimer = 0;
        }
        else if (distanceToPlayer <= chaseDistance)
        {
            navMeshAgent.isStopped = false;
            navMeshAgent.SetDestination(player.position);
        }
        else
        {
            navMeshAgent.isStopped = true;
        }
    }

    // ★溜め動作を管理するメソッド
    void HandleAttackMotion()
    {
        navMeshAgent.isStopped = true;
        navMeshAgent.velocity = Vector3.zero;

        attackTimer += Time.deltaTime;

        // 指定の溜め時間を経過したら、実際のダメージ処理を呼ぶ
        if (attackTimer >= attackDelay)
        {
            ExecuteDamage(); // メソッド名を統一
            isAttacking = false;
            attackTimer = 0;
        }
    }

    // ★実際にダメージを与えるメソッド
    // ★実際にダメージを与えるメソッド
    void ExecuteDamage()
    {
        // 攻撃間隔（リロード）のチェック
        if (Time.time >= nextAttackTime)
        {
            // --- 追加：攻撃が当たる瞬間の距離を再確認 ---
            float currentDistance = Vector3.Distance(transform.position, player.position);

            if (currentDistance <= attackDistance)
            {
                if (playerHealth != null)
                {
                    // --- バフ倍率の計算処理を追加 ---
                    enemyshealth myHealth = GetComponent<enemyshealth>();
                    float multiplier = 1.0f; // デフォルトは1倍

                    if (myHealth != null)
                    {
                        // 自身のenemyshealthに設定されている倍率を取得
                        multiplier = myHealth.damageMultiplier;
                    }

                    // 倍率を適用した最終ダメージを計算（四捨五入して整数に）
                    int finalDamage = Mathf.RoundToInt(damageAmount * multiplier);

                    playerHealth.TakeDamage(finalDamage);
                    // ----------------------------

                    Debug.Log($"重攻撃命中！ ダメージ: {finalDamage} (倍率: {multiplier})");
                }
            }
            else
            {
                // 範囲外ならダメージを与えない
                Debug.Log("空振り");
            }

            nextAttackTime = Time.time + attackRate;
        }
    }    // --- 追加：攻撃範囲を可視化する ---
    void OnDrawGizmos()
    {
        // 攻撃範囲（attackDistance）を赤いワイヤーフレームの球で表示
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackDistance);

        // 追跡範囲（chaseDistance）
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, chaseDistance);
    }
}