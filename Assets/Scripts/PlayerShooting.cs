
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerShooting : MonoBehaviour
{
    void Awake()
    {
        if (stats != null)
        {
            fireCooldown = stats.fireCooldown;
        }
    }

    public PlayerShootingStats stats;
    public GameObject bulletPrefab;
    public Transform firePoint;
    [HideInInspector] public float fireCooldown;

    private float nextFireTime;
    private int facingDirection = 1;

    public void OnMove(InputValue value)
    {
        float horizontal = value.Get<Vector2>().x;

        if (horizontal > 0.01f)
            facingDirection = 1;
        else if (horizontal < -0.01f)
            facingDirection = -1;
    }

    public void OnAttack(InputValue value)
    {
        if (!value.isPressed || !LevelLoader.Playing)
            return;

        if (Time.time < nextFireTime)
            return;

        Shoot();
        nextFireTime = Time.time + fireCooldown;
    }

    void Shoot()
    {
        if (bulletPrefab == null || firePoint == null)
            return;

        Vector3 spawnPosition = firePoint.position;
        spawnPosition.x = transform.position.x +
                          facingDirection * stats.spawnOffset;

        GameObject newBullet = Instantiate(
            bulletPrefab,
            spawnPosition,
            Quaternion.identity
        );
        GetComponent<PlayerAnimation>()?.PlayShot(facingDirection);
        SoundManager.Play(Sfx.Shoot, 0.8f);
        JuiceManager.Burst(Fx.Shoot, spawnPosition);

        Collider2D bulletCollider =
            newBullet.GetComponent<Collider2D>();

        Collider2D playerCollider =
            GetComponent<Collider2D>();

        if (bulletCollider != null && playerCollider != null)
        {
            Physics2D.IgnoreCollision(
                bulletCollider,
                playerCollider
            );
        }

        Bullet bullet = newBullet.GetComponent<Bullet>();

        if (bullet != null)
        {
            bullet.SetDirection(
                facingDirection == 1
                ? Vector2.right
                : Vector2.left
            );
        }
    }
}
