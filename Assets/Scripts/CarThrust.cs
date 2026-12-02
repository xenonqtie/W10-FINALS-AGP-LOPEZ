using System;
using Unity.VisualScripting;
using UnityEngine;

public class CarThrust : MonoBehaviour
{
    public enum DriveType
    {
        RWD = 0, FWD = 1, AWD = 2
    }
    
    [SerializeField] private float engineForce = 6000f;
    [SerializeField] private float turnTorque = 6000f;
    [SerializeField] private float damping = 3000f;
    [SerializeField] private float springStrength = 20000f;
    [SerializeField] private float damperStrength = 5000f;
    [SerializeField] private float tireGrip = 1f;
    [Range(5, 45)] [SerializeField] private float maxSteerAngle = 30f;  
    [SerializeField] private Transform[] wheelAnchor = Array.Empty<Transform>();
    [SerializeField] private DriveType driveType = DriveType.RWD;
    [SerializeField] private float restLength = 0.5f;
    [SerializeField] private float wheelRadius = 0.35f;
    
    [SerializeField] private Vector3 centerOffMassOffset = new Vector3(0f, -0.4f, 0f);

    private float TurnRate => Vector3.Dot(rb.angularVelocity, transform.up);
    private float MaxRayDistance => restLength + wheelRadius;
    private bool IsFront(int i) => i < 2;
    private Quaternion WheelRotation(int i) => IsFront(i) ? transform.rotation * Quaternion.Euler(0f, steerAngle, 0) : transform.rotation;
    private Vector3 WheelForward(int i) => WheelRotation(i) * Vector3.forward;
    private Vector3 WheelRight(int i) => WheelRotation(i) * Vector3.right;
    
    private bool isDriven(int i) => driveType == DriveType.AWD || (driveType == DriveType.FWD) == IsFront(i);
    private int DrivenWheelCount => driveType == DriveType.AWD ? 4 : 2;
    
    private const int WHEEL_COUNT = 4;
    private Rigidbody rb;
    private float throttle;
    private float steering;
    private float steerAngle;
    private Vector3 thrustForce;
    private Vector3 lastVelocity;
    private float normalForce;
    private float measuredAcceleration;

    private bool grounded;
    private int groundedWheels;
    private readonly bool[] wheelGrounded = new bool[WHEEL_COUNT];
    private readonly float[] hitDistance = new float[WHEEL_COUNT];
    private readonly float[] compression = new float[WHEEL_COUNT];
    private readonly float[] springForce = new float[WHEEL_COUNT];
    private readonly Vector3[] contactPoints = new Vector3[WHEEL_COUNT];
    private readonly float[] sideForce = new float[WHEEL_COUNT];
    private readonly float[] driveForce = new float[WHEEL_COUNT];

    public Vector3 Velocity
    {
        get => rb.linearVelocity;
        set => rb.linearVelocity = value;
    }
    public float SpeedKmh => rb != null ? rb.linearVelocity.magnitude * 3.6f : 0f;

    public void ApplyCarSettings(float force, float torque, float grip, float steerAngle, DriveType drive)
    {
        engineForce = force;
        turnTorque = torque;
        tireGrip = grip;
        maxSteerAngle = steerAngle;
        driveType = drive;
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        for (int i = 0; i < hitDistance.Length; i++)
            hitDistance[i] = MaxRayDistance;

        if (wheelAnchor.Length != WHEEL_COUNT)
        {
            enabled = false;
        }

        rb.centerOfMass = centerOffMassOffset;
        rb.interpolation = RigidbodyInterpolation.Interpolate;
    }

    private void Update()
    {
        GetInputs();
    }

    private void FixedUpdate()
    {
        steerAngle = steering * maxSteerAngle;
        
        MeasureAcceleration();
        SimulateSuspension();
        ApplyTireGrip();
        ApplyDrive();
        ApplyTorque();
        ApplyTurnDamping();
    }

    private void SimulateSuspension()
    {
        groundedWheels = 0;
        normalForce = 0f;

        for (int i = 0; i < WHEEL_COUNT; i++)
        {
            SimulateWheel(i);
            if (wheelGrounded[i]) groundedWheels++;
            normalForce += springForce[i];
        }

        grounded = groundedWheels > 0;
    }

    private void SimulateWheel(int i)
    {
        var wheel = wheelAnchor[i];
        var up = transform.up;
        springForce[i] = 0;

        var hitGround = Physics.Raycast(wheel.position, -up, out var hit, MaxRayDistance, ~0,
            QueryTriggerInteraction.Ignore);
        if (!hitGround)
        {
            wheelGrounded[i] = false;
            hitDistance[i] = MaxRayDistance;
            compression[i] = 0;
            contactPoints[i] = wheel.position - up * MaxRayDistance;
            return;
        }

        wheelGrounded[i] = true;
        hitDistance[i] = hit.distance;
        contactPoints[i] = hit.point;
        compression[i] = MaxRayDistance - hit.distance;
        float cornerSpeed = Vector3.Dot(rb.GetPointVelocity(wheel.position), up);
        float force = springStrength * compression[i] - cornerSpeed * damperStrength;
        springForce[i] = Mathf.Max(0, force);
        rb.AddForceAtPosition(up * springForce[i], wheel.position);
    }

    private void ApplyTurnDamping()
    {
        if (!grounded) return;
        rb.AddTorque(-transform.up * (damping * TurnRate));
    }

    private void ApplyTorque()
    {
        if (!grounded) return;
        rb.AddTorque(transform.up * steering * turnTorque);
    }

    private void ApplyTireGrip()
    {
        float massPerWheel = rb.mass / WHEEL_COUNT;

        for (int i = 0; i < WHEEL_COUNT; i++)
        {
            if (!wheelGrounded[i])
            {
                sideForce[i] = 0;
                continue;
            }
            
            var right = WheelRight(i);
            float sideSpeed = Vector3.Dot(rb.linearVelocity, right);
            float stopSlide = -sideSpeed * massPerWheel / Time.fixedDeltaTime;
            float maxGrip = tireGrip * springForce[i];
            
            sideForce[i] = Mathf.Clamp(stopSlide, -maxGrip, maxGrip);
            rb.AddForceAtPosition(right * sideForce[i], contactPoints[i]);
        }
    }

    private void ApplyDrive()
    {
        var perWheelForce = throttle * engineForce / DrivenWheelCount;

        for (int i = 0; i < WHEEL_COUNT; i++)
        {
            driveForce[i] = 0;
            if (!isDriven(i) || !wheelGrounded[i]) continue;
            
            driveForce[i] = perWheelForce;
            
            rb.AddForceAtPosition(WheelForward(i) * driveForce[i], contactPoints[i]);
        }
    }

    private void ApplyThrust()
    {
        thrustForce = transform.forward * (throttle * engineForce);
        rb.AddForce(thrustForce);
    }

    private void GetInputs()
    {
        throttle = Input.GetAxisRaw("Vertical");
        steering = Input.GetAxisRaw("Horizontal");
    }

    private void MeasureAcceleration()
    {
        Vector3 velocity = Velocity;
        measuredAcceleration = (velocity - lastVelocity).magnitude / Time.fixedDeltaTime;
        lastVelocity = velocity;
    }
}