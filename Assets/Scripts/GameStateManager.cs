using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Task 3 (win/loss) - listens for two GameEventSOs and ends the game:
///   - OnPlayerHealthChanged: if PlayerHealth has reached 0, the player loses.
///   - OnGoalReached (raised by WinZone): the player wins.
///
/// When the game ends it shows a panel, switches off the player's scripts,
/// freezes time, and waits for a restart (Restart button, the R key, the
/// gamepad Start button, or an automatic timer).
///
/// Put this on the Systems object, NOT on the Player.
/// </summary>
public class GameStateManager : MonoBehaviour
{
    [Header("Data and Events")]
    [SerializeField] private FloatVariableSO playerHealth;
    [SerializeField] private GameEventSO onPlayerHealthChanged;
    [SerializeField] private GameEventSO onGoalReached;

    [Header("UI Panels (drag the objects from the Hierarchy)")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject losePanel;

    [Header("Player")]
    [Tooltip("Drag the Player object here. Its scripts are switched off when the game ends " +
             "so the player can no longer move, look or attack.")]
    [SerializeField] private GameObject player;

    [Header("Restart")]
    [Tooltip("Seconds after the game ends before it restarts by itself. " +
             "0 = wait for the Restart button, the R key or the gamepad Start button.")]
    [SerializeField] private float autoRestartDelay = 0f;

    private bool gameOver;

    private void Awake()
    {
        Time.timeScale = 1f;

        if (winPanel != null)
            winPanel.SetActive(false);

        if (losePanel != null)
            losePanel.SetActive(false);

        // Plain-English warnings for the most common setup mistakes.
        if (playerHealth == null)
            Debug.LogWarning("[GameState] Player Health is not assigned.", this);

        if (onPlayerHealthChanged == null)
            Debug.LogWarning("[GameState] On Player Health Changed is not assigned - losing will never trigger.", this);

        if (onGoalReached == null)
            Debug.LogWarning("[GameState] On Goal Reached is not assigned - winning will never trigger.", this);

        if (winPanel == null)
            Debug.LogWarning("[GameState] Win Panel is not assigned - no win screen will show.", this);

        if (losePanel == null)
            Debug.LogWarning("[GameState] Lose Panel is not assigned - no lose screen will show.", this);

        if (SceneManager.GetActiveScene().buildIndex < 0)
            Debug.LogWarning("[GameState] This scene is not in Build Profiles (Build Settings), so Restart will fail.", this);
    }

    private void OnEnable()
    {
        if (onPlayerHealthChanged != null)
            onPlayerHealthChanged.RegisterListener(CheckHealth);

        if (onGoalReached != null)
            onGoalReached.RegisterListener(GoalReached);
    }

    private void OnDisable()
    {
        if (onPlayerHealthChanged != null)
            onPlayerHealthChanged.UnregisterListener(CheckHealth);

        if (onGoalReached != null)
            onGoalReached.UnregisterListener(GoalReached);
    }

    // Keyboard and gamepad restart, so the game can always be restarted
    // even if the on-screen button is not set up yet.
    private void Update()
    {
        if (!gameOver)
        {
            // Safety net: also check health every frame. The event normally
            // triggers the loss, but listener order can differ between the
            // Editor and a build, and an error in another listener would
            // stop the event from ever reaching this script.
            if (playerHealth != null && playerHealth.value <= 0f)
                EndGame(false);

            return;
        }

        Keyboard keyboard = Keyboard.current;
        Gamepad gamepad = Gamepad.current;

        bool pressed = (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                       || (gamepad != null && gamepad.startButton.wasPressedThisFrame);

        if (pressed)
            Restart();
    }

    private void CheckHealth()
    {
        if (playerHealth == null)
            return;

        Debug.Log($"[GameState] Health event received. PlayerHealth = {playerHealth.value}");

        if (playerHealth.value <= 0f)
            EndGame(false);
    }

    private void GoalReached()
    {
        Debug.Log("[GameState] Goal event received.");
        EndGame(true);
    }

    private void EndGame(bool won)
    {
        if (gameOver)
            return;

        gameOver = true;

        GameObject panel = won ? winPanel : losePanel;

        Debug.Log($"[GameState] Game over: {(won ? "WIN" : "LOSS")}. " +
                  $"Panel: {(panel != null ? panel.name : "NOT ASSIGNED")}");

        if (panel != null)
        {
            panel.SetActive(true);
            panel.transform.SetAsLastSibling();   // draw on top of the HUD

            if (!panel.activeInHierarchy)
            {
                Debug.LogWarning($"[GameState] '{panel.name}' is still hidden. One of its parents is " +
                                 "inactive. Make sure the panel is a child of the Canvas.", panel);
            }
        }

        if (player != null)
        {
            foreach (MonoBehaviour script in player.GetComponents<MonoBehaviour>())
            {
                if (script != this)
                    script.enabled = false;
            }
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;

        if (autoRestartDelay > 0f)
            StartCoroutine(RestartAfterDelay());
    }

    // Uses real time, because Time.timeScale is 0 while the game is over.
    private IEnumerator RestartAfterDelay()
    {
        yield return new WaitForSecondsRealtime(autoRestartDelay);
        Restart();
    }

    // Hook this up to a button's On Click () list.
    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
        Application.Quit();
    }
}
