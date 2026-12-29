using UnityEngine;

public class PlayerMana : MonoBehaviour
{
    [SerializeField, Min(1f)] private float maxMana = 100f;
    [SerializeField, Min(0f)] private float startMana = 0f;
    [SerializeField, Min(0f)] private float chargeCost = 50f;
    [SerializeField, Min(0f)] private float manaPerSecond = 4f;
    [SerializeField, Min(0f)] private float manaPerHit = 10f;

    private PlayerHealth playerHealth;
    private float currentMana;
    private float deniedTimer;

    public float CurrentMana => currentMana;
    public float MaxMana => maxMana;
    public float ChargeCost => chargeCost;
    public bool CanCharge => currentMana >= chargeCost;
    public bool ChargeDenied => deniedTimer > 0f;

    private void Awake()
    {
        playerHealth = GetComponent<PlayerHealth>();
        currentMana = Mathf.Clamp(startMana, 0f, maxMana);
    }

    private void Update()
    {
        if (playerHealth == null || !playerHealth.IsDead)
            GainMana(manaPerSecond * Time.deltaTime);

        deniedTimer -= Time.deltaTime;
    }

    public void GainMana(float amount)
    {
        currentMana = Mathf.Clamp(currentMana + amount, 0f, maxMana);
    }

    public void GainManaFromHit()
    {
        GainMana(manaPerHit);
    }

    public bool CheckCharge()
    {
        if (CanCharge)
            return true;

        deniedTimer = 0.35f;
        return false;
    }

    public void SpendCharge()
    {
        currentMana = Mathf.Max(0f, currentMana - chargeCost);
    }
}
