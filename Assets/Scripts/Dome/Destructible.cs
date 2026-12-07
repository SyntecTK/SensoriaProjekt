using System.Collections;
using UnityEngine;

public class Destructible : MonoBehaviour
{
    [SerializeField] private GameObject shards;
    [SerializeField] private GameObject shardsInstance;
    [SerializeField] private ParticleSystem splashParticles;

    [SerializeField] private float shardsLifetime = 3.5f;
    private float shardsTimer = 0f;
    private bool shardsActive = false;

    private void Destruct()
    {
        var parentShelf = transform.parent?.GetComponent<ShelfBehaviour>();
        if (parentShelf != null)
        {
            parentShelf.RemoveDestructible(this);
        }

        if (shards != null)
        {
            shardsInstance = GameObject.Instantiate(shards, transform.position, transform.rotation);
            
            if (splashParticles != null)
            {
                ParticleSystem splashInstance = GameObject.Instantiate(splashParticles, transform.position, transform.rotation);
                splashInstance.Play();
            }
            
            if (shardsInstance != null)
            {
                int shardCount = shardsInstance.transform.childCount;
                float mass = GetComponent<Rigidbody>()?.mass ?? 1f;

                float shardMass = shardCount > 0 ? Mathf.Max(0.01f, mass / shardCount) : 1f;

                for (int i = 0; i < shardCount; i++)
                {
                    Transform shardTransform = shardsInstance.transform.GetChild(i);
                    Rigidbody shardRigidbody = shardTransform.GetComponent<Rigidbody>();
                    if (shardRigidbody != null)
                    {
                        shardRigidbody.mass = shardMass;
                    }
                }

                shardsActive = true;
            }

            GameManager.Instance.IncreaseMayhemScore(5);
            EventManager.MayhemScoreChanged();
        }
        GetComponent<Collider>().enabled = false;
        GetComponent<Renderer>().enabled = false;
    }

    private void Update()
    {
        if (shardsActive)
        {
            shardsTimer += Time.deltaTime;
            if (shardsTimer >= shardsLifetime)
            {
                if (shardsInstance != null)
                {
                    Destroy(shardsInstance);
                }

                shardsActive = false;
                Destroy(gameObject);
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Player") || collision.gameObject.CompareTag("Ground"))
        {
            Destruct();
        }
    }
}
