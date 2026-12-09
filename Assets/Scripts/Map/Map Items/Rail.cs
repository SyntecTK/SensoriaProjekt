using UnityEngine;

public class Rail : MonoBehaviour
{
    [Header("Runtime Variables")]
    public Vector3 RailDirection;

    [SerializeField] private bool railFlipped;

    [Header("Settings")]
    [SerializeField] private bool recalculateRailDirectionOnStart, isOneDirectional;
    [SerializeField] private float boostMultiplier = 1f;

    private void Awake()
    {
        if (recalculateRailDirectionOnStart) RailDirection = this.transform.forward;
    }

    public Vector3 GetRailDirection(Vector3 position = default)
    {        
        return RailDirection;
    }


    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            var playerTransform = other.transform;

            if (!isOneDirectional && playerTransform != null)
            {
                railFlipped =  playerTransform.InverseTransformDirection(RailDirection).z < 0f;
            }
            else
            {
                railFlipped = false;
            }

            var newRailGrind = other.gameObject.GetComponentInChildren<SimpleRailGrind>();
            if (newRailGrind != null) { newRailGrind.UpdateRail(true, railFlipped ? -RailDirection : RailDirection, boostMultiplier); }
        }
    }

    private void OnTriggerExit(Collider other) 
    {
        if (other.CompareTag("Player"))
        {
            var newRailGrind = other.gameObject.GetComponentInChildren<SimpleRailGrind>();
            if (newRailGrind != null) { newRailGrind.UpdateRail(false, railFlipped ? -RailDirection : RailDirection); }
        }
    }
}
