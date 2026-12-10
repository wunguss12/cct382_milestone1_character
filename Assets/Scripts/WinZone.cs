using UnityEngine;

/// <summary>
/// Task 3 (win condition) - a trigger volume at the end of the level.
/// Put it on a cube with Box Collider > Is Trigger ticked. When the player
/// walks in, it raises a GameEventSO; GameStateManager does the rest.
/// </summary>
public class WinZone : MonoBehaviour
{
    [SerializeField] private GameEventSO onGoalReached;
    [SerializeField] private string playerTag = "Player";

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(playerTag))
            onGoalReached?.Raise();
    }
}
