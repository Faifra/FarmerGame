using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;

/// <summary>
/// Manages grappling, pulling, tether duration, and the post-switch damage window.
/// </summary>
public class GrappleControllerScript : MonoBehaviour
{
    [Header("Pulling")]
    [SerializeField] private float playerPullSpeed = 18f;
    [SerializeField] private float enemyPullSpeed = 12f;
    [SerializeField] private float maxTetherDuration = 3f;

    [Header("Damage Window")]
    [SerializeField] private float damageMultiplier = 2f;
    [SerializeField] private float vulnerabilityDuration = 0.75f;

    [Header("Upgrade")]
    [SerializeField] private GrappleUpgradeScript grappleUpgrades;

    [Header("Visuals")]
    [SerializeField] private GameObject tetherLinePrefab;
    [SerializeField] private Transform tetherOrigin;

    private LineRenderer tetherLine;
    private GameObject tetherLineInstance;

    private InputAction attackAction;
    private InputAction pullEnemyAction;

    private Rigidbody playerBody;
    private PlayerMovementScript playerMovement;

    private EnemyHealthScript tetheredEnemy;
    private Rigidbody enemyBody;
    private NavMeshAgent enemyAgent;

    private float tetherTimer;
    private bool tethered;
    private bool pullingEnemy;
    private bool hasStartedPulling;
    private bool enemyWasAgentEnabled;

    private GrapplingWeaponScript grappleWeapon;
    public bool IsTethered => tethered;

    private bool tetheredToEnvironment;
    private Vector3 environmentAnchor;

    private void Awake()
    {
        playerBody = GetComponent<Rigidbody>();
        playerMovement = GetComponent<PlayerMovementScript>();

        attackAction = InputSystem.actions.FindAction("Grapple Pull Player");
        pullEnemyAction = InputSystem.actions.FindAction("Grapple Pull Enemy");

        if (tetherLine != null)
            tetherLine.enabled = false;
    }

    private void Update()
    {
        if (!tethered)
            return;

        tetherTimer += Time.deltaTime;

        if (tetherTimer >= maxTetherDuration)
        {
            EndTether(false);
            return;
        }

        bool pullingPlayer = attackAction != null && attackAction.IsPressed();
        bool pullingEnemyInput = pullEnemyAction != null && pullEnemyAction.IsPressed();

        bool isPulling = tetheredToEnvironment ? pullingPlayer : pullingPlayer || pullingEnemyInput;

        if (isPulling)
            hasStartedPulling = true;

        if (hasStartedPulling && !isPulling)
        {
            EndTether(false);
            return;
        }

        pullingEnemy = !tetheredToEnvironment && pullingEnemyInput;

        if (playerMovement != null)
            playerMovement.SetGrappleMovement(pullingPlayer);

        UpdateTetherLine();
    }

    private void FixedUpdate()
    {
        if (!tethered)
            return;

        if (tetheredToEnvironment)
        {
            if (attackAction != null && attackAction.IsPressed())
                PullPlayer();

            return;
        }

        if (tetheredEnemy == null)
        {
            EndTether(false);
            return;
        }

        if (pullingEnemy)
        {
            PullEnemy();
        }
        else if (attackAction != null && attackAction.IsPressed())
        {
            PullPlayer();
        }
    }

    public void AttachToEnemy(EnemyHealthScript enemy)
    {
        if (enemy == null || playerBody == null)
            return;

        if (tethered)
            EndTether(false);

        tetheredEnemy = enemy;
        enemyBody = enemy.GetComponent<Rigidbody>();
        enemyAgent = enemy.GetComponent<NavMeshAgent>();

        grappleWeapon = FindFirstObjectByType<GrapplingWeaponScript>();

        enemyWasAgentEnabled = enemyAgent != null && enemyAgent.enabled;

        tetherTimer = 0f;
        tethered = true;
        hasStartedPulling = false;
        pullingEnemy = false;
        tetheredToEnvironment = false;

        CreateTetherLine();
        UpdateTetherLine();
    }

    private void PullPlayer()
    {
        Vector3 targetPosition = tetheredToEnvironment ? environmentAnchor : tetheredEnemy.transform.position;

        Vector3 direction = targetPosition - transform.position;

        if (direction.sqrMagnitude < 0.01f)
            return;

        float speedMultiplier = grappleUpgrades != null ? grappleUpgrades.PullSpeedMultiplier : 1f;

        Vector3 pullVelocity = direction.normalized * playerPullSpeed * speedMultiplier;
        Vector3 sidewaysVelocity = playerMovement.GetGrappleSidewaysVelocity();

        playerBody.linearVelocity = pullVelocity + sidewaysVelocity;
    }

    private void PullEnemy()
    {
        Vector3 direction = transform.position - tetheredEnemy.transform.position;

        if (direction.sqrMagnitude < 0.01f)
            return;

        direction.Normalize();

        float speedMultiplier = grappleUpgrades != null ? grappleUpgrades.PullSpeedMultiplier : 1f;

        float effectiveEnemyPullSpeed = enemyPullSpeed * speedMultiplier;

        if (enemyAgent != null && enemyAgent.enabled && enemyAgent.isOnNavMesh)
        {
            enemyAgent.velocity = direction * effectiveEnemyPullSpeed;
            enemyAgent.Move(direction * effectiveEnemyPullSpeed * Time.fixedDeltaTime);
        }
        else if (enemyBody != null && !enemyBody.isKinematic)
        {
            enemyBody.linearVelocity = direction * effectiveEnemyPullSpeed;
        }
        else
        {
            tetheredEnemy.transform.position += direction * effectiveEnemyPullSpeed * Time.fixedDeltaTime;
        }
    }

    private void CreateTetherLine()
    {
        if (tetherLineInstance != null)
            Destroy(tetherLineInstance);

        if (tetherLinePrefab == null)
            return;

        tetherLineInstance = Instantiate(tetherLinePrefab);
        tetherLine = tetherLineInstance.GetComponent<LineRenderer>();

        if (tetherLine != null)
        {
            tetherLine.positionCount = 2;
            tetherLine.useWorldSpace = true;
            tetherLine.enabled = true;
        }
    }

    private void UpdateTetherLine()
    {
        if (tetherLine == null)
            return;

        Vector3 startPosition = tetherOrigin != null ? tetherOrigin.position : transform.position;

        Vector3 targetPosition = tetheredToEnvironment ? environmentAnchor : tetheredEnemy != null ? tetheredEnemy.transform.position : startPosition;

        tetherLine.SetPosition(0, startPosition);
        tetherLine.SetPosition(1, targetPosition);
    }

    public void OnWeaponSwitch()
    {
        if (!tethered)
            return;

        Vector3 pullDirection = Vector3.zero;

        if (tetheredEnemy != null)
        {
            pullDirection = (tetheredEnemy.transform.position - transform.position).normalized;
        }

        EndTether(true);

        if (playerBody != null && pullDirection.sqrMagnitude > 0f)
        {
            Vector3 velocity = playerBody.linearVelocity;
            float towardEnemySpeed = Vector3.Dot(velocity, pullDirection);

            if (towardEnemySpeed > 0f)
            {
                velocity -= pullDirection * towardEnemySpeed;
                playerBody.linearVelocity = velocity;
            }
        }

        if (playerMovement != null)
            playerMovement.SetGrappleMovement(false);
    }

    private void EndTether(bool switchedWeapon)
    {
        if (!tethered)
            return;

        GameManagerScript.GrantInvulnerability(0.5f);

        EnemyHealthScript previousEnemy = tetheredEnemy;

        tethered = false;
        pullingEnemy = false;
        tetheredEnemy = null;
        tetheredToEnvironment = false;

        if (playerMovement != null)
            playerMovement.SetGrappleMovement(false);

        if (enemyAgent != null && enemyAgent.enabled && enemyAgent.isOnNavMesh)
        {
            enemyAgent.isStopped = false;
        }

        if (tetherLineInstance != null)
        {
            Destroy(tetherLineInstance);
            tetherLineInstance = null;
            tetherLine = null;
        }

        if (switchedWeapon && previousEnemy != null)
        {
            float durationMultiplier = grappleUpgrades != null ? grappleUpgrades.VulnerabilityDurationMultiplier : 1f;

            previousEnemy.ApplyTemporaryDamageMultiplier(damageMultiplier, vulnerabilityDuration * durationMultiplier);

            if (grappleUpgrades != null && grappleUpgrades.GrapplerMomentum)
            {
                int healthToRestore = Mathf.Max(1, Mathf.RoundToInt(GameManagerScript.MaxHP * grappleUpgrades.HealthRestoredPercentage));

                GameManagerScript.RestoreHP(healthToRestore);

                if (playerMovement != null)
                {
                    playerMovement.ApplyTemporaryMovementSpeedMultiplier(grappleUpgrades.MovementSpeedMultiplier, grappleUpgrades.MovementSpeedDuration);
                }
            }
        }

        enemyBody = null;
        enemyAgent = null;
    }

    public void AttachToEnvironment(Vector3 position)
    {
        if (playerBody == null)
            return;

        grappleWeapon = FindFirstObjectByType<GrapplingWeaponScript>();

        if (tethered)
            EndTether(false);

        tetheredEnemy = null;
        enemyBody = null;
        enemyAgent = null;

        environmentAnchor = position;
        tetheredToEnvironment = true;

        tetherTimer = 0f;
        tethered = true;
        hasStartedPulling = false;
        pullingEnemy = false;

        CreateTetherLine();
        UpdateTetherLine();
    }

    private void OnDisable()
    {
        if (tethered)
            EndTether(false);
    }


    private void LateUpdate()
    {
        if (!tethered || grappleWeapon == null)
            return;

        if (!grappleWeapon.gameObject.activeInHierarchy)
            OnWeaponSwitch();
    }
}