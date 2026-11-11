using System.Collections.Generic;
using UnityEngine;

/// <summary>Half of a snapped pencil. Lies around for a while; the Grinder can grind it into Shavings.</summary>
public class BrokenPencilHalf : MonoBehaviour
{
    public static readonly List<BrokenPencilHalf> All = new List<BrokenPencilHalf>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
    }

    [SerializeField] private float length = 20f;
    [SerializeField] private float lifetime = 25f;

    public float Length
    {
        get => length;
        set => length = value;
    }

    private void OnEnable() => All.Add(this);

    private void OnDisable() => All.Remove(this);

    private void Start()
    {
        Destroy(gameObject, lifetime);
    }

    /// <summary>Removes up to <paramref name="amount"/> length; destroys the half when used up.</summary>
    public float Grind(float amount)
    {
        float taken = Mathf.Min(amount, length);
        length -= taken;
        transform.localScale *= Mathf.Clamp01(0.98f);
        if (length <= 0.01f)
        {
            Destroy(gameObject);
        }
        return taken;
    }
}
