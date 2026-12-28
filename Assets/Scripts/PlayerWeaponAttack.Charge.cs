using UnityEngine;
using UnityEngine.InputSystem;

public partial class PlayerWeaponAttack
{
    [Header("Charge (animation only)")]
    [SerializeField, Min(0f)] private float fullChargeHoldSeconds = 1f;
    [SerializeField] private SpriteRenderer chargeHand;
    [SerializeField] private Sprite[] chargeFullFrames;
    [SerializeField] private Sprite[] phoenixStartFrames;
    [SerializeField] private Sprite[] phoenixFlyFrames;
    [SerializeField] private Sprite[] phoenixFadeFrames;
    [SerializeField] private Sprite[] phoenixHitFrames; // Reserved for the future impact animation.

    private static readonly int[] ChargeFullTimes = { 40, 50, 60, 60, 70 };
    private const float ChargeHoldDuration = 0.54f;
    private const float ChargeReleaseDuration = 0.76f;
    private const float PhoenixLaunchTime = 0.21f; // ChargeRelease_4.

    private static readonly int ChargeStartState = Animator.StringToHash("Base Layer.ChargeStart");
    private static readonly int ChargeHoldState = Animator.StringToHash("Base Layer.ChargeHold");
    private static readonly int ChargeReleaseState = Animator.StringToHash("Base Layer.ChargeRelease");
    private static readonly int ChargeAirPhase = Animator.StringToHash("AirPhase");
    private static readonly int ChargeTrigger = Animator.StringToHash("Charge");
    private static readonly int ChargeHeld = Animator.StringToHash("ChargeHeld");

    private bool chargeActive;
    private int lastChargeState;
    private SpriteRenderer chargeFlash;
    private bool chargeReleased, phoenixSpawned, chargeUsesMouse;
    public bool IsCharging => chargeActive;

    private SpriteRenderer CreateChargeFlash()
    {
        var obj = new GameObject("Charge Full");
        obj.transform.SetParent(playerSprite.transform, false);
        var sr = obj.AddComponent<SpriteRenderer>();
        sr.sharedMaterial = playerSprite.sharedMaterial;
        sr.sortingLayerID = playerSprite.sortingLayerID;
        sr.sortingOrder = playerSprite.sortingOrder + 4;
        return sr;
    }

    private bool UpdateCharge()
    {
        if (!IsCharging)
        {
            bool mousePressed = Mouse.current?.rightButton.wasPressedThisFrame == true;
            bool keyPressed = Keyboard.current?.kKey.wasPressedThisFrame == true;
            if ((!mousePressed && !keyPressed) || isAttacking || isHandlingSword || !IsLocomotionState()
                || playerAnimator.GetInteger(ChargeAirPhase) != 0
                || !playerAnimator.HasState(0, ChargeStartState) || !playerAnimator.HasState(0, ChargeHoldState)
                || !playerAnimator.HasState(0, ChargeReleaseState))
                return false;

            chargeUsesMouse = mousePressed;
            chargeReleased = !ReadChargeButton();
            phoenixSpawned = false;
            chargeActive = true;
            lastChargeState = 0;
            swordDamage?.StopDamage();
            playerAnimator.ResetTrigger("Attack");
            playerAnimator.ResetTrigger(ComboTrigger);
            playerAnimator.ResetTrigger("Draw");
            playerAnimator.ResetTrigger("Sheathe");
            if (chargeFlash == null) chargeFlash = CreateChargeFlash();
            swordDrawn = true;
            swordRenderer.enabled = true;

            // Input sets parameters. The Animator owns all state transitions.
            playerAnimator.SetBool(ChargeHeld, !chargeReleased);
            playerAnimator.SetTrigger(ChargeTrigger);
            return true;
        }

        if (!ReadChargeButton()) chargeReleased = true;
        playerAnimator.SetBool(ChargeHeld, !chargeReleased);

        var state = ActiveAnimatorState();
        int stateHash = state.fullPathHash;
        if (IsChargeState(stateHash))
        {
            lastChargeState = stateHash;
            return true;
        }

        bool locomotion = stateHash == IdleState || stateHash == WalkState;
        // Allow the trigger to wait for an ongoing Idle/Walk transition to finish.
        if (lastChargeState == 0 && locomotion && playerAnimator.GetInteger(ChargeAirPhase) == 0)
            return true;

        // Observe the Animator's result; never force another animation state.
        bool completed = lastChargeState == ChargeReleaseState && locomotion;
        CancelCharge();
        swordDrawn = completed;
        if (completed)
            sheatheAt = Time.time + drawnIdleDuration;
        else
            ResetWeapon();
        return true;
    }

    private bool ReadChargeButton() => chargeUsesMouse
        ? Mouse.current?.rightButton.isPressed == true
        : Keyboard.current?.kKey.isPressed == true;

    private static bool IsChargeState(int hash) =>
        hash == ChargeStartState || hash == ChargeHoldState || hash == ChargeReleaseState;

    private AnimatorStateInfo ActiveAnimatorState() => playerAnimator.IsInTransition(0)
        ? playerAnimator.GetNextAnimatorStateInfo(0)
        : playerAnimator.GetCurrentAnimatorStateInfo(0);

    private bool RenderCharge()
    {
        if (!IsCharging) return false;
        var state = ActiveAnimatorState();
        if (!IsChargeState(state.fullPathHash)) return true;
        lastChargeState = state.fullPathHash;

        // The three .anim clips own body, sword position/rotation, hand overlay,
        // and the hold/slash effects. Only the conditional visuals need code.
        chargeFlash.flipX = playerSprite.flipX;
        chargeFlash.sprite = null;
        if (state.fullPathHash == ChargeHoldState)
        {
            float time = state.normalizedTime * ChargeHoldDuration;
            chargeFlash.sprite = ChargeSpriteAt(chargeFullFrames, ChargeFullTimes, time - fullChargeHoldSeconds);
        }
        else if (state.fullPathHash == ChargeReleaseState)
        {
            float time = state.normalizedTime * ChargeReleaseDuration;
            if (!phoenixSpawned && time >= PhoenixLaunchTime)
            {
                phoenixSpawned = true;
                LunaChargePhoenix.Spawn(phoenixStartFrames, phoenixFlyFrames, phoenixFadeFrames,
                    playerSprite, playerSprite.sprite.pixelsPerUnit);
            }
        }
        return true;
    }

    private void CancelCharge()
    {
        if (IsCharging)
        {
            if (chargeHand != null) chargeHand.sprite = null;
            if (comboEffect != null) comboEffect.sprite = null;
        }
        chargeActive = false;
        lastChargeState = 0;
        if (playerAnimator != null)
        {
            playerAnimator.ResetTrigger(ChargeTrigger);
            playerAnimator.SetBool(ChargeHeld, false);
        }
        if (chargeFlash != null) chargeFlash.sprite = null;
    }

    // Frame durations are in milliseconds; the artist's variable timings are preserved.
    internal static float ChargeDuration(int[] times)
    {
        int total = 0;
        foreach (int duration in times) total += duration;
        return total / 1000f;
    }

    internal static Sprite ChargeSpriteAt(Sprite[] sprites, int[] times, float seconds, bool loop = false)
    {
        if (sprites == null || seconds < 0f) return null;
        if (loop) seconds = Mathf.Repeat(seconds, ChargeDuration(times));
        float ms = seconds * 1000f;
        for (int i = 0; i < times.Length && i < sprites.Length; i++)
        {
            if (ms < times[i]) return sprites[i];
            ms -= times[i];
        }
        return null;
    }
}
