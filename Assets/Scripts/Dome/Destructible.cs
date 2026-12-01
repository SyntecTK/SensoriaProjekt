using UnityEngine;

public class Destructible : MonoBehaviour
{
    [SerializeField] private GameObject shards;


    private void Destruct()
    {
        if (shards != null)
        {
            Instantiate(shards, transform.position, transform.rotation);
            GameManager.Instance.IncreaseMayhemScore(5);
            EventManager.MayhemScoreChanged();
        }
        Destroy(gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player") || collision.gameObject.CompareTag("Ground"))
        {
            Destruct();
        }
    }
}
