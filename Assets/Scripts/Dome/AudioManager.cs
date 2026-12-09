using System.Collections;
using UnityEngine;
using UnityEngine.Audio;

public class AudioManager : MonoBehaviour
{
    private const string SfxVolumeParam = "SFXVolume";
    private const float MutedVolume = -80f;

    [SerializeField] private AudioMixer gameMixer;
    [SerializeField] private AudioSource sirenSource;
    [SerializeField, Min(0f)] private float sirenFadeInDuration = 2f;

    private Coroutine sirenFadeRoutine;

    private void OnEnable()
    {
        EventManager.OnIntroEnded += StartBGM;
        EventManager.OnRoundStarted += UnmuteSFX;
        EventManager.OnGameEnd += MuteSFX;
        EventManager.OnGameEnd += StopSiren;
        EventManager.OnSirenStart += FadeInSiren;
    }

    private void OnDisable()
    {
        EventManager.OnIntroEnded -= StartBGM;
        EventManager.OnRoundStarted -= UnmuteSFX;
        EventManager.OnGameEnd -= MuteSFX;
        EventManager.OnGameEnd -= StopSiren;
        EventManager.OnSirenStart -= FadeInSiren;

        StopSiren();
    }

    private void OnDestroy()
    {
        // Mixer-Werte bleiben über Szenenwechsel erhalten, daher beim Verlassen zurücksetzen
        UnmuteSFX();
    }

    private void StartBGM()
    {
        AudioSource audioSource = GetComponent<AudioSource>();
        if (audioSource != null)
        {
            audioSource.Play();
        }
    }

    private void FadeInSiren()
    {
        if (sirenSource == null)
        {
            Debug.LogWarning("Siren AudioSource is not assigned.", this);
            return;
        }

        if (sirenFadeRoutine != null)
        {
            StopCoroutine(sirenFadeRoutine);
        }

        sirenFadeRoutine = StartCoroutine(FadeInSirenRoutine());
    }

    private IEnumerator FadeInSirenRoutine()
    {
        float targetVolume = sirenSource.volume;
        sirenSource.volume = 0f;
        sirenSource.Play();

        if (sirenFadeInDuration <= 0f)
        {
            sirenSource.volume = targetVolume;
            yield break;
        }

        float elapsedTime = 0f;
        while (elapsedTime < sirenFadeInDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            sirenSource.volume = Mathf.Lerp(0f, targetVolume, elapsedTime / sirenFadeInDuration);
            yield return null;
        }

        sirenSource.volume = targetVolume;
        sirenFadeRoutine = null;
    }

    private void StopSiren()
    {
        if (sirenFadeRoutine != null)
        {
            StopCoroutine(sirenFadeRoutine);
            sirenFadeRoutine = null;
        }

        if (sirenSource != null)
        {
            sirenSource.Stop();
        }
    }

    private void MuteSFX()
    {
        if (gameMixer != null)
        {
            gameMixer.SetFloat(SfxVolumeParam, MutedVolume);
        }
    }

    private void UnmuteSFX()
    {
        if (gameMixer != null)
        {
            gameMixer.ClearFloat(SfxVolumeParam);
        }
    }
}
