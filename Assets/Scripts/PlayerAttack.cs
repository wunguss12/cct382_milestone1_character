using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

/// <summary>
/// Milestone 2 - the hero mechanic: an energy-costed melee strike.
///
/// Add this to the Player alongside PlayerMovementInput. It is completely
/// separate from the movement script: it reads its own "Attack" action,
/// finds targets with Physics.OverlapSphere on a LayerMask, and announces
/// what happened through GameEventSOs. It never plays a sound or touches
/// the UI itself - listeners do that (see GameEventAudio and FloatBarUI).
/// </summary>
public class PlayerAttack : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private AttackConfigSO config;
    [SerializeField] private FloatVariableSO currentEnergy;
    [SerializeField] private FloatVariableSO maxEnergy;
    [Tooltip("Written every frame as 0-1 (1 = ready) so the HUD can show a cooldown meter.")]
    [SerializeField] private FloatVariableSO cooldownProgress;

    [Header("Input Actions")]
    [SerializeField] private InputActionAsset inputActions;
    [SerializeField] private string actionMapName = "Player";
    [SerializeField] private string attackActionName = "Attack";

    [Header("Hitbox")]
    [Tooltip("Where the hitbox is measured from. Use CameraTarget. Falls back to the main camera.")]
    [SerializeField] private Transform attackOrigin;

    [Header("Events (decoupled messaging)")]
    [SerializeField] private GameEventSO onAttackPerformed;
    [SerializeField] private GameEventSO onAttackHit;
    [SerializeField] private GameEventSO onAttackDenied;

    [Header("Inspector Reactions")]
    [Tooltip("Fires once per strike that hits at least one target, e.g. wire CameraEffects.Recoil here.")]
    public UnityEvent onHit;

    [Header("Animation")]
    [Tooltip("Leave empty to use the Animator on this object.")]
    [SerializeField] private Animator animator;
    [Tooltip("Exact names of the punch states in the Animator window (case-sensitive).")]
    [SerializeField] private string[] attackStateNames = { "Punch1", "Punch2" };
    [Tooltip("Seconds to blend into the punch.")]
    [SerializeField] private float crossFadeTime = 0.05f;
    [Tooltip("Off = alternate Punch 1, Punch 2, ... On = pick randomly each time.")]
    [SerializeField] private bool randomAttack = false;
    [SerializeField] private bool logAnimation = true;

    [Header("Debug")]
    [SerializeField] private float gizmoFlashTime = 0.2f;

    private InputAction attackAction;
    private readonly Collider[] hitBuffer = new Collider[16];
    private float nextAttackTime;
    private float lastStrikeTime = -999f;

    private int nextAttackIndex;

    private Vector3 HitCenter
    {
        get
        {
            Transform origin = attackOrigin != null ? attackOrigin : transform;
            return origin.position + origin.forward * config.hitDistance;
        }
    }

    private void Awake()
    {
        if (attackOrigin == null)
            attackOrigin = Camera.main != null ? Camera.main.transform : transform;

        if (animator == null)
            animator = GetComponent<Animator>();

        if (animator == null)
            Debug.LogWarning("No Animator found, so punches will not be animated.", this);

        if (config == null || inputActions == null)
        {
            Debug.LogError("Assign the Attack Config and the Input Actions asset.", this);
            enabled = false;
            return;
        }

        var map = inputActions.FindActionMap(actionMapName, throwIfNotFound: false);
        attackAction = map?.FindAction(attackActionName, false);

        if (attackAction == null)
        {
            Debug.LogError("Add an 'Attack' action to the Player action map.", this);
            enabled = false;
        }
    }

    private void OnEnable() => attackAction?.Enable();

    private void OnDisable() => attackAction?.Disable();

    private void Update()
    {
        if (attackAction.WasPressedThisFrame())
            TryAttack();

        // Regenerate energy.
        if (currentEnergy != null && maxEnergy != null)
        {
            currentEnergy.value = Mathf.Min(
                currentEnergy.value + config.energyRegenPerSecond * Time.deltaTime,
                maxEnergy.value
            );
        }

        // Publish cooldown progress for the HUD.
        if (cooldownProgress != null)
        {
            cooldownProgress.value = config.cooldown > 0f
                ? Mathf.Clamp01(1f - (nextAttackTime - Time.time) / config.cooldown)
                : 1f;
        }
    }

    private void TryAttack()
    {
        if (Time.time < nextAttackTime)
            return;

        if (currentEnergy != null && currentEnergy.value < config.energyCost)
        {
            onAttackDenied?.Raise();
            return;
        }

        if (currentEnergy != null)
            currentEnergy.value -= config.energyCost;

        nextAttackTime = Time.time + config.cooldown;
        Strike();
    }

    private void Strike()
    {
        onAttackPerformed?.Raise();
        PlayAttackAnimation();

        // Optional delay so the hit lands when the fist does (set on the config).
        if (config.hitDelay > 0f)
            StartCoroutine(DelayedHit(config.hitDelay));
        else
            ResolveHit();
    }

    private IEnumerator DelayedHit(float delay)
    {
        yield return new WaitForSeconds(delay);
        ResolveHit();
    }

    private void PlayAttackAnimation()
    {
        if (animator == null || attackStateNames == null || attackStateNames.Length == 0)
            return;

        int index;

        if (randomAttack)
        {
            index = Random.Range(0, attackStateNames.Length);
        }
        else
        {
            index = nextAttackIndex % attackStateNames.Length;
            nextAttackIndex = (index + 1) % attackStateNames.Length;
        }

        string stateName = attackStateNames[index];

        int layer = FindLayerWithState(stateName);

        if (layer < 0)
        {
            string controllerName = animator.runtimeAnimatorController != null
                ? animator.runtimeAnimatorController.name
                : "(none)";

            Debug.LogWarning(
                $"[PlayerAttack] No state named '{stateName}' in Animator Controller " +
                $"'{controllerName}' on '{animator.gameObject.name}'. Check the state's name in " +
                "the Animator window (case-sensitive, no extra spaces) or edit Attack State Names.", this);

            layer = 0;
        }

        if (logAnimation)
            Debug.Log($"[PlayerAttack] Playing animation state '{stateName}' on layer {layer}", this);

        // Jumps straight to the state - no trigger or transition conditions needed.
        animator.CrossFadeInFixedTime(stateName, crossFadeTime, layer);
    }

    // Searches every Animator layer, so the state is found wherever you put it.
    private int FindLayerWithState(string stateName)
    {
        int shortHash = Animator.StringToHash(stateName);

        for (int i = 0; i < animator.layerCount; i++)
        {
            int fullHash = Animator.StringToHash(animator.GetLayerName(i) + "." + stateName);

            if (animator.HasState(i, shortHash) || animator.HasState(i, fullHash))
                return i;
        }

        return -1;
    }

    private void ResolveHit()
    {
        lastStrikeTime = Time.time;

        int count = Physics.OverlapSphereNonAlloc(
            HitCenter, config.hitRadius, hitBuffer,
            config.targetMask, QueryTriggerInteraction.Ignore
        );

        for (int i = 0; i < count; i++)
        {
            Collider target = hitBuffer[i];
            Debug.Log($"[PlayerAttack] Hit: {target.name}", target);

            IDamageable damageable = target.GetComponentInParent<IDamageable>();

            if (damageable != null)
                damageable.TakeHit(config.damage);
        }

        if (count > 0)
        {
            onAttackHit?.Raise();
            onHit?.Invoke();
        }
    }

    // Visualises the hitbox in the Scene view (and in the Game view when
    // the Gizmos button is on). Yellow = idle, red = just struck.
    private void OnDrawGizmos()
    {
        if (config == null)
            return;

        Transform origin = attackOrigin != null ? attackOrigin : transform;
        Vector3 center = origin.position + origin.forward * config.hitDistance;

        bool justStruck = Application.isPlaying
                          && Time.time - lastStrikeTime < gizmoFlashTime;

        Gizmos.color = justStruck
            ? new Color(1f, 0.15f, 0.15f, 1f)
            : new Color(1f, 0.9f, 0.1f, 0.6f);

        Gizmos.DrawWireSphere(center, config.hitRadius);
        Gizmos.DrawLine(origin.position, center);
    }
}
