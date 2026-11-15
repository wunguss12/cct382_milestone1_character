using UnityEngine;

/// <summary>
/// Milestone 1 check-in helper - logs to the Console whenever a GameEventSO
/// is raised, along with the current value of a FloatVariableSO. It shows
/// the event and the health change happening with no reference to the
/// player controller anywhere.
/// </summary>
public class GameEventLogger : MonoBehaviour
{
    [SerializeField] private GameEventSO gameEvent;
    [Tooltip("Optional. Its value is printed with each log line.")]
    [SerializeField] private FloatVariableSO watchedValue;

    private void OnEnable()
    {
        if (gameEvent != null)
            gameEvent.RegisterListener(OnRaised);
    }

    private void OnDisable()
    {
        if (gameEvent != null)
            gameEvent.UnregisterListener(OnRaised);
    }

    private void OnRaised()
    {
        string valueText = watchedValue != null
            ? $" | {watchedValue.name} = {watchedValue.value}"
            : "";

        Debug.Log($"[Event] {gameEvent.name} raised{valueText}");
    }
}
