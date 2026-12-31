using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class PlayerWeaponAttack
{
    [Header("Charge")]
    [SerializeField, Min(0f)] private float fullChargeHoldSeconds = 1f;
    [SerializeField] private SpriteRenderer chargeHand;
    [SerializeField] private Sprite[] chargeFullFrames;
    [SerializeField] private Sprite[] phoenixStartFrames;
    [SerializeField] private Sprite[] phoenixFlyFrames;
    [SerializeField] private Sprite[] phoenixFadeFrames;
    [SerializeField] private Sprite[] phoenixHitFrames;

    [Header("Charge damage and hitboxes")]
    [SerializeField] private BoxCollider2D chargeSlashHitbox;
    [SerializeField, Min(0)] private int chargeSlashDamage = 15;
    [SerializeField, Min(0)] private int fullChargeSlashDamage = 25;
    [SerializeField, Min(0)] private int chargePhoenixDamage = 15;
    [SerializeField, Min(0)] private int fullChargePhoenixDamage = 30;
    [SerializeField] private Vector2 phoenixHitboxSizePixels = new Vector2(200f, 120f);
    [SerializeField] private Vector2 phoenixHitboxOffsetPixels = new Vector2(30f, -10f);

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
    private bool fullChargeReached;
    private PlayerMana playerMana;
    private bool chargeManaSpent;
    private bool waitingForButterfly;
    private readonly HashSet<EnemyHealth> chargeSlashHits = new();
    private readonly List<Collider2D> chargeSlashOverlaps = new();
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
            if (waitingForButterfly && butterflyCompanion != null && !butterflyCompanion.SwordReady)
                return true;

            bool wasWaiting = waitingForButterfly;
            bool mousePressed = wasWaiting ? chargeUsesMouse : Mouse.current?.rightButton.wasPressedThisFrame == true;
            bool keyPressed = wasWaiting ? !chargeUsesMouse : Keyboard.current?.kKey.wasPressedThisFrame == true;
            waitingForButterfly = false;
            if ((!mousePressed && !keyPressed) || isAttacking || isHandlingSword || !IsLocomotionState()
                || playerAnimator.GetInteger(ChargeAirPhase) != 0
                || !playerAnimator.HasState(0, ChargeStartState) || !playerAnimator.HasState(0, ChargeHoldState)
                || !playerAnimator.HasState(0, ChargeReleaseState))
            {
                if (wasWaiting)
                    ResetWeapon();
                return false;
            }

            if (playerMana != null && !playerMana.CheckCharge())
            {
                if (wasWaiting)
                    ResetWeapon();
                return false;
            }

            if (butterflyCompanion != null && butterflyCompanion.TransformIntoSword())
            {
                chargeUsesMouse = mousePressed;
                waitingForButterfly = true;
                return true;
            }

            chargeUsesMouse = mousePressed;
            chargeReleased = !ReadChargeButton();
            phoenixSpawned = false;
            fullChargeReached = false;
            chargeManaSpent = false;
            chargeSlashHits.Clear();
            EndChargeSlashDamage();
            chargeActive = true;
            lastChargeState = 0;
            swordDamage?.StopDamage();
            playerAnimator.ResetTrigger("Attack");
            playerAnimator.ResetTrigger(ComboTrigger);
            playerAnimator.ResetTrigger("Draw");
            playerAnimator.ResetTrigger("Sheathe");
            if (chargeFlash == null) chargeFlash = CreateChargeFlash();
            SetSwordDrawn(true);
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
            RememberFullCharge(state);
            lastChargeState = stateHash;
            return true;
        }

        bool locomotion = IsLocomotionState(stateHash);
        // Allow the trigger to wait for an ongoing Idle/Walk transition to finish.
        if (lastChargeState == 0 && locomotion && playerAnimator.GetInteger(ChargeAirPhase) == 0)
            return true;

        // Observe the Animator's result; never force another animation state.
        bool completed = lastChargeState == ChargeReleaseState && locomotion;
        CancelCharge();
        SetSwordDrawn(completed);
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
        if (!IsChargeState(state.fullPathHash))
        {
            EndChargeSlashDamage();
            return true;
        }
        lastChargeState = state.fullPathHash;
        RememberFullCharge(state);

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
            if (!chargeManaSpent)
            {
                if (playerMana != null)
                    playerMana.SpendCharge();
                chargeManaSpent = true;
            }
            CheckChargeSlashDamage();
            float time = state.normalizedTime * ChargeReleaseDuration;
            if (!phoenixSpawned && time >= PhoenixLaunchTime)
            {
                phoenixSpawned = true;
                LunaChargePhoenix.Spawn(phoenixStartFrames, phoenixFlyFrames, phoenixFadeFrames, phoenixHitFrames,
                    playerSprite, playerSprite.sprite.pixelsPerUnit,
                    fullChargeReached ? fullChargePhoenixDamage : chargePhoenixDamage,
                    phoenixHitboxSizePixels, phoenixHitboxOffsetPixels);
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
        waitingForButterfly = false;
        fullChargeReached = false;
        EndChargeSlashDamage();
        chargeSlashHits.Clear();
        lastChargeState = 0;
        if (playerAnimator != null)
        {
            playerAnimator.ResetTrigger(ChargeTrigger);
            playerAnimator.SetBool(ChargeHeld, false);
        }
        if (chargeFlash != null) chargeFlash.sprite = null;
    }

    private void RememberFullCharge(AnimatorStateInfo state)
    {
        if (state.fullPathHash == ChargeHoldState && state.normalizedTime * ChargeHoldDuration >= fullChargeHoldSeconds)
            fullChargeReached = true;
    }

    // Animation events on ChargeRelease delimit the damaging portion of the slash.
    public void BeginChargeSlashDamage()
    {
        if (isActiveAndEnabled && IsCharging && chargeSlashHitbox != null)
            chargeSlashHitbox.enabled = true;
    }

    public void EndChargeSlashDamage()
    {
        if (chargeSlashHitbox != null) chargeSlashHitbox.enabled = false;
    }

    private void CheckChargeSlashDamage()
    {
        if (chargeSlashHitbox == null || !chargeSlashHitbox.enabled) return;

        // The clip animates this box's position and scale to the visible slash.
        // Query every sampled pose, including already-overlapping targets.
        Transform box = chargeSlashHitbox.transform;
        Vector3 scale = box.lossyScale;
        Vector2 size = Vector2.Scale(chargeSlashHitbox.size, new Vector2(Mathf.Abs(scale.x), Mathf.Abs(scale.y)));
        Vector2 center = box.TransformPoint(chargeSlashHitbox.offset);
        Physics2D.SyncTransforms();
        var filter = new ContactFilter2D { useTriggers = true };
        Physics2D.OverlapBox(center, size, box.eulerAngles.z, filter, chargeSlashOverlaps);
        int damage = fullChargeReached ? fullChargeSlashDamage : chargeSlashDamage;
        foreach (Collider2D other in chargeSlashOverlaps)
        {
            if (other == null) continue;
            EnemyHealth enemy = other.GetComponentInParent<EnemyHealth>();
            if (enemy != null && !enemy.IsDead && chargeSlashHits.Add(enemy))
                enemy.TakeDamage(damage, (Vector2)playerSprite.transform.position);
        }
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
