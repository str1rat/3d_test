using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class arrowmanager : MonoBehaviour
{
    float speed = 20f;
    public int damage = 5; // 基本ダメージ（予備）
    public Transform player;
    Rigidbody rb;

    // ★追加：射手から最終的なダメージを受け取る関数
    public void SetArrowDamage(int finalDamage)
    {
        damage = finalDamage;
    }

    void Start()
    {
        rb = GetComponent<Rigidbody>();

        if (player != null)
        {
            Vector3 direction = (player.position - transform.position).normalized;
            transform.forward = direction;
            rb.linearVelocity = direction * speed;
        }
        else
        {
            Debug.LogWarning("Null_target");
        }

        Destroy(gameObject, 10f);
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerHealth health = other.GetComponent<PlayerHealth>();

        if (health != null)
        {
            // ここで渡す damage は、発射時に計算済み
            health.TakeDamage(damage);
            Destroy(gameObject);
        }

        if (other.CompareTag("object"))
        {
            Debug.Log("障害物に当たりました。矢を消去します。");
            Destroy(gameObject); // 矢を消す
        }
    }
}
