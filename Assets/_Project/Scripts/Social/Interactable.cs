using System.Collections.Generic;
using UnityEngine;

/// <summary>Something the eraser can use with E when it is close: NPCs, pinned allies.</summary>
public abstract class Interactable : MonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        All.Clear();
    }

    [SerializeField] private float radius = 5f;

    public float Radius => radius;
    public abstract string Prompt { get; }
    public virtual bool CanInteract => true;

    public abstract void Interact();

    protected virtual void OnEnable() => All.Add(this);

    protected virtual void OnDisable() => All.Remove(this);
}
