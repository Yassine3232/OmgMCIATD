using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// =====================================================================
// UIManager : affichage du HUD et des menus.
// =====================================================================
// RÔLE : uniquement de l'AFFICHAGE. Ce script ne décide jamais de rien :
// c'est le GameManager ou PlayerController qui l'appelle quand quelque chose change.
// =====================================================================
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    [Header("HUD")]
    [SerializeField] private TMP_Text texteVies;
    [SerializeField] private TMP_Text texteScore;
    [SerializeField] private TMP_Text texteNourriture;

    [Header("HUD - Coeurs")]
    [SerializeField] private Image[] coeurs;
    [SerializeField] private Sprite coeurRouge;
    [SerializeField] private Sprite coeurVide;

    [Header("HUD - Poissons")]
    [SerializeField] private Image[] poissons;
    [SerializeField] private Text texteObjectif;

    // Message temporaire au centre de l'écran ("Point de contrôle !"...).
    [SerializeField] private TMP_Text texteMessage;
    [SerializeField] private float dureeMessage = 2f;

    [Header("Menus")]
    [SerializeField] private GameObject panneauPause;
    [SerializeField] private GameObject panneauVictoire;
    [SerializeField] private GameObject panneauDefaite;

    [Header("Scores finaux (optionnel)")]
    [SerializeField] private TMP_Text texteScoreVictoire;
    [SerializeField] private TMP_Text texteScoreDefaite;

    private Coroutine messageEnCours;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        InitialiserCoeurs();
        TrouverPoissons();
        StyliserHUD();
        CreerTexteObjectifSiAbsent();
        CreerAideControles();
        OrdonnerCouchesHUD();
    }

    private void Start()
    {
        // Au démarrage, tous les menus sont cachés.
        if (panneauPause != null) panneauPause.SetActive(false);
        if (panneauVictoire != null) panneauVictoire.SetActive(false);
        if (panneauDefaite != null) panneauDefaite.SetActive(false);
        if (texteMessage != null) texteMessage.gameObject.SetActive(false);

        // Initialiser l'affichage avec 3 coeurs pleins par défaut
        MettreAJourCoeurs(3);
        MettreAJourNourriture(0, poissons != null && poissons.Length > 0 ? poissons.Length : 3);
    }

    public void InitialiserCoeurs()
    {
        if (coeurRouge == null)
        {
            coeurRouge = Resources.Load<Sprite>("UI/Red Heart");
        }
        if (coeurVide == null)
        {
            coeurVide = Resources.Load<Sprite>("UI/Empty Heart");
        }
#if UNITY_EDITOR
        if (coeurRouge == null)
        {
            coeurRouge = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Red Heart.jpg");
        }
        if (coeurVide == null)
        {
            coeurVide = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/Empty Heart.jpg");
        }
#endif

        if (coeurs == null || coeurs.Length == 0)
        {
            TrouverCoeurs();
        }
    }

    public void TrouverCoeurs()
    {
        Transform conteneurCoeurs = transform.Find("Hearts");
        if (conteneurCoeurs == null)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Equals("Hearts", System.StringComparison.OrdinalIgnoreCase))
                {
                    conteneurCoeurs = t;
                    break;
                }
            }
        }

        if (conteneurCoeurs != null)
        {
            List<Image> liste = new List<Image>();
            for (int i = 0; i < conteneurCoeurs.childCount; i++)
            {
                Image img = conteneurCoeurs.GetChild(i).GetComponent<Image>();
                if (img != null)
                {
                    liste.Add(img);
                }
            }

            // Trier de gauche à droite selon la position X
            liste.Sort((a, b) => a.rectTransform.anchoredPosition.x.CompareTo(b.rectTransform.anchoredPosition.x));
            coeurs = liste.ToArray();
        }
    }

    private void TrouverPoissons()
    {
        if (poissons != null && poissons.Length > 0) return;

        Transform conteneur = transform.Find("BoneFish");
        if (conteneur == null)
        {
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Equals("BoneFish", System.StringComparison.OrdinalIgnoreCase))
                {
                    conteneur = t;
                    break;
                }
            }
        }

        if (conteneur != null)
        {
            List<Image> liste = new List<Image>();
            for (int i = 0; i < conteneur.childCount; i++)
            {
                Image img = conteneur.GetChild(i).GetComponent<Image>();
                if (img != null) liste.Add(img);
            }
            liste.Sort((a, b) => a.rectTransform.anchoredPosition.x.CompareTo(b.rectTransform.anchoredPosition.x));
            poissons = liste.ToArray();
        }
    }

    private void CreerTexteObjectifSiAbsent()
    {
        if (texteObjectif != null || texteNourriture != null) return;

        GameObject go = new GameObject("ObjectiveText", typeof(RectTransform));
        go.transform.SetParent(transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(1f, 1f);
        rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-42f, -142f);
        rt.sizeDelta = new Vector2(360f, 44f);

        texteObjectif = go.AddComponent<Text>();
        texteObjectif.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texteObjectif.fontSize = 24;
        texteObjectif.fontStyle = FontStyle.Bold;
        texteObjectif.color = new Color(0.95f, 0.97f, 1f, 1f);
        texteObjectif.alignment = TextAnchor.MiddleRight;
        texteObjectif.raycastTarget = false;

        Shadow shadow = go.AddComponent<Shadow>();
        shadow.effectColor = new Color(0f, 0f, 0f, 0.9f);
        shadow.effectDistance = new Vector2(2f, -2f);
    }

    private void StyliserHUD()
    {
        // Carte sombre translucide derrière les coeurs (haut gauche)
        CreerCarteHUD("HeartsCard", new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(290f, 108f));

        // Carte sombre translucide derrière les poissons + objectif (haut droite)
        CreerCarteHUD("FishCard", new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(385f, 172f));
    }

    private void CreerCarteHUD(string nom, Vector2 anchorPivot, Vector2 pos, Vector2 size)
    {
        if (transform.Find(nom) != null) return;

        GameObject card = new GameObject(nom, typeof(RectTransform));
        card.transform.SetParent(transform, false);
        card.transform.SetAsFirstSibling();

        RectTransform rt = card.GetComponent<RectTransform>();
        rt.anchorMin = anchorPivot;
        rt.anchorMax = anchorPivot;
        rt.pivot = anchorPivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = card.AddComponent<Image>();
        img.color = new Color(0.06f, 0.08f, 0.13f, 0.62f);
        img.raycastTarget = false;

        Outline outline = card.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.16f);
        outline.effectDistance = new Vector2(1.5f, -1.5f);
    }

    private void OrdonnerCouchesHUD()
    {
        Transform heartsCard = transform.Find("HeartsCard");
        Transform fishCard = transform.Find("FishCard");
        if (heartsCard != null) heartsCard.SetAsFirstSibling();
        if (fishCard != null) fishCard.SetAsFirstSibling();

        Transform hearts = transform.Find("Hearts");
        Transform boneFish = transform.Find("BoneFish");
        if (hearts != null) hearts.SetAsLastSibling();
        if (boneFish != null) boneFish.SetAsLastSibling();
        if (texteObjectif != null) texteObjectif.transform.SetAsLastSibling();
    }

    private void CreerAideControles()
    {
        if (transform.Find("ControlsHint") != null) return;

        GameObject bar = new GameObject("ControlsHint", typeof(RectTransform));
        bar.transform.SetParent(transform, false);

        RectTransform rt = bar.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(0f, 0f);
        rt.pivot = new Vector2(0f, 0f);
        rt.anchoredPosition = new Vector2(24f, 24f);
        rt.sizeDelta = new Vector2(540f, 40f);

        Image bg = bar.AddComponent<Image>();
        bg.color = new Color(0.06f, 0.08f, 0.13f, 0.55f);
        bg.raycastTarget = false;

        GameObject txtObj = new GameObject("Text", typeof(RectTransform));
        txtObj.transform.SetParent(bar.transform, false);
        RectTransform trt = txtObj.GetComponent<RectTransform>();
        trt.anchorMin = Vector2.zero;
        trt.anchorMax = Vector2.one;
        trt.offsetMin = new Vector2(12f, 0f);
        trt.offsetMax = new Vector2(-12f, 0f);

        Text txt = txtObj.AddComponent<Text>();
        txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        txt.text = "WASD: Move   |   Space: Jump   |   Mouse: Look   |   Esc: Pause";
        txt.fontSize = 18;
        txt.fontStyle = FontStyle.Bold;
        txt.color = new Color(0.9f, 0.93f, 0.98f, 0.9f);
        txt.alignment = TextAnchor.MiddleCenter;
        txt.raycastTarget = false;
    }

    // ---------------------------- HUD ----------------------------

    public void MettreAJourVies(int vies, int viesMax)
    {
        if (texteVies != null) texteVies.text = $"Vies : {vies}/{viesMax}";
        MettreAJourCoeurs(vies);
    }

    public void MettreAJourCoeurs(int vies)
    {
        if (coeurs == null || coeurs.Length == 0)
        {
            TrouverCoeurs();
        }

#if UNITY_EDITOR
        if (coeurRouge == null || coeurVide == null)
        {
            InitialiserCoeurs();
        }
#endif

        if (coeurs != null)
        {
            for (int i = 0; i < coeurs.Length; i++)
            {
                if (coeurs[i] == null) continue;

                if (i < vies)
                {
                    if (coeurRouge != null)
                    {
                        coeurs[i].sprite = coeurRouge;
                    }
                }
                else
                {
                    if (coeurVide != null)
                    {
                        coeurs[i].sprite = coeurVide;
                    }
                }
            }
        }
    }

    public void MettreAJourScore(int score)
    {
        if (texteScore != null) texteScore.text = $"Score : {score}";
    }

    public void MettreAJourNourriture(int collectee, int requise)
    {
        if (poissons == null || poissons.Length == 0) TrouverPoissons();
        if (poissons != null)
        {
            for (int i = 0; i < poissons.Length; i++)
            {
                if (poissons[i] == null) continue;
                poissons[i].gameObject.SetActive(true);
                bool estCollecte = i < collectee;
                Color c = poissons[i].color;
                c.a = estCollecte ? 1f : 0.25f;
                poissons[i].color = c;
            }
        }

        int restant = Mathf.Max(0, requise - collectee);
        string msg = restant switch
        {
            0 => "Go to the cat and save him!",
            1 => "Collect 1 more fish",
            _ => $"Collect {restant} more fishes"
        };

        if (texteNourriture != null) texteNourriture.text = msg;
        if (texteObjectif != null)
        {
            texteObjectif.text = msg;
            texteObjectif.color = restant == 0
                ? new Color(1f, 0.85f, 0.28f, 1f)
                : new Color(0.95f, 0.97f, 1f, 1f);
        }
    }

    // Affiche un message quelques secondes, puis le fait disparaître.
    public void AfficherMessage(string message)
    {
        if (texteMessage == null) return;

        // Si un message est déjà affiché, on l'interrompt.
        if (messageEnCours != null) StopCoroutine(messageEnCours);
        messageEnCours = StartCoroutine(AfficherMessageTemporaire(message));
    }

    private IEnumerator AfficherMessageTemporaire(string message)
    {
        texteMessage.text = message;
        texteMessage.gameObject.SetActive(true);

        // "Realtime" : fonctionne même si Time.timeScale = 0 (pause).
        yield return new WaitForSecondsRealtime(dureeMessage);

        texteMessage.gameObject.SetActive(false);
    }

    // ---------------------------- Menus ----------------------------

    public void AfficherPause(bool afficher)
    {
        if (panneauPause != null) panneauPause.SetActive(afficher);
    }

    public void AfficherVictoire(int scoreFinal)
    {
        if (panneauVictoire != null) panneauVictoire.SetActive(true);
        if (texteScoreVictoire != null) texteScoreVictoire.text = $"Score final : {scoreFinal}";
    }

    public void AfficherDefaite(int scoreFinal)
    {
        if (panneauDefaite != null) panneauDefaite.SetActive(true);
        if (texteScoreDefaite != null) texteScoreDefaite.text = $"Score final : {scoreFinal}";
    }
}