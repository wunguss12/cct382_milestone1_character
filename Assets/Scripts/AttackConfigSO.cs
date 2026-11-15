using UnityEngine;

/// <summary>
/// Milestone 2 - all of the hero mechanic's tweakable numbers live here,
/// not in PlayerAttack. A designer can duplicate this asset (e.g. "Heavy
/// Strike", "Quick Jab"), change values in the Inspector, and swap it into
/// PlayerAttack without touching any C#.
/// </summary>
[CreateAssetMenu(fileName = "NewAttackConfig", menuName = "Game Data/Attack Config")]
public class AttackConfigSO : ScriptableObject
{
    [Header("Damage")]
    [Min(0f)] public float damage = 25f;

    [Header("Hitbox (sphere in front of the camera)")]
    [Tooltip("How far in front of the camera the centre of the hitbox sits.")]
    [Min(0f)] public float hitDistance = 1.5f;

    [Tooltip("Radius of the hitbox sphere.")]
    [Min(0.05f)] public float hitRadius = 1f;

    [Tooltip("Only colliders on these layers can be hit.")]
    public LayerMask targetMask;

    [Header("Timing and Cost")]
    [Tooltip("Seconds before the attack can be used again.")]
    [Min(0f)] public float cooldown = 0.6f;

    [Tooltip("Energy spent per attack.")]
    [Min(0f)] public float energyCost = 20f;

    [Tooltip("Energy regained per second.")]
    [Min(0f)] public float energyRegenPerSecond = 15f;

    [Header("Animation Sync")]
    [Tooltip("Seconds between pressing attack and the hit landing, so the damage " +
             "matches the punch animation. 0 = instant (the old behaviour).")]
    [Min(0f)] public float hitDelay = 0f;
}
