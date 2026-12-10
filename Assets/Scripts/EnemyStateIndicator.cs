using TMPro;
using UnityEngine;

/// <summary>
/// Task 2 (telegraphing) - shows the player what the enemy is thinking.
///
///   Patrol       green cone, no icon
///   Alert        yellow cone, floating "?"
///   Investigate  orange cone, floating "?"
///   Chase        red cone, floating "!"
///   Attack       red cone, floating "!!"
///
/// It listens to EnemyAI.StateChanged, so the AI script never needs to
/// know anything about lights, text or colours.
/// </summary>
public class EnemyStateIndicator : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private EnemyAI enemy;
    [SerializeField] private VisionSensor sensor;
    [Tooltip("Optional Spot Light that visibly lights the vision cone.")]
    [SerializeField] private Light visionLight;
    [Tooltip("Optional 3D TextMeshPro object floating above the head.")]
    [SerializeField] private TMP_Text icon;

    [Header("Colours")]
    [SerializeField] private Color patrolColor = new Color(0.3f, 1f, 0.3f);
    [SerializeField] private Color alertColor = new Color(1f, 0.9f, 0.2f);
    [SerializeField] private Color investigateColor = new Color(1f, 0.55f, 0.1f);
    [SerializeField] private Color chaseColor = new Color(1f, 0.15f, 0.15f);
    [SerializeField] private Color defeatedColor = Color.gray;

    private Transform cameraTransform;

    private void Awake()
    {
        if (enemy == null)
            enemy = GetComponentInParent<EnemyAI>();

        if (sensor == null)
            sensor = GetComponentInParent<VisionSensor>();

        // Make the light match the real vision cone.
        if (visionLight != null && sensor != null)
        {
            visionLight.type = LightType.Spot;
            visionLight.spotAngle = sensor.ViewAngle;
            visionLight.range = sensor.ViewDistance;
        }
    }

    private void OnEnable()
    {
        if (enemy != null)
            enemy.StateChanged += Apply;
    }

    private void OnDisable()
    {
        if (enemy != null)
            enemy.StateChanged -= Apply;
    }

    private void Apply(EnemyAI.State state)
    {
        Color color;
        string symbol;

        switch (state)
        {
            case EnemyAI.State.Alert:       color = alertColor;       symbol = "?";  break;
            case EnemyAI.State.Investigate: color = investigateColor; symbol = "?";  break;
            case EnemyAI.State.Chase:       color = chaseColor;       symbol = "!";  break;
            case EnemyAI.State.Attack:      color = chaseColor;       symbol = "!!"; break;
            case EnemyAI.State.Defeated:    color = defeatedColor;    symbol = "";   break;
            default:                        color = patrolColor;      symbol = "";   break;
        }

        if (sensor != null)
            sensor.GizmoColor = color;

        if (visionLight != null)
        {
            visionLight.color = color;
            visionLight.enabled = state != EnemyAI.State.Defeated;
        }

        if (icon != null)
        {
            icon.text = symbol;
            icon.color = color;
        }
    }

    // Keep the icon facing the camera.
    private void LateUpdate()
    {
        if (icon == null)
            return;

        if (cameraTransform == null && Camera.main != null)
            cameraTransform = Camera.main.transform;

        if (cameraTransform != null)
            icon.transform.rotation = cameraTransform.rotation;
    }
}
