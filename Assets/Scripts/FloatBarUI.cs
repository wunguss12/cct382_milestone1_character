using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Milestone 2 - fills a Slider from a FloatVariableSO. Unlike HealthBarUI
/// (which waits for a GameEventSO), this reads every frame, because energy
/// regenerates and the cooldown ticks continuously - raising an event 60
/// times a second would be wasteful.
///
/// Leave Max empty if the value is already 0-1 (e.g. cooldown progress).
/// Slider setup: Min 0, Max 1, Whole Numbers off, Interactable off.
/// </summary>
public class FloatBarUI : MonoBehaviour
{
    [SerializeField] private FloatVariableSO current;
    [Tooltip("Optional. If empty, Current is treated as already 0-1.")]
    [SerializeField] private FloatVariableSO max;
    [SerializeField] private Slider slider;

    private void Update()
    {
        if (slider == null || current == null)
            return;

        float maximum = max != null ? max.value : 1f;
        slider.value = maximum > 0f ? current.value / maximum : 0f;
    }
}
