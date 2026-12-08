using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManagerScript : MonoBehaviour
{
    [Header("Player Health")]
    [SerializeField] private int maxHP = 100;
    [SerializeField] private int startingHP = 100;
    
    [Header("Stun Options")]
    [SerializeField] private static bool isStunned = false;
    [SerializeField] private static bool immuneToStun = false;
    [SerializeField] private static float stunCooldownTimer;
    [SerializeField] private static float stunCooldown;
    [SerializeField] private static float stunTimer;
    [SerializeField] private static float stunDuration;

    [Header("PauseMenu")]
    [SerializeField] private GameObject pauseMenu;

    [Header("Ref")]
    [SerializeField] private GameObject gameFinishedMenu;
    [SerializeField] private WaveManager waveManager;

    private static int playerHP;
    private static int maximumHP;
    private static float playerStamina;
    private static float maxStamina;
    public bool infiniteMode = false;

    private UpgradeManagerScript upgradeManager;
    private Coroutine healthRegenerationCoroutine;

    private bool upgradeMenuOpen;
    private bool healthMenuOpen;
    private bool gameFinished;
    private bool pauseMenuOpen;

    private bool IsAnyMenuOpen => upgradeMenuOpen || healthMenuOpen || gameFinished || pauseMenuOpen;

    public static GameManagerScript instance { get; private set; }
    public static int MaxHP => maximumHP;
    public bool IsStunned => isStunned;
    
    private PlayerMovementScript playerMovementScript;
    private float previousMoveForce;

    private InputAction pauseAction;

    private int menuClosedFrame = -1;
    [Header("Volume Settings")]
    private static float maxVolume = 1;
    private static float maxMusicVolume = .25f;
    private static float maxSFXVolume = 1;



    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        upgradeManager = FindFirstObjectByType<UpgradeManagerScript>();

        maximumHP = Mathf.Max(1, maxHP);
        playerHP = Mathf.Clamp(startingHP, 0, maximumHP);

        isStunned = false;
        immuneToStun = false;

        playerMovementScript = FindFirstObjectByType<PlayerMovementScript>();
    }

    void Start()
    {
        pauseAction = InputSystem.actions.FindAction("PauseGame");
    }

    void Update()
    {


        if(playerHP <= 0) // Reload level when we die
        {
            if (upgradeManager != null)
                upgradeManager.ResetUpgrades();

            SceneManager.LoadScene("Main");
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (isStunned)
        {
            stunTimer += Time.deltaTime;

            if (stunTimer >= stunDuration)
            {
                playerMovementScript.MoveForce = previousMoveForce;
                isStunned = false;
                stunTimer = 0f;
            }
        }

        if (immuneToStun)
        {
            stunCooldownTimer += Time.deltaTime;

            if (stunCooldownTimer >= stunCooldown)
            {
                immuneToStun = false;
                stunCooldownTimer = 0f;
            }
        }

        if (pauseAction != null && pauseAction.WasPressedThisFrame() && !upgradeMenuOpen && !healthMenuOpen && Time.frameCount != menuClosedFrame)
        {
            PauseGame();
        }
    }


    public static float GetMaxMusicVolume()
    {
        return maxVolume * maxMusicVolume;
    }

    public static float GetMaxSFXVolume()
    {
        return maxVolume * maxSFXVolume;
    }

    public static void SetHP(int newhp)
    {
        playerHP = Mathf.Clamp(newhp, 0, maximumHP);
    }

    public static int GetHP()
    {
        return playerHP;
    }

    public static void RestoreHP(int amount)
    {
        playerHP = Mathf.Min(playerHP + amount, maximumHP);
    }

    public static void SetStamina(float newsp)
    {
        playerStamina = newsp;
    }

    public static float GetStamina()
    {
        return playerStamina;
    }

    public static void SetMaxStamina(float newsp)
    {
        maxStamina = newsp;
    }

    public static float GetMaxStamina()
    {
        return maxStamina;
    }

    public void ApplyTemporaryHealthRegeneration(int healthPerSecond, float duration)
    {
        if (healthRegenerationCoroutine != null)
            StopCoroutine(healthRegenerationCoroutine);

        healthRegenerationCoroutine = StartCoroutine(HealthRegenerationRoutine(healthPerSecond, duration));
    }

    public void ApplyStun(float duration, float cooldown)
    {
        if (isStunned || immuneToStun)
            return;

        
        isStunned = true;
        immuneToStun = true;

        stunDuration = duration;
        stunCooldown = cooldown;

        stunTimer = 0f;
        stunCooldownTimer = 0f;

        playerMovementScript.IsDashing = false;
        playerMovementScript.ShouldJump = false;
        previousMoveForce = playerMovementScript.MoveForce;
        playerMovementScript.MoveForce = 0f;
    }

    private IEnumerator HealthRegenerationRoutine(int healthPerSecond, float duration)
    {
        float elapsedTime = 0f;

        while (elapsedTime < duration)
        {
            yield return new WaitForSeconds(1f);

            elapsedTime += 1f;

            RestoreHP(healthPerSecond);
        }

        healthRegenerationCoroutine = null;
    }


    // Helper methods
    public static void ExitGame()
    {
        #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;

        #else
            Application.Quit();
            
        #endif
    }

    public static void LoadScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }

    public void PauseGame()
    {
        if (pauseMenu == null)
            return;

        pauseMenuOpen = true;

        pauseMenu.SetActive(true);
        UpdateGamePauseState();
    }

    public void ResumeGame()
    {
        if (pauseMenu == null)
            return;

        pauseMenuOpen = false;
        pauseMenu.SetActive(false);
        UpdateGamePauseState();
    }

    public void MainMenuLOL()
    {
        pauseMenuOpen = false;
        upgradeMenuOpen = false;
        healthMenuOpen = false;
        gameFinished = false;
        UpdateGamePauseState();
    }

    public void GameFinishedMenu()
    {
        //if (gameFinishedMenu == null) return;

        //gameFinishedMenu.SetActive(true);
        //Cursor.lockState = CursorLockMode.None;
        //Cursor.visible = true;

        //gameFinished = true;
        //UpdateGamePauseState();
    }

    public void ContinuePlayingInfinitely()
    {
        Debug.Log("infinite mode ACTIVATED :P");
        //gameFinishedMenu.SetActive(false);
        //waveManager.InitializeInfiniteMode();
        //infiniteMode = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        gameFinished = false;
        UpdateGamePauseState();
    }

    public void SetUpgradeMenuOpen(bool isOpen)
    {
        upgradeMenuOpen = isOpen;

        if (!isOpen)
            menuClosedFrame = Time.frameCount;

        UpdateGamePauseState();
    }

    public void SetHealthMenuOpen(bool isOpen)
    {
        healthMenuOpen = isOpen;

        if (!isOpen)
            menuClosedFrame = Time.frameCount;

        UpdateGamePauseState();
    }

    private void UpdateGamePauseState()
    {
        bool shouldPause = IsAnyMenuOpen;

        Time.timeScale = shouldPause ? 0f : 1f;

        if (shouldPause)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    public void GameFinishedMenu()
    {
        if (gameFinishedMenu == null) return;

        gameFinishedMenu.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0;
    }

    public void ContinuePlayingInfinitely()
    {
        Debug.Log("infinite mode ACTIVATED :P");
        gameFinishedMenu.SetActive(false);
        waveManager.InitializeInfiniteMode();
        infiniteMode = true;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1;

    }
}
