using UnityEngine.InputSystem;
using Unity.Mathematics;
using UnityEngine;

public class WeaponSwayBobScript : MonoBehaviour
{

    [Header("Sway Settings")]
    [SerializeField] private float smooth;
    [SerializeField] private float multiplier;

    [Header("Vertical Offset")]
    [SerializeField] private float swayAmount = 0.05f;
    [SerializeField] private float maxSway = 0.12f;
    [SerializeField] private float smoothSpeed = 10f;

    [Header("Pitch Tilt")]
    [SerializeField] private float tiltAmount = 4f;
    [SerializeField] private float maxTilt = 1f;

    private Rigidbody rb;

    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;

    private void Awake()
    {
        initialLocalPos = transform.localPosition;
        initialLocalRot = transform.localRotation;
        rb = GameObject.FindGameObjectWithTag("Player").GetComponent<Rigidbody>();
    }


    void WeaponSway()
    {
        // get mouse input
        float mouseX = InputSystem.actions.FindAction("Look").ReadValue<Vector2>().normalized.x * multiplier;
        float mouseY = InputSystem.actions.FindAction("Look").ReadValue<Vector2>().normalized.y * multiplier;

        // calculate target rotation
        Quaternion rotationX = Quaternion.AngleAxis(-mouseY, Vector3.right);
        Quaternion rotationY = Quaternion.AngleAxis(mouseX, Vector3.up);

        Quaternion targetRotation = rotationX * rotationY;

        // rotate 
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRotation, smooth * Time.deltaTime);
    }

    void JumpSway()
    {
        float verticalVel = rb != null ? rb.linearVelocity.y : 0f;

        float targetY = Mathf.Clamp(-verticalVel * swayAmount, -maxSway, maxSway);
        Vector3 targetPos = initialLocalPos + new Vector3(0f, targetY, 0f);

        float targetPitch = Mathf.Clamp(-verticalVel * tiltAmount, -maxTilt, maxTilt);
        Quaternion targetRot = initialLocalRot * Quaternion.Euler(targetPitch, 0f, 0f);

        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * smoothSpeed);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, Time.deltaTime * smoothSpeed);
    }

    void Update()
    {
        WeaponSway();
        JumpSway();
    }

}
