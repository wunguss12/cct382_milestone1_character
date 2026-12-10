using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Task 4 (post-processing comparison) - a testing aid. Press a number key
/// in Play mode to switch an effect on or off, so you can compare the look
/// and feel and take before/after screenshots.
///
///   1 = Bloom      2 = Color Adjustments      3 = Vignette      0 = whole Volume
///
/// The Volume's profile must already contain those overrides. Ambient
/// Occlusion is a Renderer Feature in URP, not a Volume override, so
/// toggle it on the Renderer asset instead.
/// Remove this script before your final build if you do not want the keys.
/// </summary>
public class PostProcessToggler : MonoBehaviour
{
    [SerializeField] private Volume volume;

    private void Update()
    {
        Keyboard keyboard = Keyboard.current;

        if (volume == null || keyboard == null)
            return;

        if (keyboard.digit1Key.wasPressedThisFrame) Toggle<Bloom>();
        if (keyboard.digit2Key.wasPressedThisFrame) Toggle<ColorAdjustments>();
        if (keyboard.digit3Key.wasPressedThisFrame) Toggle<Vignette>();

        if (keyboard.digit0Key.wasPressedThisFrame)
        {
            volume.enabled = !volume.enabled;
            Debug.Log($"[PostProcess] Volume {(volume.enabled ? "ON" : "OFF")}");
        }
    }

    private void Toggle<T>() where T : VolumeComponent
    {
        if (volume.profile.TryGet(out T effect))
        {
            effect.active = !effect.active;
            Debug.Log($"[PostProcess] {typeof(T).Name} {(effect.active ? "ON" : "OFF")}");
        }
        else
        {
            Debug.LogWarning($"[PostProcess] The Volume profile has no {typeof(T).Name} override.");
        }
    }
}
