using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Controls the game flow:  Menu -> Playing <-> Paused -> Won.
/// Counts crystals, opens the gate, shows UI panels and messages.
/// Hook the public methods (StartGame, Resume, Restart, Quit ...) to UI Buttons.
/// Topic: Interaction and Application (menu, instructions, restart/quit, audio).
/// </summary>
public class GameManager : MonoBehaviour
{
    public enum State { Menu, Playing, Paused, Won }

    public static GameManager Instance { get; private set; }
    public State CurrentState { get; private set; } = State.Menu;
    public bool IsPlaying => CurrentState == State.Playing;
    public bool GateOpen { get; private set; }

    [Header("UI Panels")]
    [SerializeField] private GameObject menuPanel;
    [SerializeField] private GameObject controlsPanel;
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject winPanel;

    [Header("UI Text")]
    [SerializeField] private TMP_Text crystalCounterText;
    [SerializeField] private TMP_Text messageText;

    [Header("Gate")]
    [SerializeField] private Animator gateAnimator; // has an "Open" trigger

    [Header("Audio")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioClip gateOpenSound;
    [SerializeField] private AudioClip winSound;

    private static readonly int OpenHash = Animator.StringToHash("Open");
    private int totalCrystals;
    private int collectedCrystals;
    private Coroutine messageRoutine;

    private void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;
    }

    private void Start()
    {
        totalCrystals = FindObjectsByType<Crystal>(FindObjectsSortMode.None).Length;
        UpdateCounter();
        if (messageText != null) messageText.text = "";
        ShowPanel(menuPanel);
        CurrentState = State.Menu;
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        // Esc or P toggles pause (browsers sometimes use Esc for leaving full screen).
        if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
        {
            if (CurrentState == State.Playing) Pause();
            else if (CurrentState == State.Paused) Resume();
        }

        if (kb.rKey.wasPressedThisFrame && CurrentState != State.Menu)
            Restart();
    }

    // ---------- Buttons ----------

    public void StartGame()
    {
        CurrentState = State.Playing;
        ShowPanel(hudPanel);
        ShowMessage($"Find the {totalCrystals} glowing crystals!", 3f);
    }

    public void ToggleControls()
    {
        if (controlsPanel != null) controlsPanel.SetActive(!controlsPanel.activeSelf);
    }

    public void Pause()
    {
        CurrentState = State.Paused;
        Time.timeScale = 0f; // freezes everything that uses Time.deltaTime
        if (pausePanel != null) pausePanel.SetActive(true);
    }

    public void Resume()
    {
        CurrentState = State.Playing;
        Time.timeScale = 1f;
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void Restart()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        Restart(); // a web page cannot close itself, so go back to the main menu
#else
        Application.Quit();
#endif
    }

    // ---------- Gameplay ----------

    public void AddCrystal()
    {
        collectedCrystals++;
        UpdateCounter();

        if (collectedCrystals >= totalCrystals) OpenGate();
        else ShowMessage($"{totalCrystals - collectedCrystals} crystals left", 2f);
    }

    private void OpenGate()
    {
        GateOpen = true;
        if (gateAnimator != null) gateAnimator.SetTrigger(OpenHash);
        PlaySound(gateOpenSound);
        ShowMessage("The gate is open! Find the treasure.", 4f);
    }

    public void Win()
    {
        CurrentState = State.Won;
        ShowPanel(winPanel);
        PlaySound(winSound);
    }

    // ---------- Helpers ----------

    public void ShowMessage(string text, float seconds)
    {
        if (messageText == null) return;
        if (messageRoutine != null) StopCoroutine(messageRoutine);
        messageRoutine = StartCoroutine(MessageRoutine(text, seconds));
    }

    private IEnumerator MessageRoutine(string text, float seconds)
    {
        messageText.text = text;
        yield return new WaitForSecondsRealtime(seconds);
        messageText.text = "";
    }

    private void UpdateCounter()
    {
        if (crystalCounterText != null)
            crystalCounterText.text = $"Crystals: {collectedCrystals} / {totalCrystals}";
    }

    private void ShowPanel(GameObject panelToShow)
    {
        GameObject[] panels = { menuPanel, controlsPanel, hudPanel, pausePanel, winPanel };
        foreach (GameObject panel in panels)
            if (panel != null) panel.SetActive(panel == panelToShow);
    }

    private void PlaySound(AudioClip clip)
    {
        if (sfxSource != null && clip != null) sfxSource.PlayOneShot(clip);
    }
}
