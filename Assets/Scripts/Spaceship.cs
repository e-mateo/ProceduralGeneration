using UnityEngine;

public class Spaceship : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5.0f;
    [SerializeField] private float rollSpeed = 90.0f;

    [SerializeField] private float velocityDamping = 1.0f;
    [SerializeField] private float lookSensitivity = 3.0f;
    [SerializeField] private float lookSmoothTime  = 0.25f;

    private Rigidbody rb;

    private Vector2 lookSmoothVelocity;
    private Vector2 smoothedMouseDelta;
    private Vector3 movementInput;

    private Vector3 localVelocity;
    private Vector3 localVelocitySmooth;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.useGravity = false;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Start()
    {
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Update()
    {
        ReadLookInput();
        ReadMovementInput();
    }

    private void FixedUpdate()
    {
        ApplyMovement();
        ApplyRotation();
    }

    private void ReadLookInput()
    {
        Vector2 target = new Vector2(Input.GetAxisRaw("Mouse X"), -Input.GetAxisRaw("Mouse Y")) * lookSensitivity;
        smoothedMouseDelta = Vector2.SmoothDamp(smoothedMouseDelta, target, ref lookSmoothVelocity, lookSmoothTime);
    }

    private void ReadMovementInput()
    {
        float forward = Input.GetAxis("Vertical");

        float up = 0.0f;
        if (Input.GetKey(KeyCode.Space)) 
            up += 1.0f;
        if (Input.GetKey(KeyCode.LeftShift)) 
            up -= 1.0f;

        movementInput = new Vector3(0.0f, up, forward);
    }

    private void ApplyMovement()
    {
        Vector3 targetLocal = movementInput * moveSpeed;
        localVelocity = Vector3.SmoothDamp(localVelocity,
                                           targetLocal,
                                           ref localVelocitySmooth,
                                           Mathf.Max(0.0001f, velocityDamping),
                                           Mathf.Infinity,
                                           Time.fixedDeltaTime);

        rb.linearVelocity = transform.TransformDirection(localVelocity);
    }

    private void ApplyRotation()
    {
        Vector3 localUp = rb.rotation * Vector3.up;
        Vector3 localRight = rb.rotation * Vector3.right;
        Vector3 localForward = rb.rotation * Vector3.forward;

        Quaternion yawQuat = Quaternion.AngleAxis(smoothedMouseDelta.x, localUp);
        Quaternion pitchQuat = Quaternion.AngleAxis(smoothedMouseDelta.y, localRight);
        Quaternion rollQuat = Quaternion.AngleAxis(-Input.GetAxis("Horizontal") * rollSpeed * Time.fixedDeltaTime, localForward);

        Quaternion newRot = yawQuat * pitchQuat * rollQuat * rb.rotation;

        rb.MoveRotation(newRot);
    }
}
