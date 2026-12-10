
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public class PlayerWeaponAttack : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private WeaponDamage swordDamage;
    [SerializeField] private Transform swordPivot;
    [SerializeField] private SpriteRenderer playerSprite;
    [SerializeField] private SpriteRenderer swordRenderer;

    private static readonly int AttackState = Animator.StringToHash("Base Layer.Attack");
    private static readonly int Attack2State = Animator.StringToHash("Base Layer.Attack2");
    private static readonly int Attack3State = Animator.StringToHash("Base Layer.Attack3");
    private static readonly int ComboTrigger = Animator.StringToHash("Combo");

    private bool isAttacking;
    private int queuedAttackState;

    private void OnDisable()
    {
        StopAllCoroutines();
        isAttacking = false;
        queuedAttackState = 0;
        playerAnimator.ResetTrigger(ComboTrigger);
        ResetWeapon();
    }

    private void Start()
    {
        ResetWeapon();
    }

    private void ResetWeapon()
    {
        if (swordRenderer != null)
            swordRenderer.enabled = false;

        if (swordDamage != null)
            swordDamage.StopDamage();
    }

    private void Update()
    {
        // Flip weapon with player
        if (playerSprite != null && swordPivot != null)
        {
            Vector3 scale = swordPivot.localScale;

            scale.x = playerSprite.flipX
                ? -Mathf.Abs(scale.x)
                : Mathf.Abs(scale.x);

            swordPivot.localScale = scale;
        }

        bool attackPressed = Mouse.current?.leftButton.wasPressedThisFrame == true ||
                             Keyboard.current?.jKey.wasPressedThisFrame == true;
        if (!attackPressed)
            return;

        if (!isAttacking)
        {
            StartCoroutine(Attack());
        }
        else
        {
            int state = playerAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash;
            if ((state == AttackState || state == Attack2State) && queuedAttackState != state)
            {
                queuedAttackState = state;
                playerAnimator.SetTrigger(ComboTrigger);
            }
        }
    }

    // Called by each attack clip at the start of its damage window.
    public void BeginStabDamage()
    {
        if (isActiveAndEnabled && isAttacking)
            swordDamage.StartDamage();
    }

    public void EndStabDamage()
    {
        swordDamage.StopDamage();
    }

    private IEnumerator Attack()
    {
        isAttacking = true;
        queuedAttackState = 0;
        playerAnimator.ResetTrigger(ComboTrigger);
        playerAnimator.SetTrigger("Attack");

        // Wait for the Animator to evaluate the trigger.
        yield return null;

        if (IsAttackState())
        {
            swordRenderer.enabled = true;
            do
            {
                yield return null;
            }
            while (IsAttackState());
        }

        ResetWeapon();
        playerAnimator.ResetTrigger(ComboTrigger);
        queuedAttackState = 0;
        isAttacking = false;
    }

    private bool IsAttackState()
    {
        int state = playerAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        return state == AttackState || state == Attack2State || state == Attack3State;
    }
}
