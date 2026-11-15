using UnityEngine;

/// <summary>
/// Milestone 2 - plays a random clip, at a random pitch and volume, every
/// time a GameEventSO is raised. Reusable: add one per sound (swing, hit,
/// denied...) and point each at its own event.
///
/// The random pitch/volume stops repeated hits from sounding identical.
/// Note: pitch is a property of the AudioSource, so give each of these its
/// own AudioSource (Play On Awake off, Spatial Blend 0 for 2D sound).
/// </summary>
public class GameEventAudio : MonoBehaviour
{
    [Header("Trigger")]
    [SerializeField] private GameEventSO gameEvent;

    [Header("Sound")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip[] clips;

    [Header("Variation")]
    [SerializeField, Range(0.5f, 2f)] private float pitchMin = 0.9f;
    [SerializeField, Range(0.5f, 2f)] private float pitchMax = 1.1f;
    [SerializeField, Range(0f, 1f)] private float volumeMin = 0.75f;
    [SerializeField, Range(0f, 1f)] private float volumeMax = 1f;

    private int lastIndex = -1;

    private void Awake()
    {
        if (audioSource == null)
            audioSource = GetComponent<AudioSource>();
    }

    private void OnEnable()
    {
        if (gameEvent != null)
            gameEvent.RegisterListener(Play);
    }

    private void OnDisable()
    {
        if (gameEvent != null)
            gameEvent.UnregisterListener(Play);
    }

    private void Play()
    {
        if (audioSource == null || clips == null || clips.Length == 0)
            return;

        // Pick a random clip, avoiding the same one twice in a row.
        int index = Random.Range(0, clips.Length);

        if (clips.Length > 1 && index == lastIndex)
            index = (index + 1) % clips.Length;

        lastIndex = index;

        audioSource.pitch = Random.Range(pitchMin, pitchMax);
        audioSource.PlayOneShot(clips[index], Random.Range(volumeMin, volumeMax));
    }
}
