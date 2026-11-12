using System;
using UnityEngine;

/// <summary>The eraser's carried stuff: Tape Traps (Feature 6) and Shavings currency (Feature 11).</summary>
public class PlayerInventory : MonoBehaviour
{
    public static PlayerInventory Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [SerializeField] private int startingTapes = 3;

    public int Tapes { get; private set; }

    public event Action Changed;

    private void Awake()
    {
        Instance = this;
        Tapes = startingTapes;
    }

    private void Update()
    {
        HUD.Instance?.SetStat("tapes", $"Tape Traps: {Tapes}  (right click)");
        HUD.Instance?.SetStat("allies", $"Allies: {AllyEraser.Followers.Count}/{AllyEraser.MaxFollowers}  (R: {(AllyEraser.HoldOrder ? "holding" : "following")})");
    }

    public bool TryUseTape()
    {
        if (Tapes <= 0)
        {
            return false;
        }
        Tapes--;
        Changed?.Invoke();
        return true;
    }

    public void AddTapes(int count)
    {
        Tapes += count;
        Changed?.Invoke();
    }
}
