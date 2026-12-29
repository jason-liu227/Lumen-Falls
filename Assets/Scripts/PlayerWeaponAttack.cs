
using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;

public partial class PlayerWeaponAttack : MonoBehaviour
{
    [Header("Components")]
    [SerializeField] private Animator playerAnimator;
    [SerializeField] private WeaponDamage swordDamage;
    [SerializeField] private Transform swordPivot;
    [SerializeField] private SpriteRenderer playerSprite;
    [SerializeField] private SpriteRenderer swordRenderer;
    [SerializeField] private SpriteRenderer comboEffect;
    [SerializeField] private Sprite drawnIdlePose;
    [SerializeField, Min(0f)] private float drawnIdleDuration = 3f;

    private static readonly int DrawState = Animator.StringToHash("Base Layer.Draw");
    private static readonly int SheatheState = Animator.StringToHash("Base Layer.Sheathe");
    private static readonly int IdleState = Animator.StringToHash("Base Layer.Idle");
    private static readonly int WalkState = Animator.StringToHash("Base Layer.Walk");
    private static readonly int AttackState = Animator.StringToHash("Base Layer.Attack");
    private static readonly int Attack2State = Animator.StringToHash("Base Layer.Attack2");
    private static readonly int Attack3State = Animator.StringToHash("Base Layer.Attack3");
    private static readonly int ComboTrigger = Animator.StringToHash("Combo");

    private bool isAttacking;
    private bool isHandlingSword;
    private bool swordDrawn;
    private float sheatheAt;
    private int queuedAttackState;
    private int requestedAttackCount;

    private void OnDisable()
    {
        CancelCharge();
        StopAllCoroutines();
        isAttacking = false;
        isHandlingSword = false;
        swordDrawn = false;
        queuedAttackState = 0;
        requestedAttackCount = 0;
        playerAnimator.ResetTrigger(ComboTrigger);
        playerAnimator.ResetTrigger("Draw");
        playerAnimator.ResetTrigger("Sheathe");
        ResetWeapon();
    }

    private void Start()
    {
        ResetWeapon();
    }

    private void ResetWeapon()
    {
        if (comboEffect != null)
            comboEffect.sprite = null;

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
        if (UpdateCharge())
            return;
        if (isHandlingSword)
            return;

        if (!isAttacking)
        {
            if (attackPressed)
            {
                if (swordDrawn)
                    StartCoroutine(Attack());
                else
                    StartCoroutine(HandleSword(true));
            }
            else if (swordDrawn && Time.time >= sheatheAt)
            {
                StartCoroutine(HandleSword(false));
            }
            return;
        }

        if (attackPressed && requestedAttackCount < 3)
            requestedAttackCount++;

        int state = playerAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        bool hasFollowUp = (state == AttackState && requestedAttackCount >= 2) ||
                           (state == Attack2State && requestedAttackCount >= 3);
        if (hasFollowUp && queuedAttackState != state)
        {
            queuedAttackState = state;
            playerAnimator.SetTrigger(ComboTrigger);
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

    private void LateUpdate()
    {
        if (RenderCharge())
            return;
        if (!swordDrawn || isHandlingSword || isAttacking || !IsLocomotionState())
            return;

        if (drawnIdlePose != null && playerAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash == IdleState)
            playerSprite.sprite = drawnIdlePose;

        swordRenderer.transform.localPosition = new Vector3(0.91263002f, 1.43907001f, 0f);
        swordRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, 120f);
        swordRenderer.sortingOrder = 1;
    }

    private IEnumerator HandleSword(bool drawing)
    {
        isHandlingSword = true;
        int state = drawing ? DrawState : SheatheState;
        playerAnimator.SetTrigger(drawing ? "Draw" : "Sheathe");
        yield return null;

        bool entered = playerAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash == state;
        if (entered)
            swordRenderer.enabled = true;

        while (playerAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash == state)
            yield return null;

        isHandlingSword = false;
        swordDrawn = drawing && entered && IsLocomotionState();
        if (swordDrawn)
            sheatheAt = Time.time + drawnIdleDuration;
        else
            ResetWeapon();
    }

    private IEnumerator Attack()
    {
        isAttacking = true;
        queuedAttackState = 0;
        requestedAttackCount = 1;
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

        if (IsLocomotionState())
        {
            EndStabDamage();
            if (comboEffect != null)
                comboEffect.sprite = null;
            sheatheAt = Time.time + drawnIdleDuration;
        }
        else
        {
            swordDrawn = false;
            ResetWeapon();
        }
        playerAnimator.ResetTrigger(ComboTrigger);
        queuedAttackState = 0;
        requestedAttackCount = 0;
        isAttacking = false;
    }

    private bool IsAttackState()
    {
        int state = playerAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        return state == AttackState || state == Attack2State || state == Attack3State;
    }

    private bool IsLocomotionState()
    {
        int state = playerAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash;
        return state == IdleState || state == WalkState;
    }
}
