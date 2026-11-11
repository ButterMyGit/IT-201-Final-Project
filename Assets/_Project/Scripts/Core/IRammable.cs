using UnityEngine;

/// <summary>How a hit landed, decided by <see cref="EraserCombat"/>.</summary>
public enum HitZone
{
    Body,
    Side,
    Tip,
    Projectile,
}

/// <summary>Anything the eraser (or its crumbs and allies) can damage by hitting it.</summary>
public interface IRammable
{
    /// <summary>World-space point used for targeting (Grinder, allies, markers).</summary>
    Transform RamTarget { get; }

    /// <summary>Apply a hit. Return true if the hit was accepted (not ignored by a cooldown).</summary>
    bool TakeRam(float damage, HitZone zone, Vector3 hitPoint, Vector3 hitDirection, GameObject source);
}
