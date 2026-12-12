using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;

public class GameController : MonoBehaviour
{
    /// <summary>
    /// Stores the collectible currently within interaction range.
    /// </summary>
    GameObject currentCollectable;

    /// <summary>
    /// Stores the door currently within interaction range.
    /// </summary>
    DoorController currentDoor;

    /// <summary>
    /// Tracks the player's current score.
    /// </summary>
    public int currentScore = 0;

    /// <summary>
    /// Tracks the number of collectibles collected by the player.
    /// </summary>
    public int collectedCount = 0;

    /// <summary>
    /// Minimum score required to clear the level.
    /// </summary>
    public int targetScore = 170;

    /// <summary>
    /// Maximum possible score obtainable in the level.
    /// </summary>
    public int maxScore = 260;

    /// <summary>
    /// Maximum health of the player.
    /// </summary>
    public int maxHealth = 100;

    /// <summary>
    /// Current health of the player.
    /// </summary>
    public float currentHealth = 100f;

    /// <summary>
    /// Amount of damage dealt by lava every second.
    /// </summary>
    public float lavaDamagePerSecond = 25f;

    /// <summary>
    /// Tracks whether the player is dead.
    /// </summary>
    bool isDead = false;

    /// <summary>
    /// Tracks whether the level has been cleared.
    /// </summary>
    bool levelCleared = false;

    /// <summary>
    /// Stores the player's starting position for respawning.
    /// </summary>
    Vector3 startPosition;

    /// <summary>
    /// Stores all collectibles in the scene.
    /// </summary>
    Collectible[] allCollectibles;

    /// <summary>
    /// Background music audio source.
    /// </summary>
    public AudioSource bgmSource;

    /// <summary>
    /// Displays the player's current score.
    /// </summary>
    public TextMeshProUGUI scoreText;

    /// <summary>
    /// Displays the remaining points needed to reach the target score.
    /// </summary>
    public TextMeshProUGUI pointsLeftText;

    /// <summary>
    /// Displays the number of collectibles left in the level.
    /// </summary>
    public TextMeshProUGUI collectiblesLeftText;

    /// <summary>
    /// Displays the player's current health.
    /// </summary>
    public TextMeshProUGUI healthText;

    /// <summary>
    /// Displays gameplay instructions.
    /// </summary>
    public TextMeshProUGUI instructionText;

    /// <summary>
    /// Displays movement controls.
    /// </summary>
    public TextMeshProUGUI controlsText;

    /// <summary>
    /// Displays game messages such as level clear and death notifications.
    /// </summary>
    public TextMeshProUGUI messageText;

    /// <summary>
    /// Stores UI references for the result popup and pause menu.
    /// </summary>
    public GameObject resultPopup;
    public TMP_Text resultTitle, resultScore, resultStatus;
    public Button newAttemptButton, resultMenuButton;
    public GameObject pausePopup;
    public Button resumeButton, pauseMenuButton;
    public TMP_Text pauseStatus;
    // Track the gameplay session, database connection and result saving status.
    private bool resultSaved;
    private GameplayDatabase database;
    private bool ready, paused, saving;
    private string attemptId;
    private string databaseStatus = "Loading game...";
    private Task scoreWrite = Task.CompletedTask;
    private float previousListenerVolume;
    // Temporarily mute game audio until the player's saved audio settings are loaded.
    private void Awake() { previousListenerVolume = AudioListener.volume; AudioListener.volume = 0f; if (bgmSource != null) bgmSource.Stop(); }
    // Initialize gameplay, retrieve Firebase settings and prepare the player for a new attempt.
    private async void Start()
    {
        if (resultPopup != null) resultPopup.SetActive(false);
        if (pausePopup != null) pausePopup.SetActive(false);
        startPosition = transform.position;
        currentHealth = maxHealth;

        allCollectibles = FindObjectsByType<Collectible>(FindObjectsSortMode.None);
        // Initialize the gameplay database and pause the game while waiting for Firebase.
        database = GetComponent<GameplayDatabase>();
        if (database == null) database = gameObject.AddComponent<GameplayDatabase>();
        UpdateUI();
        Time.timeScale = 0;
        bool connected = await database.Initialize(this, allCollectibles);
        if (this == null) return;
        Time.timeScale = 1;
        if (!connected) { SceneManager.LoadScene("AuthenticationScene"); return; }
        Debug.Log(database.Status);
        databaseStatus = database.Status == "Firebase connected" ? "" : "Using default scoring settings.";
        attemptId = database.NewAttemptId();
        ready = true;
        // Apply the player's saved music and sound effect preferences.
        AudioListener.volume = database.SfxEnabled ? previousListenerVolume : 0f;
        if (bgmSource != null) { bgmSource.ignoreListenerVolume = true; bgmSource.mute = !database.MusicEnabled; }
        if (bgmSource != null)
        {
            bgmSource.Play();
        }

        if (instructionText != null)
        {
            instructionText.text = "Collect crystals and coins to gain points!";
        }

        if (controlsText != null)
        {
            controlsText.text = "Use WASD or Arrow Keys to move | Esc: Pause";
        }

        if (messageText != null)
        {
            messageText.text = "";
        }

        UpdateUI();
    }

    /// <summary>
    /// Detects when the player enters trigger areas such as collectibles, doors, and goal area.
    /// </summary>
    void OnTriggerEnter(Collider other)
    {
        if (!ready || paused || isDead || levelCleared)
        {
            return;
        }

        if (other.gameObject.tag == "Collectible")
        {
            currentCollectable = other.gameObject;
        }

        if (other.gameObject.tag == "Door")
        {
            currentDoor = other.GetComponent<DoorController>();
        }

        if (other.gameObject.tag == "GoalArea")
        {
            CheckGoalArea();
        }
    }

    /// <summary>
    /// Continuously checks for lava damage while the player remains inside the lava trigger.
    /// </summary>
    void OnTriggerStay(Collider other)
    {
        if (!ready || paused || isDead || levelCleared)
        {
            return;
        }

        if (other.gameObject.tag == "Lava")
        {
            TakeDamage(lavaDamagePerSecond * Time.deltaTime);
        }
    }

    /// <summary>
    /// Removes references when the player exits collectible or door trigger areas.
    /// </summary>
    void OnTriggerExit(Collider other)
    {
        if (other.gameObject == currentCollectable)
        {
            currentCollectable = null;
        }

        if (other.GetComponent<DoorController>() == currentDoor)
        {
            currentDoor = null;
        }
    }

    /// <summary>
    /// Handles interaction with collectibles and doors.
    /// </summary>
    void OnInteract()
    {
        if (!ready || paused || isDead || levelCleared)
        {
            return;
        }

        if (currentCollectable != null)
        {
            Collectible collectibleScript = currentCollectable.GetComponent<Collectible>();
            // Increase the collectible count and player score before queuing the database update.
            collectedCount++;
            currentScore += collectibleScript.score;
            scoreWrite = QueueScore(scoreWrite, currentScore);

            collectibleScript.Collect();

            currentCollectable = null;

            UpdateUI();
        }

        if (currentDoor != null)
        {
            currentDoor.Interact();
        }
    }

    /// <summary>
    /// Reduces player health when damage is taken and checks for death.
    /// </summary>
    void TakeDamage(float damageAmount)
    {
        currentHealth -= damageAmount;

        if (currentHealth < 0)
        {
            currentHealth = 0;
        }

        UpdateUI();

        if (currentHealth <= 0 && !isDead)
        {
            PlayerDied();
        }
    }

    /// <summary>
    /// Checks whether the player has enough points to clear the level.
    /// </summary>
    void CheckGoalArea()
    {
        CancelInvoke("ClearMessage");

        if (currentScore >= targetScore)
        {
            levelCleared = true;

            if (bgmSource != null)
            {
                bgmSource.Stop();
            }

            if (messageText != null)
            {
                messageText.text = "LEVEL CLEARED!\nFinal Score: " + currentScore;
            }

            FinishAttempt(true);
        }
        else
        {
            if (messageText != null)
            {
                messageText.text = "Not enough points!\nCollect more coins and crystals.";
            }

            Invoke("ClearMessage", 6f);
        }
    }

    /// <summary>
    /// Handles player death and completes the current attempt as failed.
    /// </summary>
    void PlayerDied()
    {
        isDead = true;
        CancelInvoke("ClearMessage");

        if (bgmSource != null)
        {
            bgmSource.Stop();
        }

        if (messageText != null)
        {
            messageText.text = "You died from lava damage!";
        }

        FinishAttempt(false);
    }

    /// <summary>
    /// Resets the player, collectibles, score, health, and UI to their starting state.
    /// </summary>
    void ResetGame()
    {
        CharacterController controller = GetComponent<CharacterController>();

        if (controller != null)
        {
            controller.enabled = false;
            transform.position = startPosition;
            controller.enabled = true;
        }
        else
        {
            transform.position = startPosition;
        }

        currentScore = 0;
        collectedCount = 0;
        currentHealth = maxHealth;

        currentCollectable = null;
        currentDoor = null;
        // Generate a new database key for the next gameplay attempt.
        attemptId = database.NewAttemptId();
        isDead = false;
        levelCleared = false;

        foreach (Collectible item in allCollectibles)
        {
            item.gameObject.SetActive(true);
        }

        if (bgmSource != null)
        {
            bgmSource.Play();
        }

        ClearMessage();
        UpdateUI();
    }
    // Process score updates in sequence to prevent earlier updates from overwriting newer scores.
    async Task QueueScore(Task previous, int score)
    {
        try { await previous; await database.SetScore(score); }
        catch (System.Exception e) { Debug.LogWarning(e); if (this != null) databaseStatus = "Score sync failed; final result will retry."; }
    }
    // End the gameplay attempt, display the result popup and save the final result to Firebase.
    async void FinishAttempt(bool success)
    {
        saving = true;
        resultSaved = false;
        int score = currentScore;
        Time.timeScale = 0;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        ClearMessage();
        if (resultPopup != null) resultPopup.SetActive(true);
        resultTitle.text = success ? "LEVEL CLEARED!" : "GAME OVER";
        resultTitle.color = success ? new Color(.48f,.85f,.60f) : new Color(1f,.52f,.52f);
        resultScore.text = "Final Score: " + score + " / " + maxScore;
        resultStatus.text = "Saving progress...";
        newAttemptButton.interactable = resultMenuButton.interactable = false;
        databaseStatus = "";
        // Wait for pending score updates and retry saving the final result if a database error occurs.
        // Enable the result buttons only after the attempt has been saved successfully.
        await scoreWrite;
        while (this != null && database.SameUser)
        {
            try {
                resultStatus.text = "Saving progress...";
                await database.SaveAttempt(attemptId, score, targetScore, maxScore, success);
                if (this == null) return;
                Debug.Log("Result saved to Firebase");
                databaseStatus = "";
                saving = false;
                resultSaved = true;
                resultStatus.text = "Progress saved";
                newAttemptButton.interactable = resultMenuButton.interactable = true;
                return;
            } catch (System.Exception e) { Debug.LogWarning(e); if (this == null) return; resultStatus.text = "Unable to save. Retrying..."; await Task.Delay(3000); }
        }
        if (this != null) { Time.timeScale = 1; SceneManager.LoadScene("AuthenticationScene"); }
    }
    // Allow the player to restart the maze after the previous attempt has been saved.
    public void NewAttempt()
    {
        if (!resultSaved || saving) return;
        resultSaved = false;
        resultPopup.SetActive(false);
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        ResetGame();
    }
    // Return to the main menu after successfully saving the completed attempt.
    public void ResultMainMenu()
    {
        if (!resultSaved || saving) return;
        resultSaved = false;
        Time.timeScale = 1;
        SceneManager.LoadScene("MainMenuScene");
    }
    // Monitor the authenticated session and detect the Escape key for pausing gameplay.
    void Update()
    {
        if (!ready) return;
        if (!database.SameUser) { Time.timeScale = 1; SceneManager.LoadScene("AuthenticationScene"); return; }
        #if ENABLE_INPUT_SYSTEM
        bool escape = UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true;
        #else
        bool escape = Input.GetKeyDown(KeyCode.Escape);
        #endif
        if (escape && !saving && !isDead && !levelCleared) TogglePause();
        if (paused || isDead || levelCleared) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
    }
    // Pause or resume gameplay while controlling cursor visibility and the pause menu.
    void TogglePause()
    {
        paused = !paused;
        Time.timeScale = paused ? 0 : 1;
        Cursor.lockState = paused ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = paused;
        if (pausePopup != null) pausePopup.SetActive(paused);
        if (paused && pauseStatus != null) pauseStatus.text = "Your attempt is paused.";
    }
    public void ResumeGame() { if (paused && !saving) TogglePause(); }
    public void PauseMainMenu() { if (paused && !saving) ReturnToMenu(); }
    // Wait for pending score updates and reset the current database score before returning to the main menu.
    // Unfinished attempts are not recorded in the player's score history.
    async void ReturnToMenu()
    {
        if (saving) return;
        saving = true;
        if (resumeButton != null) resumeButton.interactable = false;
        if (pauseMenuButton != null) pauseMenuButton.interactable = false;
        if (pauseStatus != null) pauseStatus.text = "Returning to main menu...";
        try { await scoreWrite; await database.SetScore(0); if (this == null) return; Time.timeScale = 1; SceneManager.LoadScene("MainMenuScene"); }
        catch (System.Exception e) { Debug.LogWarning(e); databaseStatus = "Could not reset score. Please retry."; saving = false;
            if (this != null) {
                if (resumeButton != null) resumeButton.interactable = true;
                if (pauseMenuButton != null) pauseMenuButton.interactable = true;
                if (pauseStatus != null) pauseStatus.text = "Unable to return. Please retry.";
            } }
    }
    void OnGUI()
    {
        if (!isDead && !levelCleared && !string.IsNullOrEmpty(databaseStatus))
            GUI.Label(new Rect(12, Screen.height - 32, Screen.width - 24, 30), databaseStatus);
        if (!paused || pausePopup != null) return;
        float x = Screen.width / 2f - 140, y = Screen.height / 2f - 90;
        GUI.Box(new Rect(x,y,280,180), "Paused");
        GUI.enabled = !saving;
        if (GUI.Button(new Rect(x+20,y+45,240,45), "Resume")) TogglePause();
        if (GUI.Button(new Rect(x+20,y+100,240,45), "Return to Main Menu")) ReturnToMenu();
        GUI.enabled = true;
    }
    void OnDestroy() { Time.timeScale = 1; AudioListener.volume = previousListenerVolume; }

    /// <summary>
    /// Clears any message currently displayed on screen.
    /// </summary>
    void ClearMessage()
    {
        if (messageText != null)
        {
            messageText.text = "";
        }
    }

    /// <summary>
    /// Updates all gameplay UI elements including score, health, collectibles, and points remaining.
    /// </summary>
    void UpdateUI()
    {
        int pointsLeft = targetScore - currentScore;

        if (pointsLeft < 0)
        {
            pointsLeft = 0;
        }

        int collectiblesLeft = allCollectibles.Length - collectedCount;

        if (scoreText != null)
        {
            scoreText.text = "Score: " + currentScore + " / " + targetScore;
        }

        if (pointsLeftText != null)
        {
            pointsLeftText.text = "Points Left: " + pointsLeft;
        }

        if (collectiblesLeftText != null)
        {
            collectiblesLeftText.text = "Collectibles Left: " + collectiblesLeft;
        }

        if (healthText != null)
        {
            healthText.text = "Health: " + Mathf.CeilToInt(currentHealth) + " / " + maxHealth;
        }
    }
}
