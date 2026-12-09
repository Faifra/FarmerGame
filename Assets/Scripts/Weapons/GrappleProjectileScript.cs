using UnityEngine;

/// <summary>
/// Detects enemy and environment hits and attaches the player's grapple.
/// </summary>
public class GrappleProjectileScript : MonoBehaviour
{
    [SerializeField] private float lifetime = 3f;

    [Header("Collision")]
    [SerializeField] private LayerMask environmentLayers;

    private GrappleControllerScript grappleController;
    private bool hasHit;

    public void Initialize(GrappleControllerScript controller)
    {
        grappleController = controller;
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (hasHit)
            return;

        EnemyHealthScript enemy = other.GetComponentInParent<EnemyHealthScript>();

        if (enemy != null)
        {
            hasHit = true;

            if (grappleController != null)
                grappleController.AttachToEnemy(enemy);

            Destroy(gameObject);
            return;
        }

        if (((1 << other.gameObject.layer) & environmentLayers.value) == 0)
            return;

        hasHit = true;

        if (grappleController != null)
            grappleController.AttachToEnvironment(transform.position);

        Destroy(gameObject);
    }
}
