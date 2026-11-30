using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// PauseMenu : self-contained pause menu toggled with Escape.
// Auto-initializes in gameplay scenes if not already present.
// =====================================================================
public class PauseMenu : MonoBehaviour
{
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private GameObject pausePanel;
    private bool isPaused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterSceneHook()
    {
        SceneManager.sceneLoaded -= OnSceneLoadedEnsurePauseMenu;
        SceneManager.sceneLoaded += OnSceneLoadedEnsurePauseMenu;
        EnsureForCurrentScene();
    }

    private static void OnSceneLoadedEnsurePauseMenu(Scene scene, LoadSceneMode mode)
    {
        EnsureForCurrentScene();
    }

    private static void EnsureForCurrentScene()
    {
        string sceneName = SceneManager.GetActiveScene().name;
        if (sceneName == "MainMenu" || sceneName == "GameOver") return;
        if (FindFirstObjectByType<PauseMenu>() != null) return;

        GameObject go = new GameObject("PauseMenu");
        go.AddComponent<PauseMenu>();
    }

    private void Update()
    {
        bool escPressed = Input.GetKeyDown(KeyCode.Escape);
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            escPressed = true;
        }

        if (!escPressed) return;

        if (isPaused)
        {
            Resume();
        }
        else if (CanPause())
        {
            Pause();
        }
    }

    private bool CanPause()
    {
        if (Time.timeScale <= 0f) return false;
        if (GameManager.Instance != null && !GameManager.Instance.JeuEnCours) return false;
        return true;
    }

    public void Pause()
    {
        if (isPaused) return;
        isPaused = true;

        if (pausePanel == null)
        {
            CreatePauseUI();
        }

        pausePanel.SetActive(true);
        Time.timeScale = 0f;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    public void Resume()
    {
        if (!isPaused) return;
        isPaused = false;

        if (pausePanel != null)
        {
            pausePanel.SetActive(false);
        }

        Time.timeScale = 1f;
    }

    public void Restart()
    {
        isPaused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMainMenu()
    {
        isPaused = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 1f;

        if (!string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            SceneManager.LoadScene(mainMenuSceneName);
        }
    }

    private void CreatePauseUI()
    {
        if (FindFirstObjectByType<EventSystem>() == null)
        {
            GameObject es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<InputSystemUIInputModule>();
        }

        GameObject canvasObj = new GameObject("PauseCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 90;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObj.AddComponent<GraphicRaycaster>();

        pausePanel = CreateUIObject("PausePanel", canvasObj.transform);
        StretchFull(pausePanel.GetComponent<RectTransform>());
        Image bg = pausePanel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.07f, 0.1f, 0.8f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Text title = CreateText("Title", pausePanel.transform, font, "PAUSED", 64, Color.white);
        RectTransform titleRt = title.GetComponent<RectTransform>();
        titleRt.anchoredPosition = new Vector2(0f, 140f);
        titleRt.sizeDelta = new Vector2(600f, 90f);

        CreateButton("ResumeButton", pausePanel.transform, font, "Resume", new Vector2(0f, 20f), new Color(0.2f, 0.65f, 0.35f), Resume);
        CreateButton("RestartButton", pausePanel.transform, font, "Restart", new Vector2(0f, -65f), new Color(0.75f, 0.5f, 0.15f), Restart);

        if (!string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            CreateButton("MainMenuButton", pausePanel.transform, font, "Main Menu", new Vector2(0f, -150f), new Color(0.25f, 0.4f, 0.65f), GoToMainMenu);
        }
    }

    private static GameObject CreateUIObject(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go;
    }

    private static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    private static Text CreateText(string name, Transform parent, Font font, string content, int fontSize, Color color)
    {
        GameObject go = CreateUIObject(name, parent);
        Text txt = go.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = FontStyle.Bold;
        txt.color = color;
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;
        return txt;
    }

    private static void CreateButton(string name, Transform parent, Font font, string label, Vector2 pos, Color bgColor, UnityEngine.Events.UnityAction onClick)
    {
        GameObject btnObj = CreateUIObject(name, parent);
        RectTransform rt = btnObj.GetComponent<RectTransform>();
        rt.anchoredPosition = pos;
        rt.sizeDelta = new Vector2(280f, 64f);

        Image img = btnObj.AddComponent<Image>();
        img.color = bgColor;

        Button btn = btnObj.AddComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(() =>
        {
            if (AudioManager.Instance != null) AudioManager.Instance.JouerBouton();
            onClick();
        });

        Text txt = CreateText("Label", btnObj.transform, font, label, 28, Color.white);
        StretchFull(txt.GetComponent<RectTransform>());
    }
}
