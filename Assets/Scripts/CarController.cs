using UnityEngine;

/// <summary>
/// Arcade-style car controller driven by a Rigidbody.
/// Engine and grip use ForceMode.Acceleration so behaviour is independent of mass.
/// Rotation is controlled manually: yaw from steering + alignment to the ground
/// surface (via a downward raycast) so the car tilts and climbs slopes/bridges.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
    [Header("Movement (mass-independent)")]
    [Tooltip("Top speed in units/second the car can reach under acceleration.")]
    public float maxSpeed = 25f;
    [Tooltip("Top reverse speed in units/second.")]
    public float maxReverseSpeed = 8f;
    [Tooltip("Forward acceleration in units/second^2. Mass no longer affects this.")]
    public float acceleration = 20f;
    [Tooltip("Braking deceleration in units/second^2 when reversing input while moving forward.")]
    public float brakeStrength = 35f;

    [Header("Steering")]
    [Tooltip("Degrees per second the car can turn at full steering.")]
    public float turnSpeed = 120f;
    [Tooltip("Minimum speed (units/sec) before steering has any effect.")]
    public float steerMinSpeed = 0.5f;

    [Header("Grip")]
    [Tooltip("How quickly sideways sliding is killed. Higher = more grip / less drift.")]
    [Range(0f, 30f)]
    public float gripStrength = 10f;
    [Tooltip("Grip multiplier while handbraking (Space) to allow slides.")]
    public float handbrakeGripMultiplier = 0.15f;

    [Header("Ground & Slopes")]
    [Tooltip("Which layers count as drivable ground. Default = Everything.")]
    public LayerMask groundMask = ~0;
    [Tooltip("How far below the car center to look for ground.")]
    public float groundCheckDistance = 1.5f;
    [Tooltip("Spacing of the front/rear ground sensors from the car center (roughly half the car length).")]
    public float groundSensorSpacing = 0.8f;
    [Tooltip("How quickly the car rotates to match the ground slope. Higher = follows slopes more tightly.")]
    public float alignSpeed = 18f;
    [Tooltip("How quickly the detected ground normal is smoothed. Higher = snappier, lower = smoother over bumps.")]
    public float normalSmoothSpeed = 12f;
    [Tooltip("Downward force (accel) holding the car to the road while grounded, so it hugs crests/dips instead of launching.")]
    public float groundStickForce = 15f;
    [Tooltip("Extra downward acceleration while airborne so jumps don't float. 0 = normal gravity only.")]
    public float extraGravity = 25f;

    private Rigidbody rb;
    private float throttleInput;   // -1 (reverse/brake) .. 1 (accelerate)
    private float steerInput;      // -1 (left) .. 1 (right)
    private bool handbrake;

    private bool isGrounded;
    private Vector3 groundNormal = Vector3.up;     // smoothed; used for the stick force
    private Vector3 rawGroundNormal = Vector3.up;  // per-frame; used for body alignment

    /// <summary>Current speed magnitude in units/second.</summary>
    public float CurrentSpeed => rb != null ? rb.velocity.magnitude : 0f;

    /// <summary>Signed forward speed: positive = forward, negative = reversing.</summary>
    public float ForwardSpeed => rb != null ? Vector3.Dot(rb.velocity, transform.forward) : 0f;

    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // We control rotation manually, so don't let physics constraints fight us.
        rb.constraints = RigidbodyConstraints.None;
        // Lower the center of mass so the car resists rolling over.
        rb.centerOfMass = new Vector3(0f, -0.5f, 0f);
    }

    void Update()
    {
        // Read input once per frame (input polling belongs in Update).
        throttleInput = Input.GetAxis("Vertical");
        steerInput = Input.GetAxis("Horizontal");
        handbrake = Input.GetKey(KeyCode.Space);
    }

    void FixedUpdate()
    {
        UpdateGround();
        ApplyEngine();
        ApplyRotation();
        ApplyGrip();
        ApplyGroundStick();
        ApplyAirGravity();
    }

    private void ApplyGroundStick()
    {
        // While grounded, push the car gently into the slope so it follows the
        // surface over crests and dips instead of bouncing or flying off.
        if (isGrounded)
            rb.AddForce(-groundNormal * groundStickForce, ForceMode.Acceleration);
    }

    private void ApplyAirGravity()
    {
        // While off the ground, pull the car down harder so jumps land quickly
        // instead of floating through a long arc.
        if (!isGrounded)
            rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
    }

    private void UpdateGround()
    {
        // Sample the ground at the center, front and rear of the car. Averaging
        // the hit normals gives a much smoother slope estimate across ramps and
        // bridge transitions than a single ray (which snaps abruptly at edges).
        Vector3 fwd = transform.forward * groundSensorSpacing;
        Vector3 accumulatedNormal = Vector3.zero;
        int hits = 0;

        if (SampleGround(transform.position, ref accumulatedNormal)) hits++;
        if (SampleGround(transform.position + fwd, ref accumulatedNormal)) hits++;
        if (SampleGround(transform.position - fwd, ref accumulatedNormal)) hits++;

        if (hits > 0)
        {
            isGrounded = true;
            // Raw averaged normal: the body aligns to this immediately so the car
            // pitches with the slope the moment its sensors reach it.
            rawGroundNormal = (accumulatedNormal / hits).normalized;
        }
        else
        {
            isGrounded = false;
            rawGroundNormal = Vector3.up;
        }

        // Lightly smoothed normal, only used for the ground-stick force.
        groundNormal = Vector3.Slerp(groundNormal, rawGroundNormal, normalSmoothSpeed * Time.fixedDeltaTime);
    }

    private bool SampleGround(Vector3 origin, ref Vector3 accumulatedNormal)
    {
        if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, groundCheckDistance, groundMask, QueryTriggerInteraction.Ignore))
        {
            accumulatedNormal += hit.normal;
            return true;
        }
        return false;
    }

    private void ApplyEngine()
    {
        float forwardSpeed = ForwardSpeed;

        if (throttleInput > 0.01f)
        {
            if (forwardSpeed < maxSpeed)
                rb.AddForce(transform.forward * acceleration * throttleInput, ForceMode.Acceleration);
        }
        else if (throttleInput < -0.01f)
        {
            if (forwardSpeed > 0.1f)
            {
                // Moving forward + pressing back = brake.
                rb.AddForce(transform.forward * -brakeStrength, ForceMode.Acceleration);
            }
            else if (forwardSpeed > -maxReverseSpeed)
            {
                // Stopped or already reversing = accelerate in reverse.
                rb.AddForce(transform.forward * acceleration * throttleInput, ForceMode.Acceleration);
            }
        }
    }

    private void ApplyRotation()
    {
        Quaternion rotation = rb.rotation;

        // 1) Yaw from steering, around the surface normal so turning follows the slope.
        float forwardSpeed = ForwardSpeed;
        if (Mathf.Abs(forwardSpeed) >= steerMinSpeed)
        {
            float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / maxSpeed);
            float direction = Mathf.Sign(forwardSpeed);
            float turn = steerInput * turnSpeed * speedFactor * direction * Time.fixedDeltaTime;
            rotation = Quaternion.AngleAxis(turn, rawGroundNormal) * rotation;
        }

        // 2) Align the car's up-axis to the current surface normal so it pitches up
        //    ramps/bridges as soon as the sensors detect them. alignSpeed is the only
        //    smoothing here, so the tilt follows the slope responsively.
        Vector3 forwardOnSlope = Vector3.ProjectOnPlane(rotation * Vector3.forward, rawGroundNormal);
        if (forwardOnSlope.sqrMagnitude > 0.0001f)
        {
            Quaternion target = Quaternion.LookRotation(forwardOnSlope.normalized, rawGroundNormal);
            rotation = Quaternion.Slerp(rotation, target, alignSpeed * Time.fixedDeltaTime);
        }

        rb.MoveRotation(rotation);

        // We fully control orientation, so cancel physics-induced spin from collisions.
        rb.angularVelocity = Vector3.zero;
    }

    private void ApplyGrip()
    {
        // Remove sideways velocity so the car grips the road instead of sliding.
        Vector3 sidewaysVelocity = transform.right * Vector3.Dot(rb.velocity, transform.right);
        float grip = handbrake ? gripStrength * handbrakeGripMultiplier : gripStrength;
        rb.AddForce(-sidewaysVelocity * grip, ForceMode.Acceleration);
    }

    /// <summary>Instantly reset the car to a pose and clear momentum (used on restart).</summary>
    public void ResetTo(Vector3 position, Quaternion rotation)
    {
        rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        transform.SetPositionAndRotation(position, rotation);
    }
}
