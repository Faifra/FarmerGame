using UnityEngine;
using UnityEngine.Events;

public class PowerUpScript : MonoBehaviour
{
    [SerializeField]
    private UnityEvent powerup_pickup = new UnityEvent();

    [SerializeField]
    private PowerUpSO powerUp;

    [SerializeField]
    private PlayerMovementScript movementScript;

    [SerializeField] private TMPro.TMP_Text powerupText;

    void Start()
    {
        // Fail safe
        if(powerup_pickup == null)
            powerup_pickup = new UnityEvent();

    }

    void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            powerup_pickup.Invoke();
            IncrementPowerUp();
            if (powerUp.type == PowerUpType.FibreMagnet)
            {
                if (DropManagerScript.Instance != null)
                    DropManagerScript.Instance.IncreasePickupRange(powerUp.pickupRangeIncrease);
            }
            else
            {
                movementScript.ApplyPowerUp(powerUp);
            }
            Destroy(gameObject);
        }
    }

    public void IncrementPowerUp()
    {
        powerupText.text = (int.Parse(powerupText.text) + 1).ToString();
    }

}
