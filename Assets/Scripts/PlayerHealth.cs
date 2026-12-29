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
    [SerializeField] private CanvasGroup reviveFade;
    [SerializeField, Min(0f)] private float fadeOutDuration = 2f;
    [SerializeField, Min(0f)] private float fadeInDuration = 1f;

    private int currentHealth;
    private bool isDead = false;

    private Animator animator;
    private PlayerMovement playerMovement;
    private PlayerWeaponAttack playerAttack;
    private Rigidbody2D rb;

    public bool IsDead => isDead;
    public int CurrentHealth => currentHealth;
    public int MaxHealth => maxHealth;

    private void Awake()
    {
        currentHealth = maxHealth;

        animator = GetComponent<Animator>();
        playerMovement = GetComponent<PlayerMovement>();
        playerAttack = GetComponent<PlayerWeaponAttack>();
        rb = GetComponent<Rigidbody2D>();

        if (reviveFade != null)
            reviveFade.alpha = 0f;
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

        if (reviveFade != null)
            yield return FadeScreen(1f, fadeOutDuration);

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

        if (reviveFade != null)
        {
            // Allow the camera to render the revived position behind the black overlay.
            yield return null;
            yield return FadeScreen(0f, fadeInDuration);
        }

        isDead = false;
        if (playerMovement != null)
        {
            playerMovement.HideSword();
            playerMovement.enabled = true;
        }
        if (playerAttack != null)
            playerAttack.enabled = true;
    }

    private IEnumerator FadeScreen(float targetAlpha, float duration)
    {
        float startAlpha = reviveFade.alpha;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            reviveFade.alpha = Mathf.Lerp(startAlpha, targetAlpha, elapsed / duration);
            yield return null;
        }

        reviveFade.alpha = targetAlpha;
    }
}

