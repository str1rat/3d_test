using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class enemyspear : MonoBehaviour
{
    public Transform player;
    private float speed = 2.5f;
    private NavMeshAgent navMeshAgent;
    private float chaseDistance = 10f;

    // --- 攻撃用の設定 ---
    public float attackDistance = 4.0f;
    public float attackAngle = 40f;// 正面の攻撃角度
    public int damageAmount = 10;
    public float attackRate = 1.0f;
    public float attackDelay = 0.5f; //短めの溜め時間（0.5秒など）

    private float nextAttackTime = 0;
    private float attackTimer = 0;
    private bool isAttacking = false; //溜め中フラグ
    private PlayerHealth playerHealth;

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

        if (isAttacking)
        {
            HandleAttackMotion();
            return;
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (distanceToPlayer <= attackDistance)
        {
            isAttacking = true;
            attackTimer = 0;

            navMeshAgent.isStopped = true;
            navMeshAgent.velocity = Vector3.zero;
        }
        else if (distanceToPlayer <= chaseDistance)
        {
            // 再開時に速度と停止フラグを確実にリセット
            navMeshAgent.isStopped = false;
            navMeshAgent.speed = speed; // ここで元の速度を再代入
            navMeshAgent.SetDestination(player.position);
        }
        else
        {
            navMeshAgent.isStopped = true;
            navMeshAgent.velocity = Vector3.zero;
        }
    }

    // 溜め動作の処理
    void HandleAttackMotion()
    {
        // 1. 移動は止めるが、向きはプレイヤーの方へ合わせる
        navMeshAgent.isStopped = true;
        navMeshAgent.velocity = Vector3.zero;

        // プレイヤーの方向を向く処理
        if (player != null)
        {
            Vector3 targetDirection = player.position - transform.position;
            targetDirection.y = 0;

            if (targetDirection != Vector3.zero)
            {
                Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * 5.0f);
            }
        }

        attackTimer += Time.deltaTime;

        if (attackTimer >= attackDelay)
        {
            ExecuteAttack();

            isAttacking = false;
            attackTimer = 0;
        }
    }

    // 実際の攻撃（角度判定付き）
    void ExecuteAttack()
    {
        if (Time.time >= nextAttackTime)
        {
            // 距離と角度の両方をチェック
            float distance = Vector3.Distance(transform.position, player.position);
            Vector3 directionToPlayer = (player.position - transform.position).normalized;
            float angle = Vector3.Angle(transform.forward, directionToPlayer);

            // 距離が近く、かつ正面（左右30度ずつ）にいる場合のみダメージ
            if (distance <= attackDistance && angle <= attackAngle / 2f)
            {
                if (playerHealth != null)
                {
                    // --- バフ倍率の計算処理を追加 ---
                    enemyshealth myHealth = GetComponent<enemyshealth>();
                    float multiplier = 1.0f; // デフォルトは1倍

                    if (myHealth != null)
                    {
                        multiplier = myHealth.damageMultiplier;
                    }

                    // 倍率を適用した最終ダメージを計算
                    int finalDamage = Mathf.RoundToInt(damageAmount * multiplier);

                    playerHealth.TakeDamage(finalDamage);
                    // ----------------------------

                    Debug.Log($"槍攻撃命中！ ダメージ: {finalDamage} (倍率: {multiplier})");
                }
            }
            else
            {
                Debug.Log("攻撃を回避されました。");
            }

            nextAttackTime = Time.time + attackRate;
        }
    }

    void OnDrawGizmos()
    {
        // 攻撃可能距離（赤）
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackDistance);

        // 攻撃有効角度（黄色のV字）
        Gizmos.color = Color.yellow;
        Vector3 leftBoundary = Quaternion.Euler(0, -attackAngle / 2f, 0) * transform.forward;
        Vector3 rightBoundary = Quaternion.Euler(0, attackAngle / 2f, 0) * transform.forward;
        Gizmos.DrawRay(transform.position, leftBoundary * attackDistance);
        Gizmos.DrawRay(transform.position, rightBoundary * attackDistance);

        // 追跡範囲（青）
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, chaseDistance);
    }
}

