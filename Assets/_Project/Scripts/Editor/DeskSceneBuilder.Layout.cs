using System.Collections.Generic;
using UnityEngine;

/// <summary>Where things go on the desk (x, z in world units; the terrain is centred on the origin).</summary>
public static partial class DeskSceneBuilder
{
    private static IEnumerable<Vector2> SupplyDrawerSpots()
    {
        yield return new Vector2(9f, 6f);
        yield return new Vector2(-11f, -5f);
    }

    /// <summary>(x, yaw, z) of stationary practice pencils.</summary>
    private static IEnumerable<Vector3> TestPencilSpots()
    {
        yield return new Vector3(0f, 0f, 16f);
        yield return new Vector3(7f, 90f, 20f);
        yield return new Vector3(-7f, 180f, 20f);
    }
}
