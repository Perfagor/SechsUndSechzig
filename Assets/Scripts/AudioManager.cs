using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Источники звука")]
    public AudioSource sfxSource;
    public AudioSource ambientSource;

    [Header("Звуковые клипы (SFX)")]
    [Range(0f, 1f)] public float hoverVolume = 0.25f;
    [Range(0f, 1f)] public float slapVolume = 0.3f;
    [Range(0f, 1f)] public float metalVolume = 0.4f;
    [Range(0f, 1f)] public float pickVolume = 0.6f;
    public AudioClip cardHoverClip;
    public AudioClip cardSlapClip;
    public AudioClip metalDropClip;
    public AudioClip artifactPickClip;

    private float lastHoverTime = 0f;
    private float lastMetalTime = 0f;

    void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }

    public void PlayCardHover()
    {
        if (Time.time - lastHoverTime < 0.08f) return;
        lastHoverTime = Time.time;
        PlayWithRandomPitch(cardHoverClip, hoverVolume, 0.9f, 1.05f);
    }

    public void PlayCardSlap()
    {
        PlayWithRandomPitch(cardSlapClip, slapVolume, 0.8f, 0.95f);
    }

    public void PlayMetalDrop()
    {
        if (Time.time - lastMetalTime < 0.09f) return;
        lastMetalTime = Time.time;
        PlayWithRandomPitch(metalDropClip, metalVolume, 0.75f, 1.05f);
    }

    public void PlayArtifactPick()
    {
        PlayWithRandomPitch(artifactPickClip, pickVolume, 0.85f, 0.98f);
    }

    private void PlayWithRandomPitch(AudioClip clip, float volume, float minPitch, float maxPitch)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip, volume);
    }
}
