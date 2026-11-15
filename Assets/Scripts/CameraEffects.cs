using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

// Attach to the Player. Requires Cinemachine 3.x (Unity 6 default).
[RequireComponent(typeof(CharacterController))]
public class CameraEffects : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CinemachineCamera cinemachineCamera;
    [SerializeField] private CinemachineImpulseSource recoilSource;

    [Header("Breathing / Head Bob (Perlin Noise)")]
    [SerializeField] private float maxSpeed = 6f;          // match runSpeed
    [SerializeField] private float idleAmplitude = 0.4f;   // slow breathing
    [SerializeField] private float runAmplitude = 1.8f;    // head bob
    [SerializeField] private float idleFrequency = 0.5f;
    [SerializeField] private float runFrequency = 2f;
    [SerializeField] private float blendSpeed = 5f;

    [Header("Sprint FOV")]
    [SerializeField] private float baseFov = 80f;
    [SerializeField] private float sprintFov = 90f;

    [Header("Recoil")]
    [SerializeField] private bool demoRecoilInput = false;
    [Tooltip("Strength of the Impulse Source shake. It pushes the view DOWN by default. 0 turns it off.")]
    [SerializeField] private float recoilForce = 0;

    [Header("Punch Recoil")]
    [Tooltip("How far the camera lunges forward on a hit (metres). Needs a Cinemachine Camera Offset extension.")]
    [SerializeField] private float lungeDistance = 0.25f;
    [Tooltip("Extra field of view added at the peak of a hit (degrees).")]
    [SerializeField] private float fovKick = 6f;
    [Tooltip("Total length of the punch effect in seconds (fast in, slow out).")]
    [SerializeField] private float punchDuration = 0.25f;

    private CharacterController controller;
    private CinemachineBasicMultiChannelPerlin noise;
    private CinemachineCameraOffset cameraOffset;
    private Coroutine punchRoutine;
    private float punchAmount;      // 0 = no punch, 1 = peak of the punch
    private float sprintFovBlend;   // smoothed FOV from walking/sprinting

    private void Awake()
    {
        controller = GetComponent<CharacterController>();

        if (cinemachineCamera == null)
        {
            Debug.LogError("Assign the CinemachineCamera.", this);
            enabled = false;
            return;
        }

        noise = cinemachineCamera.GetComponent<CinemachineBasicMultiChannelPerlin>();
        cameraOffset = cinemachineCamera.GetComponent<CinemachineCameraOffset>();
        sprintFovBlend = cinemachineCamera.Lens.FieldOfView;

        if (recoilSource == null)
            recoilSource = GetComponent<CinemachineImpulseSource>();

        if (cameraOffset == null)
        {
            Debug.LogWarning(
                "No Cinemachine Camera Offset extension found on the Cinemachine Camera, " +
                "so the forward lunge is disabled (the FOV kick still works).", this);
        }
    }

    private void Update()
    {
        // 0 = standing still, 1 = full sprint.
        Vector3 v = controller.velocity;
        float speedT = Mathf.Clamp01(new Vector3(v.x, 0f, v.z).magnitude / maxSpeed);

        // Frame-rate independent smoothing.
        float k = 1f - Mathf.Exp(-blendSpeed * Time.deltaTime);

        if (noise != null)
        {
            noise.AmplitudeGain = Mathf.Lerp(
                noise.AmplitudeGain, Mathf.Lerp(idleAmplitude, runAmplitude, speedT), k);

            noise.FrequencyGain = Mathf.Lerp(
                noise.FrequencyGain, Mathf.Lerp(idleFrequency, runFrequency, speedT), k);
        }

        // Sprint FOV is smoothed on its own; the punch kick is added on top
        // so the two effects don't fight each other.
        sprintFovBlend = Mathf.Lerp(sprintFovBlend, Mathf.Lerp(baseFov, sprintFov, speedT), k);

        LensSettings lens = cinemachineCamera.Lens;
        lens.FieldOfView = sprintFovBlend + fovKick * punchAmount;
        cinemachineCamera.Lens = lens;

        // Forward lunge, in the camera's own forward direction.
        if (cameraOffset != null)
            cameraOffset.Offset = new Vector3(0f, 0f, lungeDistance * punchAmount);

        // Demo trigger - call Recoil() from your weapon script instead.
        bool fired = (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
                     || (Gamepad.current != null && Gamepad.current.rightTrigger.wasPressedThisFrame);

        if (demoRecoilInput && fired)
            Recoil();
    }

    public void Recoil()
    {
        if (recoilSource != null && recoilForce > 0f)
            recoilSource.GenerateImpulseWithForce(recoilForce);

        // Restart the punch if it is still running from the last hit.
        if (punchRoutine != null)
            StopCoroutine(punchRoutine);

        punchRoutine = StartCoroutine(PunchRoutine());
    }

    // Rises quickly to 1 (first 20% of the time), then eases back to 0.
    private IEnumerator PunchRoutine()
    {
        for (float t = 0f; t < punchDuration; t += Time.deltaTime)
        {
            float x = t / punchDuration;
            punchAmount = x < 0.2f ? x / 0.2f : 1f - (x - 0.2f) / 0.8f;
            yield return null;
        }

        punchAmount = 0f;
    }
}
