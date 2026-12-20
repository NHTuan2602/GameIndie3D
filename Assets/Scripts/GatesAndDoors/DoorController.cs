using UnityEngine;

// Một khung có thể có hai cánh. Tia tương tác đôi khi chạm vào ô kính của khung.
public class DoorController : MonoBehaviour
{
    private AutoDoorController[] hinges;

    public AutoDoorController ClosestHinge(Vector3 hitPoint)
    {
        if (hinges == null) hinges = GetComponentsInChildren<AutoDoorController>();
        AutoDoorController closest = null;
        float best = float.PositiveInfinity;
        foreach (var hinge in hinges)
        {
            if (hinge == null || !hinge.isActiveAndEnabled) continue;
            float distance = (hinge.transform.position - hitPoint).sqrMagnitude;
            if (distance >= best) continue;
            best = distance;
            closest = hinge;
        }
        return closest;
    }
}
