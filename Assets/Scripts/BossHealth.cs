
using UnityEngine;
using UnityEngine.UI;

public class BossHealth : MonoBehaviour
{
    void Awake()
    {
        if (stats != null)
        {
            maxHealth = stats.maxHealth;
        }
    }

    public BossHealthStats stats;
    [HideInInspector] public int maxHealth;
    public Slider healthBar;
    public WinScreen winScreen;

    private int currentHealth;
    private CharacterFx fx;
    public int Health => currentHealth;

    void Start()
    {
        currentHealth = maxHealth;
        fx = gameObject.AddComponent<CharacterFx>();

        if (healthBar != null)
        {
            healthBar.minValue = 0;
            healthBar.maxValue = maxHealth;
            healthBar.value = currentHealth;
        }
    }

    public void TakeDamage(int damage) => TakeDamage(damage, transform.position);

    // point = where the shot touched the boss: the sparks fly from there.
    public void TakeDamage(int damage, Vector3 point)
    {
        if (currentHealth <= 0)
            return;

        currentHealth = Mathf.Max(
            currentHealth - damage, 0
        );

        if (healthBar != null)
            healthBar.value = currentHealth;

        bool dead = currentHealth <= 0;
        SoundManager.Play(dead ? Sfx.BossDeath : Sfx.EnemyHit);
        JuiceManager.Burst(Fx.BossHit, point);
        JuiceManager.Shake(dead ? 0.4f : 0.15f, dead ? 0.25f : 0.08f);
        JuiceManager.Freeze(dead ? 0.1f : 0.05f);
        if (!dead) fx.Flash();

        Debug.Log("Boss HP: " + currentHealth);

        if (currentHealth <= 0)
            Die();
    }

    void Die()
    {
        Debug.Log("Boss defeated!");

        if (LevelLoader.Instance != null) LevelLoader.Instance.DefeatBoss();
        else if (winScreen != null) winScreen.ShowWin();

        if (!JuiceManager.On) { Destroy(gameObject); return; }
        // Burn away: no more shots or collisions, the object destroys itself at the end of the dissolve.
        JuiceManager.Burst(Fx.BossDeath, GetComponent<Collider2D>().bounds.center);
        var attack = GetComponent<BossAttack>();
        if (attack != null) attack.enabled = false;
        var body = GetComponent<Rigidbody2D>();
        if (body != null) body.simulated = false;
        foreach (var hitbox in GetComponentsInChildren<Collider2D>()) hitbox.enabled = false;
        fx.Dissolve(true);
    }
}
