using UnityEngine;
using System.Collections.Generic;

public class WeaponDamage : MonoBehaviour
{ 
    [SerializeField] private int damage = 10;
    [SerializeField] private Collider2D swordCollider;

    private Transform wielder;
    private PlayerMana playerMana;
    private bool canDamage = false;
    private HashSet<EnemyHealth> hitEnemies = new HashSet<EnemyHealth>();

    private void Awake()
    {
        PlayerMovement player = GetComponentInParent<PlayerMovement>();
        wielder = player != null ? player.transform : transform;
        playerMana = GetComponentInParent<PlayerMana>();

        if (swordCollider == null)
            swordCollider = GetComponent<Collider2D>();
    }

    public void StartDamage()
    {
        hitEnemies.Clear();
        canDamage = true;
    }

    public void StopDamage()
    {
        canDamage = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamage(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamage(other);
    }

    private void TryDamage(Collider2D other)
    {
        if (!canDamage)
            return;

        EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();

        if (enemy != null && !enemy.IsDead && hitEnemies.Add(enemy))
        {
            enemy.TakeDamage(damage, (Vector2)wielder.position);
            if (playerMana != null)
                playerMana.GainManaFromHit();
        }
    }
}

