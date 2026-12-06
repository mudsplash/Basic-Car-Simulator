using UnityEngine;

public class TrainingZone : MonoBehaviour
{
    public enum ZoneType { Checkpoint, ParkingBay }

    [SerializeField] private ZoneType zoneType;
    [SerializeField] private TrainingManager trainingManager;

    private void OnTriggerEnter(Collider other)
    {
        // Colliders are on child meshes, so checking the parent for CarController
        if (other.GetComponentInParent<CarController>() == null) return;

        if (zoneType == ZoneType.Checkpoint)
        {
            trainingManager.OnCheckpointReached();
            gameObject.SetActive(false);
        }
        else if (zoneType == ZoneType.ParkingBay)
        {
            trainingManager.SetInsideParkingBay(true);
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.GetComponentInParent<CarController>() == null) return;

        if (zoneType == ZoneType.ParkingBay)
            trainingManager.SetInsideParkingBay(false);
    }
}