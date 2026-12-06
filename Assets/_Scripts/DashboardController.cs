using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DashboardController : MonoBehaviour
{
    [Header("Speedometer")]
    [SerializeField] private Transform speedNeedle;
    [SerializeField] private TMP_Text speedDigitalText;
    [SerializeField] private float maxSpeed = 270f;
    [SerializeField] private float speedMinAngle = 135f;
    [SerializeField] private float speedMaxAngle = -135f;

    [Header("RPM Meter")]
    [SerializeField] private Transform rpmNeedle;
    [SerializeField] private float maxRPM = 8000f;
    [SerializeField] private float rpmMinAngle = 135f;
    [SerializeField] private float rpmMaxAngle = -135f;

    [Header("Fuel Meter")] //Updates every 1s
    [SerializeField] private Transform fuelNeedle;
    [SerializeField] private float fuelMinAngle = 45f;
    [SerializeField] private float fuelMaxAngle = -45f;

    [Header("Engine Temp Meter")] //Updates every 1s
    [SerializeField] private Transform tempNeedle;
    [SerializeField] private float minTemp = 50f;
    [SerializeField] private float maxTemp = 130f;
    [SerializeField] private float tempMinAngle = 45f;
    [SerializeField] private float tempMaxAngle = -45f;

    [Header("Needle Smoothing")]
    [SerializeField] private float needleSmoothSpeed = 8f;

    [Header("Indicators & Text")]
    [SerializeField] private TMP_Text gearText;
    [SerializeField] private Image leftIndicatorIcon;
    [SerializeField] private Image rightIndicatorIcon;
    [SerializeField] private Image handbrakeIcon;
    [SerializeField] private Image engineCheckIcon;
    [SerializeField] private Image headlightIcon;

    [Header("Indicator Colors & Blinking")]
    [SerializeField] private Color iconOnColor = Color.green;
    [SerializeField] private Color headlightOnColor = new Color(0.2f, 0.6f, 1f);
    [SerializeField] private Color warningOnColor = Color.red;
    [SerializeField] private Color iconOffColor = new Color(0.15f, 0.15f, 0.15f, 0.4f);
    [SerializeField] private float blinkInterval = 0.5f;

    private float targetSpeed;
    private float targetRPM;
    private float currentFuelNormalized = 1f;
    private float currentTempNormalized = 0f;

    private float displayedSpeed;
    private float displayedRPM;
    private float slowUpdateTimer;
    private const float SlowUpdateInterval = 1f;

    private bool isEngineOn;
    private bool leftIndicatorActive;
    private bool rightIndicatorActive;
    private float blinkTimer;
    private bool blinkState;

    private void Start()
    {
        SetEngineState(false);
        SetHandbrake(true);
        SetHeadlight(false);
        SetGear("N");
        UpdateSlowGauges();
    }

    private void Update()
    {
        UpdateFastGauges();

        slowUpdateTimer += Time.deltaTime;
        if (slowUpdateTimer >= SlowUpdateInterval)
        {
            slowUpdateTimer = 0f;
            UpdateSlowGauges();
        }

        HandleTurnIndicatorBlink();
    }

    private void UpdateFastGauges()
    {
        displayedSpeed = Mathf.Lerp(displayedSpeed, targetSpeed, Time.deltaTime * needleSmoothSpeed);
        displayedRPM = Mathf.Lerp(displayedRPM, targetRPM, Time.deltaTime * needleSmoothSpeed);

        if (speedNeedle != null)
        {
            float speedNormalized = Mathf.Clamp01(displayedSpeed / maxSpeed);
            speedNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(speedMinAngle, speedMaxAngle, speedNormalized));
        }

        if (speedDigitalText != null)
            speedDigitalText.text = Mathf.RoundToInt(displayedSpeed).ToString("000");

        if (rpmNeedle != null)
        {
            float rpmNormalized = Mathf.Clamp01(displayedRPM / maxRPM);
            rpmNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(rpmMinAngle, rpmMaxAngle, rpmNormalized));
        }
    }

    private void UpdateSlowGauges()
    {
        if (fuelNeedle != null)
        {
            float fuelAngle = Mathf.Lerp(fuelMinAngle, fuelMaxAngle, Mathf.Clamp01(currentFuelNormalized));
            fuelNeedle.localRotation = Quaternion.Euler(0f, 0f, fuelAngle);
        }

        if (tempNeedle != null)
        {
            float tempAngle = Mathf.Lerp(tempMinAngle, tempMaxAngle, Mathf.Clamp01(currentTempNormalized));
            tempNeedle.localRotation = Quaternion.Euler(0f, 0f, tempAngle);
        }
    }

    private void HandleTurnIndicatorBlink()
    {
        if (!leftIndicatorActive && !rightIndicatorActive)
        {
            blinkTimer = 0f;
            blinkState = false;
            return;
        }

        blinkTimer += Time.deltaTime;
        if (blinkTimer >= blinkInterval)
        {
            blinkTimer = 0f;
            blinkState = !blinkState;

            if (leftIndicatorIcon != null && leftIndicatorActive)
                leftIndicatorIcon.color = blinkState ? iconOnColor : iconOffColor;

            if (rightIndicatorIcon != null && rightIndicatorActive)
                rightIndicatorIcon.color = blinkState ? iconOnColor : iconOffColor;
        }
    }

    public void UpdateSpeed(float speedKmh) => targetSpeed = Mathf.Max(0f, speedKmh);

    public void UpdateRPM(float rpm) => targetRPM = isEngineOn ? Mathf.Max(0f, rpm) : 0f;

    public void UpdateFuel(float fuelNormalized) => currentFuelNormalized = Mathf.Clamp01(fuelNormalized);

    public void UpdateTemperature(float tempCelsius) => currentTempNormalized = Mathf.InverseLerp(minTemp, maxTemp, tempCelsius);

    public void SetGear(string gear)
    {
        if (gearText != null) gearText.text = gear;
    }

    public void SetEngineState(bool engineOn)
    {
        isEngineOn = engineOn;
        if (!isEngineOn) targetRPM = 0f;

        if (engineCheckIcon != null)
            engineCheckIcon.color = isEngineOn ? iconOffColor : warningOnColor;
    }

    public void SetLeftIndicator(bool active)
    {
        leftIndicatorActive = active;
        if (active)
        {
            rightIndicatorActive = false;
            if (rightIndicatorIcon != null) rightIndicatorIcon.color = iconOffColor;
            blinkState = true;
            blinkTimer = 0f;
            if (leftIndicatorIcon != null) leftIndicatorIcon.color = iconOnColor;
        }
        else if (leftIndicatorIcon != null)
        {
            leftIndicatorIcon.color = iconOffColor;
        }
    }

    public void SetRightIndicator(bool active)
    {
        rightIndicatorActive = active;
        if (active)
        {
            leftIndicatorActive = false;
            if (leftIndicatorIcon != null) leftIndicatorIcon.color = iconOffColor;
            blinkState = true;
            blinkTimer = 0f;
            if (rightIndicatorIcon != null) rightIndicatorIcon.color = iconOnColor;
        }
        else if (rightIndicatorIcon != null)
        {
            rightIndicatorIcon.color = iconOffColor;
        }
    }
    
    public void SetHandbrake(bool isEngaged)
    {
        if (handbrakeIcon != null)
            handbrakeIcon.color = isEngaged ? warningOnColor : iconOffColor;
    }
    
    public void SetHeadlight(bool isOn)
    {
        if (headlightIcon != null)
            headlightIcon.color = isOn ? headlightOnColor : iconOffColor;
    }
}