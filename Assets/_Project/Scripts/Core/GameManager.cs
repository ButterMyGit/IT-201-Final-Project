using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Owns the win/lose state, the player checkpoint and falling-off respawns.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Instance = null;
    }

    [SerializeField] private float killPlaneY = -5f;
    [SerializeField] private float respawnRubberCost = 5f;

    private Rigidbody playerBody;
    private Vector3 checkpoint;
    private Quaternion checkpointRotation;

    public bool IsOver { get; private set; }
    public bool Won { get; private set; }
    public Transform PlayerTransform => playerBody != null ? playerBody.transform : null;
    public float KillPlaneY
    {
        get => killPlaneY;
        set => killPlaneY = value;
    }

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        EraserRubber rubber = EraserRubber.Player;
        if (rubber != null)
        {
            playerBody = rubber.GetComponent<Rigidbody>();
            SetCheckpoint(rubber.transform.position, rubber.transform.rotation);
            rubber.Depleted += () => Lose("You wore yourself down to nothing. Erasers do that.");
        }
    }

    private void Update()
    {
        if (IsOver)
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                Time.timeScale = 1f;
                SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            }
            return;
        }

        if (playerBody != null && playerBody.position.y < killPlaneY)
        {
            Respawn("You fell off the desk. The floor is not part of the assignment.");
        }
    }

    public void SetCheckpoint(Vector3 position, Quaternion rotation)
    {
        checkpoint = position;
        checkpointRotation = Quaternion.Euler(0f, rotation.eulerAngles.y, 0f);
    }

    public void Respawn(string reason)
    {
        if (playerBody == null)
        {
            return;
        }
        playerBody.linearVelocity = Vector3.zero;
        playerBody.angularVelocity = Vector3.zero;
        playerBody.position = checkpoint + Vector3.up;
        playerBody.rotation = checkpointRotation;
        playerBody.transform.SetPositionAndRotation(checkpoint + Vector3.up, checkpointRotation);
        EraserRubber.Player?.Drain(respawnRubberCost, "respawn");
        HUD.Instance?.Toast(reason + $" (-{respawnRubberCost:0} Rubber)");
    }

    public void Lose(string reason)
    {
        if (IsOver)
        {
            return;
        }
        IsOver = true;
        Won = false;
        EndGame("Homework lost", reason);
    }

    public void Win(string summary)
    {
        if (IsOver)
        {
            return;
        }
        IsOver = true;
        Won = true;
        EndGame("Homework intact", summary + "\n\nNobody will thank you.");
    }

    private void EndGame(string title, string body)
    {
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        HUD.Instance?.ShowEnd(title, body + "\n\nPress R to play again.");
    }
}
