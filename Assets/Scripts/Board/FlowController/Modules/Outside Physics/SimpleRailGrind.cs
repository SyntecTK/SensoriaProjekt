using UnityEngine;

public class SimpleRailGrind : MonoBehaviour, IReferenceRigidbody, ISimulateable
{
    public Rigidbody PhysicsRigidbody { get; set; }

    [Header("Runtime Variables")]
    public bool IsGrinding;
    [SerializeField] private Vector3 railDirection;
    [SerializeField] private float boostMultiplier = 1f;

    [SerializeField] private float grindBoostForce = 0f;

    public void UpdateRail(bool isOnRail, Vector3 newRailDirection = default, float boostMultiplier = 1f)
    {
        IsGrinding = isOnRail;
        this.boostMultiplier = boostMultiplier;
        railDirection = newRailDirection;
    }

    public void Simulate(float deltaTime)
    {
        if (IsGrinding)
        {
            PhysicsRigidbody.AddForce(railDirection.normalized * grindBoostForce * boostMultiplier, ForceMode.Acceleration);
        }
    }
}