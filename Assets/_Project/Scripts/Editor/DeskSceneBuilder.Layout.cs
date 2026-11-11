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
}
