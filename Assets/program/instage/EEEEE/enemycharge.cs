using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class enemycharge : MonoBehaviour
{
    public Transform player;
    private NavMeshAgent navMeshAgent;
    private PlayerHealth playerHealth;

    [Header("基本設定")]
    public float walkSpeed = 3.5f;
    public float chaseDistance = 20f;

    [Header("突進設定")]
    public float chargePrepareDistance = 10f;
    public float chargeSpeed = 15.0f;
    public float chargeTime = 0.8f;
    public float attackDelay = 1.5f;
    public float rotationSpeed = 1f;

    [Header("判定のカスタマイズ")]
    public float attackWidth = 3.0f;         // 判定の横幅
    public float attackHeight = 2.0f;        // 判定の高さ
    public float attackForwardOffset = 1.5f; // 判定をどれくらい前に出すか

    [Header("攻撃・ノックバック設定")]
    public int damageAmount = 20;
    public float attackRate = 2.0f;
    public float knockbackForce = 10f;
    public float knockbackDuration = 0.2f;
    private float nextAttackTime = 0;

    private bool isCharging = false;
    private bool isPreparing = false;

    void Start()
    {
        navMeshAgent = GetComponent<NavMeshAgent>();
        navMeshAgent.speed = walkSpeed;

        if (player != null)
            playerHealth = player.GetComponent<PlayerHealth>();
    }

    void Update()
    {
        if (player == null) return;

        // 突進中のみ、広い判定チェックを行う
        if (isCharging)
        {
            CheckChargeAttack();
            return; // 突進中は移動AIの更新をスキップ
        }

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);

        if (isPreparing)
        {
            HandlePrepareMotion();
        }
        else if (distanceToPlayer <= chargePrepareDistance)
        {
            navMeshAgent.isStopped = true;
            navMeshAgent.velocity = Vector3.zero;
            HandlePrepareMotion();

            if (Time.time >= nextAttackTime)
            {
                StartCoroutine(ChargeRoutine());
            }
        }
        else if (distanceToPlayer <= chaseDistance)
        {
            navMeshAgent.isStopped = false;
            navMeshAgent.speed = walkSpeed;
            navMeshAgent.SetDestination(player.position);
        }
        else
        {
            navMeshAgent.isStopped = true;
            navMeshAgent.velocity = Vector3.zero;
        }
    }

    // ★広い判定をチェックするメソッド
    void CheckChargeAttack()
    {
        Vector3 halfExtents = new Vector3(attackWidth / 2f, attackHeight / 2f, 0.5f);
        Vector3 center = transform.position + transform.forward * attackForwardOffset;

        // 箱状の範囲内にいるコライダーを取得
        Collider[] hitColliders = Physics.OverlapBox(center, halfExtents, transform.rotation);

        foreach (var hit in hitColliders)
        {
            if (hit.CompareTag("Player"))
            {
                ExecuteHit(hit);
                break; // 1回当たればループ終了
            }
        }
    }

    // ★命中時の共通処理
    void ExecuteHit(Collider other)
    {
        if (playerHealth != null)
        {
            // 1. 自身の健康状態（enemyshealth）からダメージ倍率を取得する
            enemyshealth myHealth = GetComponent<enemyshealth>();
            float multiplier = 1.0f; // デフォルトは1倍

            if (myHealth != null)
            {
                multiplier = myHealth.damageMultiplier;
            }

            // 2. 倍率を計算した最終ダメージを算出
            // Mathf.RoundToInt で四捨五入して整数（int）にします
            int finalDamage = Mathf.RoundToInt(damageAmount + multiplier);

            // 3. プレイヤーにダメージを与える
            playerHealth.TakeDamage(finalDamage);

            // --- 以下、ノックバック等の既存処理 ---
            PlayerMovementRB playerMove = other.GetComponent<PlayerMovementRB>();
            if (playerMove != null)
            {
                Vector3 pushDirection = (other.transform.position - transform.position).normalized;
                playerMove.ApplyKnockback(pushDirection * knockbackForce, knockbackDuration);
            }

            isCharging = false;
            navMeshAgent.velocity = Vector3.zero;
            navMeshAgent.isStopped = true;
            nextAttackTime = Time.time + attackRate;

            Debug.Log($"突進命中！ダメージ: {finalDamage} (倍率: {multiplier})");
        }
    }
    IEnumerator ChargeRoutine()
    {
        isPreparing = true;
        navMeshAgent.isStopped = true;
        navMeshAgent.velocity = Vector3.zero;

        yield return new WaitForSeconds(attackDelay);

        isPreparing = false;
        isCharging = true;

        Vector3 chargeDirection = (player.position - transform.position).normalized;
        chargeDirection.y = 0;
        Vector3 targetPos = transform.position + chargeDirection * 50f;

        navMeshAgent.isStopped = false;
        navMeshAgent.speed = chargeSpeed;
        navMeshAgent.acceleration = 100f;
        navMeshAgent.SetDestination(targetPos);

        yield return new WaitForSeconds(chargeTime);

        // 当たらずに時間が経過した場合の終了処理
        if (isCharging)
        {
            isCharging = false;
            navMeshAgent.speed = walkSpeed;
            navMeshAgent.acceleration = 8f;
            nextAttackTime = Time.time + attackRate;
        }
    }

    void HandlePrepareMotion()
    {
        Vector3 targetDirection = (player.position - transform.position).normalized;
        targetDirection.y = 0;
        if (targetDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(targetDirection);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }
    }

    // ★可視化のためのギズモ描画
    void OnDrawGizmos()
    {
        // 既存の距離円
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, chargePrepareDistance);
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, chaseDistance);

        // ★攻撃判定の可視化
        Gizmos.color = isCharging ? Color.magenta : Color.cyan;
        Matrix4x4 oldMatrix = Gizmos.matrix;

        // エネミーの向きに合わせて箱を傾ける
        Gizmos.matrix = Matrix4x4.TRS(
            transform.position + transform.forward * attackForwardOffset,
            transform.rotation,
            Vector3.one
        );

        // 判定の大きさを立方体で表示
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(attackWidth, attackHeight, 1.0f));

        Gizmos.matrix = oldMatrix;
    }
}