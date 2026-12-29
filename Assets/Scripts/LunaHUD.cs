using UnityEngine;
using UnityEngine.UI;

public class LunaHUD : MonoBehaviour
{
    [Header("Player")]
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerMana playerMana;

    [Header("Images")]
    [SerializeField] private Image healthBar;
    [SerializeField] private Image lostBar;
    [SerializeField] private Image manaBar;
    [SerializeField] private Image readyBar;
    [SerializeField] private Image costMark;
    [SerializeField] private Image emblem;
    [SerializeField] private Sprite emblemOff;
    [SerializeField] private Sprite[] emblemReady;

    private float lastHealth;
    private float shownHealth;
    private float lostHealth;
    private float shownMana;
    private float lostWait;

    private void Start()
    {
        if (playerHealth == null || playerMana == null || healthBar == null || lostBar == null ||
            manaBar == null || readyBar == null || costMark == null || emblem == null)
        {
            enabled = false;
            return;
        }

        lastHealth = HealthFraction();
        shownHealth = lastHealth;
        lostHealth = shownHealth;
        shownMana = ManaFraction();
        Refresh();
    }

    private void Update()
    {
        float health = HealthFraction();
        if (health < lastHealth)
            lostWait = 0.45f;
        lastHealth = health;

        shownHealth = Mathf.MoveTowards(shownHealth, health, 4f * Time.deltaTime);
        shownMana = Mathf.MoveTowards(shownMana, ManaFraction(), 2.5f * Time.deltaTime);

        // Keep the lost health visible briefly before draining it.
        lostWait -= Time.deltaTime;
        if (lostHealth < shownHealth)
            lostHealth = shownHealth;
        else if (lostWait <= 0f)
            lostHealth = Mathf.MoveTowards(lostHealth, shownHealth, 0.6f * Time.deltaTime);

        Refresh();
    }

    private float HealthFraction()
    {
        return (float)playerHealth.CurrentHealth / Mathf.Max(1, playerHealth.MaxHealth);
    }

    private float ManaFraction()
    {
        return playerMana.CurrentMana / Mathf.Max(1f, playerMana.MaxMana);
    }

    private void Refresh()
    {
        // Part of each bar is hidden behind the medallion.
        healthBar.fillAmount = 0.09f + 0.91f * shownHealth;
        lostBar.fillAmount = 0.09f + 0.91f * lostHealth;
        manaBar.fillAmount = 0.12f + 0.88f * shownMana;
        readyBar.fillAmount = manaBar.fillAmount;

        bool ready = playerMana.CanCharge && !playerHealth.IsDead;
        readyBar.enabled = ready && Time.time % 0.8f < 0.4f;
        if (ready && emblemReady != null && emblemReady.Length > 0)
            emblem.sprite = emblemReady[(int)(Time.time * 10f) % emblemReady.Length];
        else
            emblem.sprite = emblemOff;

        float cost = Mathf.Clamp01(playerMana.ChargeCost / Mathf.Max(1f, playerMana.MaxMana));
        RectTransform bar = manaBar.rectTransform;
        float x = bar.anchoredPosition.x + bar.rect.width * (0.12f + 0.88f * cost);
        costMark.rectTransform.anchoredPosition = new Vector2(x, costMark.rectTransform.anchoredPosition.y);
        costMark.color = playerMana.ChargeDenied && Time.time % 0.12f < 0.06f ? Color.red : Color.white;
    }
}
