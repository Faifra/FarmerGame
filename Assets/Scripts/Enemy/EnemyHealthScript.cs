using JetBrains.Annotations;
using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Manages enemy health, damage feedback, knockback, and death.
/// </summary>
public abstract class EnemyHealthScript : MonoBehaviour
{
    // Health configuration.
    [Header("Health")]
    [SerializeField] private int maxHealth = 10;

    // Controls the spawn position and appearance of floating damage numbers.
    [Header("Damage Numbers")]
    [SerializeField] private DamageNumberScript damageNumberPrefab;
    [SerializeField] private float damageNumberForwardOffset = 0.75f;
    [SerializeField] private float damageNumberHeight = 2f;
    [SerializeField] private Vector3 damageNumberAdditionalOffset = Vector3.zero;

    [Header("Temporary Damage Vulnerability")]
    private float temporaryDamageMultiplier = 1f;
    private Coroutine damageMultiplierCoroutine;

    [SerializeField] private Collider bodyCollider;
    public Collider BodyCollider => bodyCollider;

    protected float DamageMultiplier => temporaryDamageMultiplier;
    protected MoveTo MoveToComponent => moveTo;

    [Header("Enemy Information")]
    [SerializeField] private EnemyType enemyType;
    [SerializeField] private float scaleFactor;
    [SerializeField] private float healthFactor;
    public float HealthFactor => healthFactor;
    public float ScaleFactor => scaleFactor;

    [Header("Anim")]
    [SerializeField] private Animator animator;
    [SerializeField] private float deathAnimDuration = 2f;

    public EnemyType Type => enemyType;
    public int MaxHealth
    {
        get => maxHealth;
        set => maxHealth = value;
    }

    // Check if its tutorial level
    [SerializeField] private bool isTutorial = false;

    // Current health shared with derived enemy classes
    [SerializeField] protected int currentHealth;

    public bool IsDead => isDead;

    [Header("Sound effect")]
    [SerializeField] private AudioClip[] hitSoundEffects;

    // References to additional enemy components.
    private EnemyDropsScript dropsScript;
    private int bonusDropsOnDeath;
    private WaveManager waveManager;
    private TutorialWaveManager tutorialWaveManager;
    protected MoveTo moveTo;

    // Tracks death state and any active knockback coroutine.
    private bool isDead = false;
    private Coroutine knockbackCoroutine;

    private GameObject rootedWallPrefab;
    private float rootedWallHealthMultiplier = 1f;

    // Initializes health and caches component references.
    protected virtual void Start()
    {
        isTutorial = SceneManager.GetActiveScene().name == "Tutorial";
        
        currentHealth = maxHealth;
        dropsScript = GetComponent<EnemyDropsScript>();
        waveManager = FindFirstObjectByType<WaveManager>();
        tutorialWaveManager = FindFirstObjectByType<TutorialWaveManager>();
        moveTo = GetComponent<MoveTo>();
    }

    // Applies damage and handles the resulting feedback or death.
    public virtual void TakeDamage(int damage)
    {
        if (isDead)
            return;

        int finalDamage = Mathf.RoundToInt(damage * temporaryDamageMultiplier);

        currentHealth -= finalDamage;

        ShowDamageNumber(finalDamage);
        Debug.Log($"current health: {currentHealth}");

        if (currentHealth <= 0)
        {
            Die();
        }
    }

    // Applies charged thrust damage and adds bonus drops only if it kills the enemy.
    public void TakeDamageFromChargedThrust(int damage, Vector3 knockbackDirection, float knockbackSpeed, float knockbackDuration, int bonusDrops)
    {
        if (isDead)
            return;

        bonusDropsOnDeath = Mathf.Max(0, bonusDrops);

        TakeDamage(damage, knockbackDirection, knockbackSpeed, knockbackDuration);

        if (!isDead)
        {
            bonusDropsOnDeath = 0;
        }
    }

    public virtual void TakeDamageFromSprinkler(int damage, GameObject wallPrefab, float wallHealthMultiplier = 1f)
    {
        if (isDead)
            return;

        int finalDamage = Mathf.RoundToInt(damage * temporaryDamageMultiplier);

        currentHealth -= finalDamage;

        ShowDamageNumber(finalDamage);

        if (currentHealth <= 0)
        {
            rootedWallPrefab = wallPrefab;
            rootedWallHealthMultiplier = wallHealthMultiplier;
            Die();
        }
    }

    // Spawns a damage number between the enemy and the player.
    protected void ShowDamageNumber(int damage)
    {
        if (damageNumberPrefab == null)
            return;

        Camera playerCamera = Camera.main;

        Vector3 spawnPosition = transform.position + Vector3.up * damageNumberHeight;

        if (playerCamera != null)
        {
            Vector3 directionToPlayer = playerCamera.transform.position - transform.position;

            directionToPlayer.y = 0f;

            if (directionToPlayer.sqrMagnitude > 0.001f)
            {
                directionToPlayer.Normalize();

                spawnPosition += directionToPlayer * damageNumberForwardOffset;
            }
        }

        spawnPosition += damageNumberAdditionalOffset;

        DamageNumberScript number = Instantiate(damageNumberPrefab, spawnPosition, Quaternion.identity);

        // Sound effectsstr
        StartCoroutine(StartSFX());

        number.Initialize(damage);
    }

    private IEnumerator StartSFX()
    {
        while (true)
        {
            Debug.Log("Hello");
            int index = Random.Range(0, hitSoundEffects.Length);
            AudioClip clip = hitSoundEffects[index];
            AudioManager.instance.PlaySFX(clip, GameManagerScript.GetMaxSFXVolume());
            yield return new WaitForSeconds(clip.length);
            break;
        }
    }

    // Applies damage and interrupts enemy movement with knockback.
    public virtual void TakeDamage(int damage, Vector3 knockbackDirection, float knockbackSpeed, float knockbackDuration)
    {
        if (isDead)
            return;

        TakeDamage(damage);

        if (isDead || currentHealth <= 0 || moveTo == null)
            return;

        if (knockbackCoroutine != null)
            StopCoroutine(knockbackCoroutine);

        knockbackCoroutine = StartCoroutine(moveTo.Knockback(knockbackDirection, knockbackSpeed, knockbackDuration));
    }

    // Applies knockback without dealing damage.
    public void ApplyKnockback(Vector3 direction, float speed, float duration)
    {
        if (isDead || moveTo == null)
            return;

        if (knockbackCoroutine != null)
            StopCoroutine(knockbackCoroutine);

        knockbackCoroutine = StartCoroutine(moveTo.Knockback(direction, speed, duration));
    }

    // Applies damage based on a percentage of maximum health.
    public virtual void TakePercentageDamage(float percentage)
    {
        if (isDead)
            return;

        int damage = Mathf.RoundToInt(maxHealth * percentage);

        if (damage > 0)
            TakeDamage(damage);
    }

    // Increases damage taken temporarily, replacing any previous vulnerability timer.
    public void ApplyTemporaryDamageMultiplier(float multiplier, float duration)
    {
        if (damageMultiplierCoroutine != null)
            StopCoroutine(damageMultiplierCoroutine);

        temporaryDamageMultiplier = Mathf.Max(1f, multiplier);

        damageMultiplierCoroutine = StartCoroutine(ResetDamageMultiplierAfterDelay(duration));
    }

    private IEnumerator ResetDamageMultiplierAfterDelay(float duration)
    {
        yield return new WaitForSeconds(duration);

        temporaryDamageMultiplier = 1f;
        damageMultiplierCoroutine = null;
    }

    protected void ApplyBaseHealthDamage(int finalDamage)
    {
        currentHealth -= finalDamage;

        ShowDamageNumber(finalDamage);
        //Debug.Log($"current health: {currentHealth}");

        if (currentHealth <= 0)
            Die();
    }

    // Handles death, drops, and removal of the enemy.
    protected virtual void Die()
    {
        if (isDead)
            return;

        isDead = true;

        if (moveTo != null)
        {
            moveTo.StopMovementOverride();
            moveTo.enabled = false;
        }

        UpdateDeathAnimation();

        if (rootedWallPrefab != null)
        {
            GameObject wallObject = Instantiate(rootedWallPrefab, transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));

            EnemyWallScript wallHealth = wallObject.GetComponent<EnemyWallScript>();

            if (wallHealth != null)
                wallHealth.SetHealthMultiplier(rootedWallHealthMultiplier);
        }

        if (dropsScript != null)
        {
            dropsScript.Drop(bonusDropsOnDeath);
        }

        if (waveManager != null)
        {
            waveManager.EnemyDied();
        }

        if (tutorialWaveManager != null)
        {
            tutorialWaveManager.EnemyDied();
        }

        if (GetComponent<BossUIHelperScript>())
        {
            GetComponent<BossUIHelperScript>().RemoveHealthBar();
        }

        Destroy(gameObject, animator != null ? deathAnimDuration : 0f);
    }

    private void UpdateDeathAnimation()
    {
        if (animator == null)
        {
            Debug.Log("animator is null");
            return;
        }

        animator.SetBool("die", true);
        Debug.Log("Die parameter: " + animator.GetBool("die"));
    }

    public int CurrentHealth()
    {
        return currentHealth;
    }

    protected void ApplySprinklerBaseDamage(int finalDamage, GameObject wallPrefab, float wallHealthMultiplier)
    {
        currentHealth -= finalDamage;

        ShowDamageNumber(finalDamage);

        if (currentHealth <= 0)
        {
            rootedWallPrefab = wallPrefab;
            rootedWallHealthMultiplier = wallHealthMultiplier;
            Die();
        }
    }
}