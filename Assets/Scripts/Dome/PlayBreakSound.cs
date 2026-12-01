using UnityEngine;
using System.Collections.Generic;
public class PlayBreakSound : MonoBehaviour
{
    [SerializeField] private List<AudioClip> breakSounds;
    private AudioSource audioSource;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        audioSource.PlayOneShot(breakSounds[Random.Range(0, breakSounds.Count)]);
    }
}
