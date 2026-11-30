using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// =====================================================================
// CatWinTrigger : triggers the winning screen when the player touches the cat.
// Attach to the cat prefab (with a Trigger Collider).
// =====================================================================
[RequireComponent(typeof(Collider))]
public class CatWinTrigger : MonoBehaviour
{
    [Header("Optional UI (auto-created if left empty)")]
    [SerializeField] private GameObject winScreenPanel;
    [SerializeField] private string winTitle = "YOU WIN!";
    [SerializeField] private string winSubtitle = "You found the cat!";
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool won;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        TryWin(other.gameObject);
    }

    private void OnCollisionEnter(Collision collision)
    {
        TryWin(collision.gameObject);
    }

    private void TryWin(GameObject other)
    {
        if (won) return;
        if (!other.CompareTag("Player") && other.GetComponentInParent<PlayerController>() == null) return;

        won = true;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.JouerVictoire();
        }

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;

        if (winScreenPanel != null)
        {
            winScreenPanel.SetActive(true);
            return;
        }

        CreerEcranVictoire();
    }

    private void CreerEcranVictoire()
    {
        EnsureEventSystem();

        GameObject canvasObj = new GameObject("WinScreenCanvas");
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;

        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        canvasObj.AddComponent<GraphicRaycaster>();

        // Dark overlay background
        GameObject panel = CreateUIObject("WinPanel", canvasObj.transform);
        StretchFull(panel.GetComponent<RectTransform>());
        Image bg = panel.AddComponent<Image>();
        bg.color = new Color(0.05f, 0.08f, 0.12f, 0.85f);

        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Title
        Text title = CreateText("Title", panel.transform, font, winTitle, 72, FontStyle.Bold, new Color(1f, 0.84f, 0.2f));
        RectTransform titleRt = title.GetComponent<RectTransform>();
        titleRt.anchoredPosition = new Vector2(0f, 120f);
        titleRt.sizeDelta = new Vector2(900f, 110f);

        // Subtitle
        Text sub = CreateText("Subtitle", panel.transform, font, winSubtitle, 36, FontStyle.Normal, Color.white);
        RectTransform subRt = sub.GetComponent<RectTransform>();
        subRt.anchoredPosition = new Vector2(0f, 30f);
        subRt.sizeDelta = new Vector2(900f, 60f);

        // Restart button
        CreateButton("RestartButton", panel.transform, font, "Restart", new Vector2(0f, -70f), new Color(0.2f, 0.65f, 0.35f), () =>
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        });

        // Main Menu button (only if the scene exists in Build Settings)
        if (!string.IsNullOrEmpty(mainMenuSceneName) && Application.CanStreamedLevelBeLoaded(mainMenuSceneName))
        {
            CreateButton("MenuButton", panel.transform, font, "Main Menu", new Vector2(0f, -155f), new Color(0.25f, 0.4f, 0.65f), () =>
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                Time.timeScale = 1f;
                SceneManager.LoadScene(mainMenuSceneName);
            });
        }
    }

    private static void EnsureEventSystem()
    {
        if (FindFirstObjectByType<EventSystem>() != null) return;
        GameObject es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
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

    private static Text CreateText(string name, Transform parent, Font font, string content, int fontSize, FontStyle style, Color color)
    {
        GameObject go = CreateUIObject(name, parent);
        Text txt = go.AddComponent<Text>();
        txt.font = font;
        txt.text = content;
        txt.fontSize = fontSize;
        txt.fontStyle = style;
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

        Text txt = CreateText("Label", btnObj.transform, font, label, 28, FontStyle.Bold, Color.white);
        StretchFull(txt.GetComponent<RectTransform>());
    }
}
