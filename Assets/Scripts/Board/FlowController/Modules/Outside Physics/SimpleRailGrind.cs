using UnityEngine;

public class SimpleRailGrind : MonoBehaviour, IReferenceRigidbody, ISimulateable
{
    public Rigidbody PhysicsRigidbody { get; set; }

    [Header("Runtime Variables")]
    public bool IsGrinding;
    [SerializeField] private Vector3 railDirection;

    [SerializeField] private float grindBoostForce = 0f;

    public void UpdateRail(bool isOnRail, Vector3 newRailDirection = default)
    {
        IsGrinding = isOnRail;
        railDirection = newRailDirection;
    }

    public void Simulate(float deltaTime)
    {
        if (IsGrinding)
        {
            PhysicsRigidbody.AddForce(railDirection.normalized * grindBoostForce, ForceMode.Acceleration);
        }
    }
}