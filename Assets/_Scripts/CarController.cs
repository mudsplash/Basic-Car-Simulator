using System;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class CarController : MonoBehaviour
{
#region Serialized Fields
    [Header("References")]
    [SerializeField] private DashboardController dashboard;
    [SerializeField] private Transform steeringWheel;
    [SerializeField] private GameObject headlightObject;

    [Header("Wheel Colliders & Meshes")]
    [SerializeField] private WheelCollider frontLeftCollider;
    [SerializeField] private WheelCollider frontRightCollider;
    [SerializeField] private WheelCollider rearLeftCollider;
    [SerializeField] private WheelCollider rearRightCollider;
    [SerializeField] private Transform frontLeftMesh;
    [SerializeField] private Transform frontRightMesh;
    [SerializeField] private Transform rearLeftMesh;
    [SerializeField] private Transform rearRightMesh;

    [Header("Car Specs")]
    [SerializeField] private float motorForce = 3200f;
    [SerializeField] private float brakeForce = 8000f;
    [SerializeField] private float maxSteerAngle = 32f;
    [SerializeField] private float steeringWheelMultiplier = 8f;
    [SerializeField] private Vector3 centerOfMassOffset = new Vector3(0f, -0.4f, 0f);

    [Header("Input Actions")]
    [SerializeField] private InputActionReference moveAction;
    [SerializeField] private InputActionReference engineToggleAction;
    [SerializeField] private InputActionReference handbrakeAction;
    [SerializeField] private InputActionReference gearUpAction;
    [SerializeField] private InputActionReference gearDownAction;
    [SerializeField] private InputActionReference leftIndicatorAction;
    [SerializeField] private InputActionReference rightIndicatorAction;
    [SerializeField] private InputActionReference headlightAction;
#endregion Serialized Fields

#region Public/Private Properties
    public bool IsEngineOn { get; private set; }
    public bool IsHandbrakeOn { get; private set; } = true;
    public bool LeftIndicatorOn { get; private set; }
    public bool RightIndicatorOn { get; private set; }
    public bool IsHeadlightOn { get; private set; }
    public string CurrentGear => gears[gearIndex];
    public float CurrentSpeedKmh { get; private set; }
#endregion Public/Private Properties
    
#region Private Fields
    // Gears : R, N, 1, 2, 3, 4, 5
    private readonly string[] gears = { "R", "N", "1", "2", "3", "4", "5" };
    private readonly float[] gearMaxSpeeds = { 40f, 0f, 40f, 80f, 130f, 190f, 270f };
    private readonly float[] gearTorqueMultipliers = { 1.5f, 0f, 1.5f, 1.2f, 1f, 0.8f, 0.6f };
    // Converts wheel RPM (at radius = 1) into realistic engine RPM for each gear
    private readonly float[] gearRatios = { 55f, 0f, 60f, 30f, 19f, 13f, 9.5f };

    private Rigidbody rb;       
    private Vector2 moveInput;
    private int gearIndex = 1; // Starts in "N"
    private float currentSteerAngle;
    private float currentRPM;
    private float fuel = 1f;
    private float engineTemp = 50f;
#endregion Private Variables

    public event Action<Collision> OnCarCollision;
    public event Action OnStateChanged;
    
    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        // Lowering center of mass stops the car from flipping on sharp turns
        rb.centerOfMass += centerOfMassOffset;
        if (headlightObject != null) headlightObject.SetActive(false);
    }

    private void OnEnable()
    {
        BindAction(moveAction, OnMove, OnMove);
        BindButton(engineToggleAction, OnEngineToggle);
        BindButton(handbrakeAction, OnHandbrakeToggle);
        BindButton(gearUpAction, OnGearUp);
        BindButton(gearDownAction, OnGearDown);
        BindButton(leftIndicatorAction, OnLeftIndicatorToggle);
        BindButton(rightIndicatorAction, OnRightIndicatorToggle);
        BindButton(headlightAction, OnHeadlightToggle);
    }

    private void OnDisable()
    {
        UnbindAction(moveAction, OnMove, OnMove);
        UnbindButton(engineToggleAction, OnEngineToggle);
        UnbindButton(handbrakeAction, OnHandbrakeToggle);
        UnbindButton(gearUpAction, OnGearUp);
        UnbindButton(gearDownAction, OnGearDown);
        UnbindButton(leftIndicatorAction, OnLeftIndicatorToggle);
        UnbindButton(rightIndicatorAction, OnRightIndicatorToggle);
        UnbindButton(headlightAction, OnHeadlightToggle);
    }

    private void FixedUpdate()
    {
        HandleSteering();
        HandleMotorAndBrakes();
        UpdateWheelMeshes();
        UpdateSimulationAndDashboard();
    }

#region Sim Functions
    private void HandleSteering()
    {
        float targetSteer = moveInput.x * maxSteerAngle;
        currentSteerAngle = Mathf.Lerp(currentSteerAngle, targetSteer, Time.fixedDeltaTime * 10f);

        frontLeftCollider.steerAngle = currentSteerAngle;
        frontRightCollider.steerAngle = currentSteerAngle;

        if (steeringWheel != null)
            steeringWheel.localRotation = Quaternion.Euler(0f, 0f, -currentSteerAngle * steeringWheelMultiplier);
    }

    private void HandleMotorAndBrakes()
    {
        float throttle = Mathf.Max(0f, moveInput.y);
        float footBrake = Mathf.Max(0f, -moveInput.y);

        // Positive = moving forward, Negative = moving backward
        float forwardSpeed = Vector3.Dot(rb.velocity, transform.forward);
        bool movingOppositeToGear = (CurrentGear == "R" && forwardSpeed > 0.5f) ||
                                    (CurrentGear != "R" && CurrentGear != "N" && forwardSpeed < -0.5f);

        bool canDrive = IsEngineOn && !IsHandbrakeOn && CurrentGear != "N" && fuel > 0f && !movingOppositeToGear;
        float appliedTorque = 0f;

        if (canDrive && throttle > 0f && CurrentSpeedKmh < gearMaxSpeeds[gearIndex])
        {
            float direction = (CurrentGear == "R") ? -1f : 1f;
            appliedTorque = throttle * motorForce * gearTorqueMultipliers[gearIndex] * direction;
        }

        frontLeftCollider.motorTorque = appliedTorque;
        frontRightCollider.motorTorque = appliedTorque;

        // Brake automatically if rolling opposite to the selected gear
        float appliedBrake = movingOppositeToGear ? brakeForce : footBrake * brakeForce;
        frontLeftCollider.brakeTorque = appliedBrake;
        frontRightCollider.brakeTorque = appliedBrake;

        float rearBrake = IsHandbrakeOn ? brakeForce * 10f : appliedBrake;
        rearLeftCollider.brakeTorque = rearBrake;
        rearRightCollider.brakeTorque = rearBrake;
    }

    private void UpdateWheelMeshes()
    {
        SyncWheel(frontLeftCollider, frontLeftMesh);
        SyncWheel(frontRightCollider, frontRightMesh);
        SyncWheel(rearLeftCollider, rearLeftMesh);
        SyncWheel(rearRightCollider, rearRightMesh);
    }

    private void SyncWheel(WheelCollider col, Transform mesh)
    {
        if (mesh == null) return;
        col.GetWorldPose(out Vector3 pos, out Quaternion rot);
        mesh.position = pos;
        mesh.rotation = rot;
    }

    private void UpdateSimulationAndDashboard()
    {
        CurrentSpeedKmh = rb.velocity.magnitude * 3.6f;

        if (IsEngineOn)
        {
            float throttle = Mathf.Max(0f, moveInput.y);
            float idleRPM = 800f;
            float targetRPM;

            if (CurrentGear == "N")
            {
                targetRPM = idleRPM + (throttle * 5500f);
            }
            else
            {
                float avgFrontWheelRPM = (Mathf.Abs(frontLeftCollider.rpm) + Mathf.Abs(frontRightCollider.rpm)) * 0.5f;
                targetRPM = Mathf.Max(idleRPM, avgFrontWheelRPM * gearRatios[gearIndex]);
            }

            currentRPM = Mathf.Lerp(currentRPM, Mathf.Clamp(targetRPM, 0f, 8000f), Time.fixedDeltaTime * 6f);

            fuel = Mathf.Max(0f, fuel - (0.0005f + throttle * 0.001f) * Time.fixedDeltaTime);
            // Warm up toward normal operating temp (90°C)
            engineTemp = Mathf.MoveTowards(engineTemp, 90f, 1.5f * Time.fixedDeltaTime);

            if (fuel <= 0f) SetEngine(false);
        }
        else
        {
            currentRPM = Mathf.Lerp(currentRPM, 0f, Time.fixedDeltaTime * 5f);
            engineTemp = Mathf.MoveTowards(engineTemp, 50f, 0.5f * Time.fixedDeltaTime);
        }

        if (dashboard != null)
        {
            dashboard.UpdateSpeed(CurrentSpeedKmh);
            dashboard.UpdateRPM(currentRPM);
            dashboard.UpdateFuel(fuel);
            dashboard.UpdateTemperature(engineTemp);
        }
    }
#endregion Sim Functions

    private void OnCollisionEnter(Collision collision) => OnCarCollision?.Invoke(collision);

#region Vehicle Events
    private void OnMove(InputAction.CallbackContext ctx) => moveInput = ctx.ReadValue<Vector2>();

    private void OnEngineToggle(InputAction.CallbackContext ctx) => SetEngine(!IsEngineOn);

    private void OnHandbrakeToggle(InputAction.CallbackContext ctx)
    {
        IsHandbrakeOn = !IsHandbrakeOn;
        dashboard?.SetHandbrake(IsHandbrakeOn);
        OnStateChanged?.Invoke();
    }

    private void OnGearUp(InputAction.CallbackContext ctx)
    {
        if (gearIndex < gears.Length - 1)
        {
            gearIndex++;
            dashboard?.SetGear(CurrentGear);
            OnStateChanged?.Invoke();
        }
    }

    private void OnGearDown(InputAction.CallbackContext ctx)
    {
        if (gearIndex > 0)
        {
            gearIndex--;
            dashboard?.SetGear(CurrentGear);
            OnStateChanged?.Invoke();
        }
    }

    private void OnLeftIndicatorToggle(InputAction.CallbackContext ctx)
    {
        LeftIndicatorOn = !LeftIndicatorOn;
        if (LeftIndicatorOn) RightIndicatorOn = false;
        dashboard?.SetLeftIndicator(LeftIndicatorOn);
        OnStateChanged?.Invoke();
    }

    private void OnRightIndicatorToggle(InputAction.CallbackContext ctx)
    {
        RightIndicatorOn = !RightIndicatorOn;
        if (RightIndicatorOn) LeftIndicatorOn = false;
        dashboard?.SetRightIndicator(RightIndicatorOn);
        OnStateChanged?.Invoke();
    }
    
    private void OnHeadlightToggle(InputAction.CallbackContext ctx)
    {
        IsHeadlightOn = !IsHeadlightOn;
        if (headlightObject != null) headlightObject.SetActive(IsHeadlightOn);
        dashboard?.SetHeadlight(IsHeadlightOn);
        OnStateChanged?.Invoke();
    }

    private void SetEngine(bool state)
    {
        IsEngineOn = state;
        dashboard?.SetEngineState(IsEngineOn);
        OnStateChanged?.Invoke();
    }
#endregion Vehicle Events

#region IA Functions
    private void BindAction(InputActionReference refAction, Action<InputAction.CallbackContext> performed, Action<InputAction.CallbackContext> canceled)
    {
        if (refAction == null) return;
        refAction.action.Enable();
        refAction.action.performed += performed;
        refAction.action.canceled += canceled;
    }

    private void UnbindAction(InputActionReference refAction, Action<InputAction.CallbackContext> performed, Action<InputAction.CallbackContext> canceled)
    {
        if (refAction == null) return;
        refAction.action.performed -= performed;
        refAction.action.canceled -= canceled;
    }

    private void BindButton(InputActionReference refAction, Action<InputAction.CallbackContext> performed)
    {
        if (refAction == null) return;
        refAction.action.Enable();
        refAction.action.performed += performed;
    }

    private void UnbindButton(InputActionReference refAction, Action<InputAction.CallbackContext> performed)
    {
        if (refAction == null) return;
        refAction.action.performed -= performed;
    }
#endregion IA Functions
}