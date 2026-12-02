using UnityEngine;

public class TrackZone : MonoBehaviour
{
    public enum ZoneType { FinishLine, Checkpoint, OutOfBounds }
    [SerializeField] private ZoneType zoneType;
private void OnTriggerEnter(Collider other)
{
    Debug.Log($"Something entered {gameObject.name}: {other.name}");

    if (other.GetComponentInParent<CarThrust>() != null)
    {
        Debug.Log($"Car entered {zoneType}!");
        if (zoneType == ZoneType.Checkpoint)
            GameManager.Instance.ReachCheckpoint();
        else if (zoneType == ZoneType.FinishLine)
            GameManager.Instance.CompleteRace();
        else if (zoneType == ZoneType.OutOfBounds)
            GameManager.Instance.RespawnAtStart();
    }
}
}