using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerMovementRB : MonoBehaviour
{
    public float moveSpeed = 5.0f;
    public float attackRange = 2.5f;
    public float attackAngle = 60f;
    public int attackDamage = 20;
    public float attackRate = 0.5f; // 攻撃の間隔（秒）
    private float nextAttackTime = 0; // 次に攻撃できる時間
    private bool isKnockingBack = false;

    private Rigidbody rb;

    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.freezeRotation = true;
    }

    void Update()
    {
        // 1. マウスの方を向く処理
        Ray ray = Camera.main.ScreenPointToRay(Input.mousePosition);
        Plane groundPlane = new Plane(Vector3.up, transform.position);
        float rayDistance;

        if (groundPlane.Raycast(ray, out rayDistance))
        {
            Vector3 lookPoint = ray.GetPoint(rayDistance);
            Vector3 targetDirection = lookPoint - transform.position;
            targetDirection.y = 0;

            if (targetDirection.magnitude > 0.1f)
            {
                // マウスの方向を向く
                transform.rotation = Quaternion.LookRotation(targetDirection);
            }
        }

        // 2. 攻撃の入力検知（連打制限付き）
        if (Input.GetMouseButtonDown(0) && Time.time >= nextAttackTime)
        {
            Attack();
            nextAttackTime = Time.time + attackRate;
        }
    }

    // --- 外部（エネミー）から呼ばれるノックバック開始関数 ---
    public void ApplyKnockback(Vector3 force, float duration)
    {
        if (isKnockingBack) return; // 二重ノックバック防止
        StartCoroutine(KnockbackRoutine(force, duration));
    }

    private IEnumerator KnockbackRoutine(Vector3 force, float duration)
    {
        isKnockingBack = true;
        rb.linearVelocity = force; // 衝撃を与える

        yield return new WaitForSeconds(duration);

        isKnockingBack = false;
    }

    void FixedUpdate()
    {
        // ノックバック中なら、移動速度上書き処理をスキップ
        if (isKnockingBack) return;

        float horizontal = Input.GetAxisRaw("Horizontal");
        float vertical = Input.GetAxisRaw("Vertical");

 
        if (Mathf.Abs(horizontal) < 0.6f) horizontal = 0;
        if (Mathf.Abs(vertical) < 0.6f) vertical = 0;

        // --- ここからカメラ基準の移動計算 ---

        // 1. カメラの「前」と「右」の方向ベクトルを取得
        // forwardのY成分を0にして、地面に対して水平な方向だけを取り出す
        Vector3 camForward = Vector3.Scale(Camera.main.transform.forward, new Vector3(1, 0, 1)).normalized;
        Vector3 camRight = Camera.main.transform.right;

        // 2. 入力値とカメラの向きを掛け合わせて、移動方向を決定
        Vector3 movement = (camForward * vertical + camRight * horizontal).normalized;

        // 3. 移動速度の適用（Y軸の速度は維持して、落下などを妨げないようにする）
        rb.linearVelocity = new Vector3(movement.x * moveSpeed, rb.linearVelocity.y, movement.z * moveSpeed);
    }
    void Attack()
    {
        Debug.Log("プレイヤーの攻撃！");

        // 1. PlayerHealth から現在の攻撃倍率を取得する
        PlayerHealth myHealth = GetComponent<PlayerHealth>();
        float multiplier = 1.0f; // デフォルトは1倍

        if (myHealth != null)
        {
            multiplier = myHealth.attackMultiplier;
        }

        // 2. 倍率を計算した最終ダメージを算出
        int finalDamage = Mathf.RoundToInt(attackDamage * multiplier);

        Collider[] hitEnemies = Physics.OverlapSphere(transform.position, attackRange);

        foreach (Collider enemyCollider in hitEnemies)
        {
            enemyshealth health = enemyCollider.GetComponent<enemyshealth>();

            if (health != null)
            {
                Vector3 directionToEnemy = (enemyCollider.transform.position - transform.position).normalized;
                float angle = Vector3.Angle(transform.forward, directionToEnemy);

                if (angle <= attackAngle / 2f)
                {
                    // 3. 算出した finalDamage をエネミーに与える
                    health.TakeEnemyDamage(finalDamage);
                    Debug.Log($"{enemyCollider.name} に {finalDamage} ダメージ！（倍率: {multiplier}）");
                }
            }
        }
    }
    void OnDrawGizmos()
    {
        // Gizmosも attackRange に統一します
        Gizmos.color = Color.yellow;
        Vector3 leftBoundary = Quaternion.Euler(0, -attackAngle / 2f, 0) * transform.forward;
        Vector3 rightBoundary = Quaternion.Euler(0, attackAngle / 2f, 0) * transform.forward;

        Gizmos.DrawRay(transform.position, leftBoundary * attackRange);
        Gizmos.DrawRay(transform.position, rightBoundary * attackRange);

#if UNITY_EDITOR
        UnityEditor.Handles.color = new Color(1f, 1f, 0f, 0.2f); 
        UnityEditor.Handles.DrawSolidArc(
            transform.position,
            Vector3.up,
            leftBoundary,
            attackAngle,
            attackRange
        );
#endif
    }
}