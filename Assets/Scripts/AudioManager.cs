using UnityEngine;

public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance;

    [Header("Источники звука")]
    public AudioSource sfxSource;
    public AudioSource ambientSource;

    [Header("Звуковые клипы (SFX)")]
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
        // Защита от дребезга: не чаще чем раз в 0.08 сек, тихий шелест (0.2)
        if (Time.time - lastHoverTime < 0.08f) return;
        lastHoverTime = Time.time;

        PlayWithRandomPitch(cardHoverClip, 0.2f, 0.9f, 1.05f);
    }

    public void PlayCardSlap()
    {
        // Слегка занижаем pitch (0.8 - 0.95), чтобы удар карты о дерево был глухим и плотным
        PlayWithRandomPitch(cardSlapClip, 0.55f, 0.8f, 0.95f);
    }

    public void PlayMetalDrop()
    {
        // Не даем звукам металла наслаиваться чаще чем раз в 0.09 сек, снижаем громкость до 0.35
        if (Time.time - lastMetalTime < 0.09f) return;
        lastMetalTime = Time.time;

        PlayWithRandomPitch(metalDropClip, 0.35f, 0.75f, 1.05f);
    }

    public void PlayArtifactPick()
    {
        PlayWithRandomPitch(artifactPickClip, 0.55f, 0.85f, 0.98f);
    }

    private void PlayWithRandomPitch(AudioClip clip, float volume, float minPitch, float maxPitch)
    {
        if (clip == null || sfxSource == null) return;

        sfxSource.pitch = Random.Range(minPitch, maxPitch);
        sfxSource.PlayOneShot(clip, volume);
    }
}
