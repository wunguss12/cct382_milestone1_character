using UnityEngine;

/// <summary>
/// Milestone 2 - ScriptableObject values changed during Play mode are NOT
/// reverted when you stop (in the Editor they stay changed, and in a build
/// they survive scene reloads). This puts every listed variable back to a
/// starting value when the scene loads, so each run starts fresh.
///
/// Put one on an empty "Systems" object. It runs before other scripts so the
/// HUD reads the reset values.
/// </summary>
[DefaultExecutionOrder(-100)]
public class FloatVariableResetter : MonoBehaviour
{
    [System.Serializable]
    public struct Entry
    {
        public FloatVariableSO variable;
        public float startValue;
    }

    [SerializeField] private Entry[] entries;

    private void Awake()
    {
        foreach (Entry entry in entries)
        {
            if (entry.variable != null)
                entry.variable.value = entry.startValue;
        }
    }
}
