using UnityEditor;
using UnityEngine;

/// <summary>Feature 1: the eraser's physics setup (free rotation, high-friction material).</summary>
public static partial class DeskSceneBuilder
{
    private static void BuildPlayerSection()
    {
        const string gripPath = Root + "/Settings/EraserGrip.physicMaterial";
        var grip = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(gripPath);
        if (grip == null)
        {
            grip = new PhysicsMaterial("EraserGrip");
            AssetDatabase.CreateAsset(grip, gripPath);
        }
        grip.dynamicFriction = 0.45f;
        grip.staticFriction = 0.7f;
        grip.bounciness = 0.05f;
        grip.frictionCombine = PhysicsMaterialCombine.Average;
        grip.bounceCombine = PhysicsMaterialCombine.Minimum;
        EditorUtility.SetDirty(grip);

        PlayerObject.GetComponent<BoxCollider>().sharedMaterial = grip;
        var body = PlayerObject.GetComponent<Rigidbody>();
        body.constraints = RigidbodyConstraints.None;
        body.angularDamping = 0.4f;
    }
}
