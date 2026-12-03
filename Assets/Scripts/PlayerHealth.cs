
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class PlayerHealth : MonoBehaviour
{
    void Awake()
    {
        if (stats != null)
        {
            maxHealth = stats.maxHealth;
            invincibilityTime = stats.invincibilityTime;
        }
    }

    public PlayerHealthStats stats;
    [HideInInspector] public int maxHealth;
    [HideInInspector] public float invincibilityTime;

    public TextMeshProUGUI healthText;

    private int currentHealth;
    public int Health => currentHealth;
    private bool isInvincible;
    private SpriteRenderer[] spriteRenderers;
    private bool[] initialVisibility;
    private CharacterFx fx;

    void Start()
    {
        currentHealth = maxHealth;
        fx = gameObject.AddComponent<CharacterFx>();
        spriteRenderers = GetComponentsInChildren<SpriteRenderer>();
        initialVisibility = new bool[spriteRenderers.Length];
        for (int i = 0; i < spriteRenderers.Length; i++)
            initialVisibility[i] = spriteRenderers[i].enabled;

        UpdateHealthUI();

        Debug.Log("Player HP: " + currentHealth);
    }

    public void TakeDamage(int damage)
    {
        if (isInvincible || currentHealth <= 0 || damage <= 0 || !LevelLoader.Playing)
            return;

        currentHealth = Mathf.Max(currentHealth - damage, 0);
        bool dead = currentHealth <= 0;
        SoundManager.Play(dead ? Sfx.Death : Sfx.Hurt);
        JuiceManager.Burst(dead ? Fx.PlayerDeath : Fx.PlayerHurt, GetComponent<Collider2D>().bounds.center);
        JuiceManager.Shake(dead ? 0.3f : 0.2f, dead ? 0.18f : 0.12f);
        JuiceManager.Freeze(dead ? 0.08f : 0.05f);
        if (!dead) fx.Flash();

        UpdateHealthUI();

        Debug.Log("Player HP: " + currentHealth);

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            StartCoroutine(DamageBlink());
        }
    }

    public bool Heal(int amount)
    {
        if (currentHealth <= 0 || currentHealth >= maxHealth)
            return false;

        currentHealth = Mathf.Min(currentHealth + amount, maxHealth);
        SoundManager.Play(Sfx.Heal);
        JuiceManager.Burst(Fx.Heal, transform.position);

        UpdateHealthUI();

        Debug.Log("Player healed! HP: " + currentHealth);

        return true;
    }

    void UpdateHealthUI()
    {
        if (healthText == null)
            return;

        healthText.text = "HP: " + currentHealth + "/" + maxHealth;
    }

    IEnumerator DamageBlink()
    {
        isInvincible = true;

        float elapsed = 0f;

        while (elapsed < invincibilityTime)
        {
            // Visible first: the hit flash plays before the first blink.
            SetSpritesVisible(true);
            yield return new WaitForSeconds(0.1f);

            SetSpritesVisible(false);
            yield return new WaitForSeconds(0.1f);

            elapsed += 0.2f;
        }

        SetSpritesVisible(true);
        isInvincible = false;
    }

    void Die()
    {
        if (LevelLoader.Instance != null)
        {
            if (JuiceManager.On)
            {
                GetComponent<Rigidbody2D>().simulated = false; // stay in place while the body burns away
                fx.Dissolve(false);
            }
            LevelLoader.Instance.Fail("Try again", true);
        }
        else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void SetSpritesVisible(bool visible)
    {
        for (int i = 0; i < spriteRenderers.Length; i++)
            if (spriteRenderers[i] != null)
                spriteRenderers[i].enabled = visible && initialVisibility[i];
    }
}

