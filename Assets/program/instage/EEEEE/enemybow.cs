using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class enemybow : MonoBehaviour
{
    [Header("射撃設定")]
    public GameObject arrowPrefab; 
    public Transform firePoint;    // 矢が出る場所
    public Transform player;
    public int baseAttackDamage = 5; // 基本攻撃力
    public float attackRate = 2.0f;  // 次の攻撃までの秒数
    public float chaseDistance = 15f;
    public float rotationSpeed = 5.0f; // プレイヤーを向く速度

    private float nextAttackTime = 0; // 次に攻撃が可能になる時刻をメモする

    void Update()
    {
        if (player == null) return;

        // プレイヤーとの距離を測る
        float distance = Vector3.Distance(transform.position, player.position);

        // 範囲内にいる場合
        if (distance <= chaseDistance)
        {
            // 1. プレイヤーの方を向く
            LookAtPlayer();

            // 2. クールタイムが終わっていれば攻撃を実行
            if (Time.time >= nextAttackTime)
            {
                AttackPlayer();
                // 次に攻撃できる時間を設定
                nextAttackTime = Time.time + attackRate;
            }
        }
    }

    void LookAtPlayer()
    {
        Vector3 direction = (player.position - transform.position).normalized;
        direction.y = 0; // 上下には傾かないように
        if (direction != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, Time.deltaTime * rotationSpeed);
        }
    }

    void AttackPlayer()
    {
        // 矢を生成（矢の向きを自分の向きに）
        GameObject arrowObj = Instantiate(arrowPrefab, firePoint.position, transform.rotation);
        arrowmanager arrowScript = arrowObj.GetComponent<arrowmanager>();

        if (arrowScript != null)
        {
            // 1. 射手自身のバフ倍率を取得
            enemyshealth myHealth = GetComponent<enemyshealth>();
            float multiplier = (myHealth != null) ? myHealth.damageMultiplier : 1.0f;

            // 2. バフを乗せたダメージを計算
            int finalDamage = Mathf.RoundToInt(baseAttackDamage * multiplier);

            // 3. 矢にパラメータを渡す
            arrowScript.SetArrowDamage(finalDamage);
            arrowScript.player = this.player; // ターゲット情報を渡して飛ばす


        }
    }

    void OnDrawGizmos()
    {
        // 射撃範囲（chaseDistance）を青色で表示
        Gizmos.color = Color.blue;
        Gizmos.DrawWireSphere(transform.position, chaseDistance);
    }
}