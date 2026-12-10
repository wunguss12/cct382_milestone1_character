using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Milestone 2 (Lab 7 feedback) - a hittable target.
///
/// When hit, a coroutine smoothly animates the Shader Graph's exposed
/// _FlashAmount float from 1 back to 0. When health runs out it dissolves
/// (_DissolveAmount 0 -> 1), waits, then comes back so the dummy can be
/// reused for testing. Both shader properties are optional.
///
/// Give each dummy ONE collider, on the "Target" layer.
/// </summary>
public class TargetDummy : MonoBehaviour, IDamageable
{
    [Header("Stats")]
    [SerializeField] private float maxHealth = 100f;
    [SerializeField] private float respawnDelay = 2f;
    [Tooltip("On = training dummy that comes back. Off = enemy that stays defeated.")]
    [SerializeField] private bool respawnAfterDefeat = true;

    [Header("Renderer")]
    [Tooltip("Leave empty to use the first Renderer on this object or its children.")]
    [SerializeField] private Renderer targetRenderer;

    [Header("Hit Flash")]
    [SerializeField] private string flashProperty = "_FlashAmount";
    [SerializeField] private float flashDuration = 0.15f;

    [Header("Dissolve (optional)")]
    [SerializeField] private string dissolveProperty = "_DissolveAmount";
    [SerializeField] private float dissolveDuration = 0.6f;

    [Header("Inspector Reactions")]
    public UnityEvent onHit;
    public UnityEvent onDefeated;

    private float currentHealth;
    private bool isDefeated;
    private Material material;
    private int flashId;
    private int dissolveId;
    private Coroutine flashRoutine;

    private void Awake()
    {
        currentHealth = maxHealth;

        if (targetRenderer == null)
            targetRenderer = GetComponentInChildren<Renderer>();

        // .material creates a per-object copy, so each dummy flashes alone.
        material = targetRenderer.material;

        flashId = Shader.PropertyToID(flashProperty);
        dissolveId = Shader.PropertyToID(dissolveProperty);

        if (!material.HasProperty(flashId))
        {
            Debug.LogWarning(
                $"{name}: material has no '{flashProperty}' property. " +
                "Assign the Hit Flash material and check the Shader Graph's Reference name.", this);
        }
    }

    private void OnDestroy()
    {
        if (material != null)
            Destroy(material);
    }

    public void TakeHit(float damage)
    {
        if (isDefeated)
            return;

        currentHealth = Mathf.Max(currentHealth - damage, 0f);
        Debug.Log($"[TargetDummy] {name} health: {currentHealth}/{maxHealth}", this);

        onHit?.Invoke();

        // Restart the flash if it is still running from the last hit.
        if (flashRoutine != null)
            StopCoroutine(flashRoutine);

        flashRoutine = StartCoroutine(Fade(flashId, 1f, 0f, flashDuration));

        if (currentHealth <= 0f)
            StartCoroutine(DefeatRoutine());
    }

    private IEnumerator DefeatRoutine()
    {
        isDefeated = true;
        onDefeated?.Invoke();

        yield return Fade(dissolveId, 0f, 1f, dissolveDuration);

        if (!respawnAfterDefeat)
        {
            gameObject.SetActive(false);
            yield break;
        }

        yield return new WaitForSeconds(respawnDelay);

        currentHealth = maxHealth;
        yield return Fade(dissolveId, 1f, 0f, dissolveDuration);

        isDefeated = false;
    }

    // Smoothly moves a shader float from one value to another.
    private IEnumerator Fade(int propertyId, float from, float to, float duration)
    {
        if (!material.HasProperty(propertyId))
            yield break;

        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            material.SetFloat(propertyId, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }

        material.SetFloat(propertyId, to);
    }
}
