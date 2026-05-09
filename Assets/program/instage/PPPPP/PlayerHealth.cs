using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 100;
    public int currentHealth;

    // ★追加：プレイヤーの攻撃力倍率（通常は1.0、デバフで0.5などになる）
    public float attackMultiplier = 1.0f;

    void Start()
    {
        currentHealth = maxHealth;
    }

    public void TakeDamage(int damage)
    {
        currentHealth -= damage;
        Debug.Log("ヒット" + currentHealth);
        if (currentHealth <= 0) Die();
    }

    void Die() { Debug.Log("ゲームオーバー"); }
}