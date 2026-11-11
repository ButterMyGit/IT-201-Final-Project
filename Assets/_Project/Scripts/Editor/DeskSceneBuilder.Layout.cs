using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Where things go on the desk (x, z in world units; the 250 x 250 terrain is centred on the origin).
/// Zones run south to north: 1 Homework Margin (z -120..-50), 2 Coffee-Stained Desk (z -40..30),
/// 3 Pencil Case (z 50..120).
/// </summary>
public static partial class DeskSceneBuilder
{
    private static readonly Vector2 PlayerSpawn = new Vector2(0f, -100f);

    private static IEnumerable<Vector2> SupplyDrawerSpots()
    {
        yield return new Vector2(-30f, -98f);
        yield return new Vector2(32f, -92f);
        yield return new Vector2(-42f, -25f);
        yield return new Vector2(45f, 18f);
        yield return new Vector2(-35f, 70f);
        yield return new Vector2(38f, 100f);
    }

    // Pencil cups (one spawner per zone).
    private static readonly Vector2 Zone1Cup = new Vector2(28f, -72f);
    private static readonly Vector2 Zone2Cup = new Vector2(32f, 2f);
    private static readonly Vector2 Zone3Cup = new Vector2(38f, 78f);

    // Captains and the boss.
    private static readonly Vector2 Zone1Captain = new Vector2(-22f, -66f);
    private static readonly Vector2 Zone2Captain = new Vector2(-28f, 14f);
    private static readonly Vector2 GeneralClickSpot = new Vector2(0f, 98f);
}
