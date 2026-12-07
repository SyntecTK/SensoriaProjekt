using UnityEngine;

public class DestroyAfterTime : MonoBehaviour
{
    [SerializeField] private float destroyTime = 2f;
    [SerializeField] private float randomRange = 4f;
    private float timer = 0f;

    private void Start()
    {
        destroyTime += Random.Range(-randomRange, randomRange);
    }

    private void Update()
    {
        timer += Time.deltaTime;
        if (timer >= destroyTime)
        {
            Destroy(gameObject);
        }
    }
}
