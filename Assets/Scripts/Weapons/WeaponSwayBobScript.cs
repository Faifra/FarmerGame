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

    [Header("Bobbing")]
    public float speedCurve = 1;
    public float bobExaggeration = 1;
    public Vector3 travelLimit = Vector3.one * 0.025f;
    public Vector3 bobLimit = Vector3.one * 0.01f;

    private Rigidbody rb;

    private Vector3 initialLocalPos;
    private Quaternion initialLocalRot;

    float curveSin {get => Mathf.Sin(speedCurve);}
    float curveCos {get => Mathf.Cos(speedCurve);}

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
        float verticalVel = rb.linearVelocity.y ;

        float targetY = Mathf.Clamp(-verticalVel * swayAmount, -maxSway, maxSway);
        Vector3 targetPos = initialLocalPos + new Vector3(0f, targetY, 0f);

        float targetPitch = Mathf.Clamp(-verticalVel * tiltAmount, -maxTilt, maxTilt);
        Quaternion targetRot = initialLocalRot * Quaternion.Euler(targetPitch, 0f, 0f);

        transform.localPosition = Vector3.Lerp(transform.localPosition, targetPos, Time.deltaTime * smoothSpeed);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, targetRot, Time.deltaTime * smoothSpeed);
    }


    Vector3 bobPosition;
    Vector3 bobEulerRotation;

    void WeaponBob()
    {
        Vector2 walkInput = InputSystem.actions.FindAction("Move").ReadValue<Vector2>();
        
        speedCurve += Time.deltaTime * (PlayerCollisionScript.isGrounded() ? (InputSystem.actions.FindAction("Move").ReadValue<Vector2>().y + InputSystem.actions.FindAction("Move").ReadValue<Vector2>().x)*bobExaggeration : 1f) + 0.01f;

        bobPosition.x = (curveCos*bobLimit.x*(PlayerCollisionScript.isGrounded() ? 1:0))-(walkInput.x * travelLimit.x) + initialLocalPos.x;
        bobPosition.y = (curveSin*bobLimit.y)-(InputSystem.actions.FindAction("Move").ReadValue<Vector2>().x * travelLimit.y) + initialLocalPos.y;
        bobPosition.z = -(walkInput.y * travelLimit.z) + initialLocalPos.z;

        bobEulerRotation.x = (walkInput != Vector2.zero ? multiplier * (Mathf.Sin(2*speedCurve)) : multiplier * (Mathf.Sin(2*speedCurve) / 2)) + initialLocalRot.x;
        bobEulerRotation.y = (walkInput != Vector2.zero ? multiplier * curveCos : 0) + initialLocalRot.y;
        bobEulerRotation.z = (walkInput != Vector2.zero ? multiplier * curveCos * walkInput.x : 0) + initialLocalRot.z;

        transform.localPosition = Vector3.Lerp(transform.localPosition, bobPosition, Time.deltaTime * smooth);
        transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.Euler(bobEulerRotation), Time.deltaTime * smooth);
    }

    void Update()
    {
        WeaponSway();
        JumpSway();
        WeaponBob();
    }

}
