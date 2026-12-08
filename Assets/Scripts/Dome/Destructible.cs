using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class Destructible : MonoBehaviour
{
    public bool IsBoosted = false;

    [SerializeField] private GameObject shards;
    [SerializeField] private GameObject shardsInstance;
    [SerializeField] private List<ParticleSystem> splashParticlesList = new List<ParticleSystem>();
    [SerializeField] private ParticleSystem splashParticles;
    private ParticleSystem splashInstance;

    [SerializeField] private float shardsLifetime = 3.5f;
    private float shardsTimer = 0f;
    private bool shardsActive = false;

    [SerializeField] private List<AudioClip> audioClips = new List<AudioClip>();
    private AudioSource audioSource;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();

        if (splashParticles == null && splashParticlesList.Count > 0)
        {
            int randomIndex = Random.Range(0, splashParticlesList.Count);
            splashParticles = splashParticlesList[randomIndex];
        }
    }

    private void Destruct()
    {
        if (audioClips.Count > 0 && audioSource != null)
        {
            audioSource.clip = audioClips[Random.Range(0, audioClips.Count -1)];
            audioSource.Play();
        }
            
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
                splashInstance = GameObject.Instantiate(splashParticles, transform.position, transform.rotation, transform);
                splashInstance.Play();
                
                Color particleColor = GetParticleColor(splashParticles);
                EventManager.SplashCreated(particleColor);
            }
            
            Vector3 currentImpulse = GetComponent<Rigidbody>()?.linearVelocity ?? Vector3.zero;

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
                        shardRigidbody.AddForce(currentImpulse, ForceMode.VelocityChange);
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
                shardsActive = false;

                //if (splashInstance != null)
                //{
                //    splashInstance.Stop();
                //    splashInstance.Clear();
                //    Destroy(splashInstance.gameObject);
                //}
                Destroy(gameObject);
            }
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (IsBoosted || collision.gameObject.CompareTag("Player") || collision.gameObject.CompareTag("Ground"))
        {
            if(shardsActive)return;
            Destruct();
        }
    }

    private Color GetParticleColor(ParticleSystem particleSystem)
    {
        ParticleSystem.MainModule mainModule = particleSystem.main;
        
        //Debug.Log($"Particle Color Mode: {mainModule.startColor.mode}");
        
        if (mainModule.startColor.mode == ParticleSystemGradientMode.Color)
        {
            Color color = mainModule.startColor.color;
            Debug.Log($"Got Color mode: {color}");
            return color;
        }
        
        if (mainModule.startColor.mode == ParticleSystemGradientMode.Gradient)
        {
            Gradient gradient = mainModule.startColor.gradient;
            Color color = gradient.Evaluate(0.7f);
            Debug.Log($"Got Gradient mode at 0.7: {color}");
            return color;
        }
        
        if (mainModule.startColor.mode == ParticleSystemGradientMode.TwoColors)
        {
            Color maxColor = mainModule.startColor.colorMax;
            Debug.Log($"Got TwoColors mode, max color: {maxColor}");
            return maxColor;
        }
        
        Debug.LogWarning("No color mode matched, returning white");
        return Color.white;
    }
}
