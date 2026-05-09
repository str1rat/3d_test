using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class enemyshealth : MonoBehaviour
{
    private int mineHealth;
    public float damageMultiplier = 1.0f;


    void Start()
    {
        if (gameObject.name == "enemyblute")
        {
            mineHealth = 200;
        }
        else if (gameObject.name == "enemyspeed" || gameObject.name == "enemybuff" || gameObject.name == "enemydebuff")
        {
            mineHealth = 50;
        }
        else if (gameObject.name == "enemycharge")
        {
            mineHealth = 150;
        }
        else
        {
            mineHealth = 100;
        }
    }

    public void TakeEnemyDamage(int damage)
    { 
        mineHealth-=damage;
        Debug.Log(gameObject.name + "がダメージを受けました！ 残りHP: " + mineHealth);

        if (mineHealth <= 0)
        {
            Destroy(gameObject);
        }
    }
}
