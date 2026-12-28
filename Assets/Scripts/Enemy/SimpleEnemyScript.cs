using System.Collections;
using UnityEngine;

public class SimpleEnemyScript : MonoBehaviour
{
    [Header("Damage")]
    [SerializeField] private int damage = 1;

    [Header("Knockback")]
    [SerializeField] private float knockbackSpeed = 15f;
    [SerializeField] private float knockbackDuration = 0.15f;

    private PlayerMovementScript knockedPlayer;

    void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        Rigidbody rb = other.attachedRigidbody;

        if (rb != null && knockedPlayer == null)
        {
            PlayerMovementScript player = rb.GetComponent<PlayerMovementScript>();

            if (player != null && player.enabled)
                StartCoroutine(Knockback(player, rb));
        }

        if (GameManagerScript.IsInvulnerable)
            return;

        GameManagerScript.SetHP(GameManagerScript.GetHP() - damage);
    }

    private IEnumerator Knockback(PlayerMovementScript player, Rigidbody rb)
    {
        Vector3 direction = rb.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude < 0.0001f)
            direction = -rb.transform.forward;

        direction.Normalize();

        knockedPlayer = player;
        player.IsDashing = false;
        player.ShouldJump = false;
        player.enabled = false;
        rb.useGravity = true;

        float timer = knockbackDuration;
        while (timer > 0f && rb != null)
        {
            float fallSpeed = Mathf.Min(rb.linearVelocity.y, 0f);
            rb.linearVelocity = new Vector3(direction.x * knockbackSpeed, fallSpeed, direction.z * knockbackSpeed);

            timer -= Time.fixedDeltaTime;
            yield return new WaitForFixedUpdate();
        }

        RestorePlayer();
    }

    private void RestorePlayer()
    {
        if (knockedPlayer != null)
            knockedPlayer.enabled = true;

        knockedPlayer = null;
    }
}