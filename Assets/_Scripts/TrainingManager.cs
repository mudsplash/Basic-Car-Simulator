using System.Collections;
using UnityEngine;
using TMPro;

public class TrainingManager : MonoBehaviour
{
    private enum Step
    {
        StartEngine,
        CheckIndicators,
        GearAndHandbrake,
        DriveCheckpoints,
        ParkVehicle,
        Completed
    }

    [Header("References")]
    [SerializeField] private CarController car;
    [SerializeField] private int totalCheckpoints = 3;

    [Header("UI")]
    [SerializeField] private TMP_Text instructionText;
    [SerializeField] private TMP_Text warningText;
    [SerializeField] private TMP_Text[] checklistItems; // Assign 5 texts in order

    private readonly string[] stepLabels =
    {
        "Start Engine [I]",
        "Test Turn Indicators [C]/[V] and Headlights [L].",
        "Shift to Gear 1 [E] & Release Handbrake [Space]",
        "Drive & Steer Through Checkpoints",
        "Park in the Yellow Zone, Shift to N & Engage Handbrake",
        "Training Complete! \n Total Collisions:"
    };

    private Step currentStep = Step.StartEngine;
    private bool testedLeft;
    private bool testedRight;
    private bool testedHeadlights;
    private int checkpointsCleared;
    private bool isInsideParkingBay;
    private int collisionCount;

    private Coroutine warningRoutine;
    private Coroutine parkingWaitRoutine;

    private void OnEnable()
    {
        car.OnStateChanged += EvaluateCurrentStep;
        car.OnCarCollision += HandleCollision;
    }

    private void OnDisable()
    {
        car.OnStateChanged -= EvaluateCurrentStep;
        car.OnCarCollision -= HandleCollision;
    }

    private void Start()
    {
        if (warningText != null) warningText.gameObject.SetActive(false);
        RefreshUI();
    }

    private void EvaluateCurrentStep()
    {
        switch (currentStep)
        {
            case Step.StartEngine:
                if (car.IsEngineOn) AdvanceStep();
                break;

            case Step.CheckIndicators:
                if (car.LeftIndicatorOn) testedLeft = true;
                if (car.RightIndicatorOn) testedRight = true;
                if (car.IsHeadlightOn) testedHeadlights = true;
                if (testedLeft && testedRight && testedHeadlights) AdvanceStep();
                break;

            case Step.GearAndHandbrake:
                if (car.CurrentGear == "1" && !car.IsHandbrakeOn) AdvanceStep();
                break;

            case Step.ParkVehicle:
                if (isInsideParkingBay && car.CurrentGear == "N" && car.IsHandbrakeOn)
                {
                    if (car.CurrentSpeedKmh < 2f)
                        AdvanceStep();
                    else if (parkingWaitRoutine == null)
                        parkingWaitRoutine = StartCoroutine(WaitForCarToStop());
                }
                break;
        }
    }

    public void OnCheckpointReached()
    {
        if (currentStep != Step.DriveCheckpoints) return;

        checkpointsCleared++;
        RefreshUI();

        if (checkpointsCleared >= totalCheckpoints)
            AdvanceStep();
    }

    public void SetInsideParkingBay(bool inside)
    {
        isInsideParkingBay = inside;
        if (currentStep == Step.ParkVehicle)
            EvaluateCurrentStep();
    }

    private IEnumerator WaitForCarToStop()
    {
        // Wait until car comes to a full stop inside the bay instead of polling in Update
        while (isInsideParkingBay && car.IsHandbrakeOn && car.CurrentGear == "N")
        {
            if (car.CurrentSpeedKmh < 2f)
            {
                AdvanceStep();
                break;
            }
            yield return new WaitForSeconds(0.2f);
        }
        parkingWaitRoutine = null;
    }

    private void AdvanceStep()
    {
        currentStep++;
        RefreshUI();
        // Immediately check if the next step's condition is already met
        EvaluateCurrentStep();
    }

    private void RefreshUI()
    {
        if (instructionText != null)
        {
            instructionText.text = currentStep switch
            {
                Step.StartEngine => stepLabels[0],
                Step.CheckIndicators => stepLabels[1],
                Step.GearAndHandbrake => stepLabels[2],
                Step.DriveCheckpoints => $"{stepLabels[3]} ({checkpointsCleared}/{totalCheckpoints}).",
                Step.ParkVehicle => stepLabels[4],
                Step.Completed => $" {stepLabels[5]} {collisionCount}",
                _ => ""
            };
        }

        for (int i = 0; i < checklistItems.Length; i++)
        {
            if (checklistItems[i] == null || i >= stepLabels.Length) continue;

            if (i < (int)currentStep)
            {
                checklistItems[i].text = "* " + stepLabels[i];
                checklistItems[i].color = Color.green;
            }
            else if (i == (int)currentStep)
            {
                checklistItems[i].text = "> " + stepLabels[i];
                checklistItems[i].color = Color.yellow;
            }
            else
            {
                checklistItems[i].text = "-- " + stepLabels[i];
                checklistItems[i].color = Color.gray;
            }
        }
    }

    private void HandleCollision(Collision collision)
    {
        if (currentStep == Step.Completed) return;

        collisionCount++;
        if (warningRoutine != null) StopCoroutine(warningRoutine);
        warningRoutine = StartCoroutine(ShowWarning("Collision Detected! Drive carefully."));
    }

    private IEnumerator ShowWarning(string message)
    {
        if (warningText == null) yield break;

        warningText.text = message;
        warningText.gameObject.SetActive(true);
        yield return new WaitForSeconds(3f);
        warningText.gameObject.SetActive(false);
    }
}