using System.Collections;
using Unity.Cinemachine;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    [SerializeField] private int maxHealth = 100;

    [Header("Revival")]
    [SerializeField] private Transform revivePoint;
    [SerializeField, Min(0f)] private float reviveDelay = 1.5f;
    [SerializeField] private CinemachineCamera followCamera;

    private int currentHealth;
    private bool isDead = false;

    private Animator animator;
    private PlayerMovement playerMovement;
    private PlayerWeaponAttack playerAttack;
    private Rigidbody2D rb;

    public bool IsDead => isDead;

    private void Awake()
    {
        currentHealth = maxHealth;

        animator = GetComponent<Animator>();
        playerMovement = GetComponent<PlayerMovement>();
        playerAttack = GetComponent<PlayerWeaponAttack>();
        rb = GetComponent<Rigidbody2D>();
    }

    public void TakeDamage(int damage)
    {
        if (isDead || damage <= 0)
            return;

        currentHealth = Mathf.Max(0, currentHealth - damage);

        Debug.Log("Player Health: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            animator.SetTrigger("Hurt");
        }
    }

    private void Die()
    {
        isDead = true;

        animator.ResetTrigger("Hurt");
        animator.ResetTrigger("Attack");
        animator.SetBool("IsDead", true);

        // Stop player movement
        if (playerMovement != null)
            playerMovement.enabled = false;

        // Stop player attacks
        if (playerAttack != null)
            playerAttack.enabled = false;

        // Stop horizontal movement
        if (rb != null)
        {
            rb.linearVelocity = new Vector2(
                0f,
                rb.linearVelocity.y
            );
        }

        Debug.Log("Player Died");

        if (revivePoint != null)
            StartCoroutine(ReviveAfterDelay());
    }

    private IEnumerator ReviveAfterDelay()
    {
        yield return new WaitForSeconds(reviveDelay);

        Vector3 destination = revivePoint.position;
        Vector3 displacement = destination - transform.position;

        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
        rb.position = destination;
        transform.position = destination;
        if (followCamera != null)
            followCamera.OnTargetObjectWarped(transform, displacement);

        currentHealth = maxHealth;
        animator.ResetTrigger("Hurt");
        animator.ResetTrigger("Attack");
        animator.SetBool("IsDead", false);
        animator.SetFloat("Speed", 0f);
        animator.Play("Base Layer.Idle", 0, 0f);
        animator.Update(0f);

        isDead = false;
        if (playerMovement != null)
        {
            playerMovement.HideSword();
            playerMovement.enabled = true;
        }
        if (playerAttack != null)
            playerAttack.enabled = true;
    }
}

