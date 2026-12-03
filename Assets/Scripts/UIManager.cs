using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

//Manage all the UI elements and such, you should be able to use it in any given scene.
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public static bool IsGameplayBlocked =>
        Instance != null && (Instance.loading || Instance.current != UIScreen.Gameplay);

    enum UIScreen { None, Title, Gameplay, Pause, Options, Credits }

    const string VolumeKey = "volume";
    const string PrefabName = "UIRoot";

    [Header("Scene names")]
    [SerializeField] string titleSceneName = "UI-Menus";
    [SerializeField] string firstLevelSceneName = "";

    [Header("Panels")]
    [SerializeField] GameObject titleScreen;
    [SerializeField] GameObject pauseMenu;
    [SerializeField] GameObject optionsMenu;
    [SerializeField] GameObject hud;
    [SerializeField] CreditsScreen creditsScreen;

    [Header("Title buttons")]
    [SerializeField] Button startButton;
    [SerializeField] Button continueButton;
    [SerializeField] Button titleOptionsButton;
    [SerializeField] Button creditsButton;

    [Header("Pause buttons")]
    [SerializeField] Button resumeButton;
    [SerializeField] Button pauseOptionsButton;
    [SerializeField] Button returnToTitleButton;

    [Header("Options")]
    [SerializeField] Button optionsBackButton;
    [SerializeField] Slider volumeSlider;

    [Header("HUD")]
    [SerializeField] Button pauseButton;

    [Header("Other")]
    [SerializeField] EventSystem eventSystem;

    UIScreen current = UIScreen.None;
    UIScreen optionsOpenedFrom = UIScreen.Title;
    bool loading;
    bool levelReady;

    float timeScaleBeforePause = 1f;
    CursorLockMode cursorLockBeforePause;
    bool cursorVisibleBeforePause;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (Instance != null || FindFirstObjectByType<UIManager>() != null) return;

        GameObject prefab = Resources.Load<GameObject>(PrefabName);
        if (prefab == null)
        {
            Debug.LogError("UIManager: no prefab found at Assets/Resources/" + PrefabName);
            return;
        }
        Instantiate(prefab).name = PrefabName;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            gameObject.SetActive(false);
            Destroy(gameObject);
            return;
        }
        Instance = this;
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
        if (creditsScreen == null) creditsScreen = GetComponentInChildren<CreditsScreen>(true);

        Wire(startButton, StartNewGame);
        Wire(continueButton, ContinueGame);
        Wire(titleOptionsButton, OpenOptions);
        Wire(creditsButton, PlayCredits);
        if (creditsScreen != null) creditsScreen.Finished += CloseCredits;
        Wire(resumeButton, Resume);
        Wire(pauseOptionsButton, OpenOptions);
        Wire(returnToTitleButton, ReturnToTitle);
        Wire(optionsBackButton, CloseOptions);
        Wire(pauseButton, Pause);
    }

    void Start()
    {
        SetUpVolume();
        EnterScene(SceneManager.GetActiveScene());
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void OnDestroy()
    {
        if (Instance != this) return;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (creditsScreen != null) creditsScreen.Finished -= CloseCredits;
        Instance = null;
    }

    void Update()
    {
        Keyboard keyboard = Keyboard.current;
        if (loading || keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;

        if (current == UIScreen.Gameplay) Pause();
        else if (current == UIScreen.Pause) Resume();
        else if (current == UIScreen.Options) CloseOptions();
    }


    public void StartNewGame()
    {
        if (loading || !CanLoad(firstLevelSceneName)) return;   // check BEFORE erasing the save
        SaveSystem.Delete();   // start fresh (This is how I assumed we were doing this logic but lmk if that is wrong)
        StartCoroutine(LoadScene(firstLevelSceneName));
    }

    public void ContinueGame()
    {
        if (loading) return;
        SaveData data = ReadSave();
        if (data == null || !CanLoad(data.sceneName)) return;
        StartCoroutine(LoadScene(data.sceneName));
    }

    public void LoadLevel(string sceneName)
    {
        if (loading || !CanLoad(sceneName)) return;
        StartCoroutine(LoadScene(sceneName));
    }

    public void SaveGame()
    {
        if (!levelReady) return;
        SaveManager saveManager = FindFirstObjectByType<SaveManager>();
        if (saveManager != null) saveManager.SaveGame();
        else Debug.LogWarning("UIManager: no SaveManager in this level, so nothing was saved."); //delete debugs after testing?
    }

    public void Pause()
    {
        if (loading || current != UIScreen.Gameplay) return;

        timeScaleBeforePause = Time.timeScale;
        cursorLockBeforePause = Cursor.lockState;
        cursorVisibleBeforePause = Cursor.visible;

        Time.timeScale = 0f;
        FreeCursor();
        Show(UIScreen.Pause);
    }

    public void Resume()
    {
        if (loading || current != UIScreen.Pause) return;

        Time.timeScale = timeScaleBeforePause;
        Cursor.lockState = cursorLockBeforePause;
        Cursor.visible = cursorVisibleBeforePause;
        Show(UIScreen.Gameplay);
    }

    public void OpenOptions()
    {
        if (loading || (current != UIScreen.Title && current != UIScreen.Pause)) return;
        optionsOpenedFrom = current;
        Show(UIScreen.Options);
    }

    public void CloseOptions()
    {
        if (current != UIScreen.Options) return;
        PlayerPrefs.Save();
        Show(optionsOpenedFrom);
    }

    public void PlayCredits()
    {
        if (loading || creditsScreen == null) return;
        if (current != UIScreen.Title && current != UIScreen.Gameplay) return;
        Show(UIScreen.Credits);
    }

    void CloseCredits()
    {
        if (current != UIScreen.Credits) return;
        if (SceneManager.GetActiveScene().name == titleSceneName) Show(UIScreen.Title);
        else if (CanLoad(titleSceneName)) StartCoroutine(LoadScene(titleSceneName));
    }

    public void ReturnToTitle()
    {
        if (loading || !CanLoad(titleSceneName)) return;
        SaveGame();
        StartCoroutine(LoadScene(titleSceneName));
    }


    IEnumerator LoadScene(string sceneName)
    {
        loading = true;
        levelReady = false;
        Show(UIScreen.None);
        Time.timeScale = 1f;
        yield return SceneManager.LoadSceneAsync(sceneName);
    }

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) EnterScene(scene);
    }

    void EnterScene(Scene scene)
    {
        StopAllCoroutines();
        loading = false;
        levelReady = false;
        Time.timeScale = 1f;
        DisableExtraEventSystems();

        if (scene.name == titleSceneName)
        {
            FreeCursor();
            Show(UIScreen.Title);
        }
        else
        {
            Show(UIScreen.Gameplay);
            StartCoroutine(PrepareLevel());
        }
    }

    IEnumerator PrepareLevel()
    {
        yield return null;   // wait one frame so SaveManager.Start() has done its auto-load. DONT DELETE THIS
        levelReady = true;
        SaveGame();          // autosave on entering a level (I kinda assumed this logic too but lmk if it should change)
    }


    void Show(UIScreen screen)
    {
        current = screen;
        SetActive(titleScreen, screen == UIScreen.Title);
        SetActive(pauseMenu, screen == UIScreen.Pause);
        SetActive(optionsMenu, screen == UIScreen.Options);
        SetActive(hud, screen == UIScreen.Gameplay);
        if (creditsScreen != null) creditsScreen.gameObject.SetActive(screen == UIScreen.Credits);

        if (screen == UIScreen.Title && continueButton != null)
            continueButton.interactable = ReadSave() != null;
        if (eventSystem != null) eventSystem.SetSelectedGameObject(null);
    }

    void SetUpVolume()
    {
        float volume = PlayerPrefs.GetFloat(VolumeKey, 1f);
        AudioListener.volume = volume;
        if (volumeSlider == null) return;

        volumeSlider.minValue = 0f;
        volumeSlider.maxValue = 1f;
        volumeSlider.SetValueWithoutNotify(volume);
        volumeSlider.onValueChanged.AddListener(SetVolume);
    }

    void SetVolume(float volume)
    {
        AudioListener.volume = volume;
        PlayerPrefs.SetFloat(VolumeKey, volume);
    }

    void DisableExtraEventSystems()
    {
        if (eventSystem == null) return;
        foreach (EventSystem other in FindObjectsByType<EventSystem>(FindObjectsSortMode.None))
            if (other != eventSystem) other.enabled = false;
        eventSystem.enabled = true;
    }

    static SaveData ReadSave()
    {
        try
        {
            SaveData data = SaveSystem.Load();
            return data != null && !string.IsNullOrEmpty(data.sceneName) ? data : null;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning("UIManager: couldn't read the save. " + e.Message);
            return null;
        }
    }

    static bool CanLoad(string sceneName)
    {
        if (!string.IsNullOrEmpty(sceneName) && Application.CanStreamedLevelBeLoaded(sceneName))
            return true;
        Debug.LogError("UIManager: can't load scene '" + sceneName +
                       "'. Check the name and the Build Profiles scene list.");
        return false;
    }

    static void Wire(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null) button.onClick.AddListener(action);
        else Debug.LogWarning("UIManager: no button assigned for " + action.Method.Name);
    }

    static void SetActive(GameObject panel, bool active)
    {
        if (panel != null) panel.SetActive(active);
    }

    static void FreeCursor()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
