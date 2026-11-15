/// <summary>
/// Anything that can be hit by the player's attack. PlayerAttack only knows
/// about this interface, so new target types (enemies, breakable crates,
/// switches) can be added without editing the attack script.
/// </summary>
public interface IDamageable
{
    void TakeHit(float damage);
}
