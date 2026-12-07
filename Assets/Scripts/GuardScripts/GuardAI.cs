using System.Collections;
using UnityEngine;
using UnityEngine.AI;

// =====================================================================
// GuardAI : garde qui patrouille, poursuit le joueur, puis revient.
// =====================================================================
// MACHINE À ÉTATS :
//
//   [Patrouille] --(voit le joueur)--> [Poursuite]
//        ^                                  |
//        |                          (perd le joueur)
//        |                                  v
//        +------(arrivé au point)------ [Retour]
//
// Si le joueur est vu pendant le Retour, le garde repart en Poursuite.
//
// MISE EN PLACE :
// 1. Le sol doit être "baké" : Window > AI > Navigation > Bake
//    (ou composant NavMeshSurface selon la version de Unity).
// 2. Le garde a un NavMeshAgent (ajouté auto.).
// 3. Ajouter un Collider "Is Trigger" sur le garde (zone de capture).
// 4. Glisser les points de patrouille (objets vides) dans la liste.
// 5. Animator (sur le garde ou un enfant) avec AC_Guard3D :
//    - "Speed" (float) : 0 = immobile, ~0.45 = marche, 1 = course
//    - "Interaction" (trigger) : coup de poing quand il attrape le joueur
// =====================================================================
[RequireComponent(typeof(NavMeshAgent))]
public class GuardAI : MonoBehaviour
{
    private enum Etat { Patrouille, Poursuite, Retour }

    [Header("Patrouille")]
    // Points parcourus en boucle par le garde.
    [SerializeField] private Transform[] pointsPatrouille;
    [SerializeField] private float vitessePatrouille = 2f;

    // Temps d'attente à chaque point (en secondes).
    [SerializeField] private float tempsAttente = 1f;

    [Header("Poursuite")]
    [SerializeField] private bool toujoursSuivre = false;
    [SerializeField] private float vitessePoursuite = 4.5f;

    // Temps pendant lequel le garde continue à poursuivre
    // après avoir perdu le joueur de vue.
    [SerializeField] private float tempsAvantAbandon = 3f;

    [Header("Détection")]
    // Distance maximale à laquelle le garde voit le joueur.
    [SerializeField] private float distanceVision = 10f;

    // Rayon de détection à 360° autour du garde (même dans son dos).
    [SerializeField] private float rayonDetectionProche = 6f;

    // Empêche le garde de tomber dans le vide au bord d'un toit (sans NavMesh).
    [SerializeField] private bool eviterChute = true;

    // Angle total du champ de vision (en degrés).
    [SerializeField] private float angleVision = 110f;

    // Hauteur des yeux du garde (pour le rayon de visibilité).
    [SerializeField] private float hauteurYeux = 1f;

    // Couches qui bloquent la vue (murs...). Par défaut : tout.
    [SerializeField] private LayerMask couchesObstacles = ~0;

    [Header("Animation")]
    // Animator du modèle (cherché automatiquement dans les enfants si vide).
    [SerializeField] private Animator animator;

    // Durée pendant laquelle le garde s'arrête pour frapper (en secondes).
    [SerializeField] private float dureeAttaque = 1f;
    [SerializeField] private float delaiAvantCapture = 0.45f;

    // Lissage de la vitesse envoyée à l'Animator (évite les sauts d'animation).
    [SerializeField] private float lissageAnimation = 0.1f;

    [Header("Dégâts")]
    // Si décoché : le garde frappe (animation) mais ne retire aucune vie.
    [SerializeField] private bool infligerDegats = false;

    private static readonly int ParamVitesse = Animator.StringToHash("Speed");
    private static readonly int ParamAttaque = Animator.StringToHash("Interaction");

    private float finAttaque;
    private bool attaqueEnCours;

    private NavMeshAgent agent;
    private Transform joueur;
    private Etat etat = Etat.Patrouille;

    private int indexPoint;
    private float minuteurAttente;
    private float dernierInstantVu;
    private Vector3 positionDepart;
    private float vitesseFallback;
    private float vitesseVerticaleFallback;

    private bool AgentPret => agent != null && agent.enabled && agent.isOnNavMesh;

    private void Awake()
    {
        agent = GetComponent<NavMeshAgent>();
        positionDepart = transform.position;

        if (animator == null) animator = GetComponentInChildren<Animator>();

        // Le NavMeshAgent déplace le garde, pas l'animation.
        if (animator != null) animator.applyRootMotion = false;
    }

    private void Start()
    {
        GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");
        if (objetJoueur != null) joueur = objetJoueur.transform;

        if (toujoursSuivre && joueur != null)
        {
            PasserEnPoursuite();
        }
        else
        {
            PasserEnPatrouille();
        }
    }

    private void Update()
    {
        MettreAJourAnimation();

        if (!AgentPret)
        {
            AppliquerGraviteFallback();
        }

        // Pendant le coup de poing, le garde reste sur place.
        if (Time.time < finAttaque)
        {
            vitesseFallback = 0f;
            return;
        }
        if (attaqueEnCours)
        {
            attaqueEnCours = false;
            if (AgentPret) agent.isStopped = false;
        }

        if (joueur == null)
        {
            GameObject objetJoueur = GameObject.FindGameObjectWithTag("Player");
            if (objetJoueur != null) joueur = objetJoueur.transform;
        }

        if (toujoursSuivre && joueur != null)
        {
            if (etat != Etat.Poursuite) PasserEnPoursuite();
            MettreAJourPoursuite();
            return;
        }

        bool voitJoueur = joueur != null && PeutVoirJoueur();
        if (voitJoueur) dernierInstantVu = Time.time;

        switch (etat)
        {
            case Etat.Patrouille:
                MettreAJourPatrouille();
                if (voitJoueur) PasserEnPoursuite();
                break;

            case Etat.Poursuite:
                MettreAJourPoursuite();
                break;

            case Etat.Retour:
                MettreAJourRetour();
                if (voitJoueur) PasserEnPoursuite();
                break;
        }
    }

    // ------------------------ Changements d'état ------------------------

    private void PasserEnPatrouille()
    {
        etat = Etat.Patrouille;
        if (AgentPret) agent.speed = vitessePatrouille;
        minuteurAttente = 0f;
        AllerAuPointActuel();
    }

    private void PasserEnPoursuite()
    {
        etat = Etat.Poursuite;
        if (AgentPret)
        {
            agent.speed = vitessePoursuite;
            agent.isStopped = false;
        }
    }

    private void PasserEnRetour()
    {
        etat = Etat.Retour;
        if (AgentPret) agent.speed = vitessePatrouille;
        AllerAuPointActuel();
    }

    // ------------------------ Comportements ------------------------

    private void MettreAJourPatrouille()
    {
        // Sans points de patrouille, le garde reste en place.
        if (pointsPatrouille == null || pointsPatrouille.Length == 0)
        {
            vitesseFallback = 0f;
            return;
        }

        if (!AgentPret)
        {
            Transform cible = pointsPatrouille[indexPoint];
            if (cible != null)
            {
                float dist = Vector2.Distance(
                    new Vector2(transform.position.x, transform.position.z),
                    new Vector2(cible.position.x, cible.position.z));
                if (dist > 0.6f)
                {
                    DeplacerDirectement(cible.position, vitessePatrouille);
                    return;
                }
            }
            vitesseFallback = 0f;
            minuteurAttente += Time.deltaTime;
            if (minuteurAttente >= tempsAttente)
            {
                minuteurAttente = 0f;
                indexPoint = (indexPoint + 1) % pointsPatrouille.Length;
            }
            return;
        }

        if (!ArriveAuPoint()) return;

        // Arrivé : on attend, puis on passe au point suivant.
        minuteurAttente += Time.deltaTime;
        if (minuteurAttente >= tempsAttente)
        {
            minuteurAttente = 0f;
            indexPoint = (indexPoint + 1) % pointsPatrouille.Length;
            AllerAuPointActuel();
        }
    }

    private void MettreAJourPoursuite()
    {
        if (joueur == null)
        {
            PasserEnRetour();
            return;
        }

        if (AgentPret)
        {
            agent.SetDestination(joueur.position);
            vitesseFallback = 0f;
        }
        else
        {
            // Fallback sans NavMesh : déplacement direct vers le joueur sur XZ.
            DeplacerDirectement(joueur.position, vitessePoursuite);
        }

        // Si le joueur est hors de vue depuis trop longtemps : abandon (sauf si toujoursSuivre).
        if (!toujoursSuivre && Time.time - dernierInstantVu > tempsAvantAbandon)
        {
            PasserEnRetour();
        }
    }

    private void DeplacerDirectement(Vector3 cible, float vitesse)
    {
        Vector3 dir = cible - transform.position;
        dir.y = 0f;
        float dist = dir.magnitude;

        if (dist <= 0.5f)
        {
            vitesseFallback = 0f;
            return;
        }

        dir /= dist;
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            Quaternion.LookRotation(dir),
            10f * Time.deltaTime
        );

        float pas = vitesse * Time.deltaTime;
        Vector3 centre = transform.position + Vector3.up * 1f;
        Vector3 moveDir = dir;

        // Évite de traverser les obstacles (murs, caisses...) en glissant le long.
        if (BloqueParObstacle(centre, moveDir, pas + 0.15f, out RaycastHit hit))
        {
            Vector3 glisse = Vector3.ProjectOnPlane(moveDir, hit.normal);
            glisse.y = 0f;
            if (glisse.sqrMagnitude > 0.01f)
            {
                glisse.Normalize();
                if (!BloqueParObstacle(centre, glisse, pas + 0.15f, out _))
                {
                    moveDir = glisse;
                }
                else
                {
                    vitesseFallback = 0f;
                    return;
                }
            }
            else
            {
                vitesseFallback = 0f;
                return;
            }
        }

        Vector3 prochainPos = transform.position + moveDir * pas;
        if (eviterChute && !ASolSous(prochainPos + moveDir * 0.3f))
        {
            vitesseFallback = 0f;
            return;
        }

        transform.position = prochainPos;
        vitesseFallback = vitesse;
    }

    private bool ASolSous(Vector3 pos)
    {
        RaycastHit[] hits = Physics.RaycastAll(pos + Vector3.up * 0.6f, Vector3.down, 2.5f, couchesObstacles, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.CompareTag("Player") || h.collider.GetComponentInParent<PlayerController>() != null) continue;
            return true;
        }
        return false;
    }

    private void AppliquerGraviteFallback()
    {
        Vector3 origine = transform.position + Vector3.up * 0.6f;
        float distSol = float.MaxValue;
        float ySol = transform.position.y;
        bool trouve = false;

        RaycastHit[] hits = Physics.RaycastAll(origine, Vector3.down, 50f, couchesObstacles, QueryTriggerInteraction.Ignore);
        foreach (RaycastHit h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.CompareTag("Player") || h.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (h.distance < distSol)
            {
                distSol = h.distance;
                ySol = h.point.y;
                trouve = true;
            }
        }

        if (trouve && distSol <= 0.75f && vitesseVerticaleFallback <= 0f)
        {
            Vector3 p = transform.position;
            p.y = ySol;
            transform.position = p;
            vitesseVerticaleFallback = 0f;
        }
        else
        {
            vitesseVerticaleFallback += Physics.gravity.y * Time.deltaTime;
            float newY = transform.position.y + vitesseVerticaleFallback * Time.deltaTime;
            if (trouve && newY <= ySol)
            {
                newY = ySol;
                vitesseVerticaleFallback = 0f;
            }
            Vector3 p = transform.position;
            p.y = newY;
            transform.position = p;
        }
    }

    private bool BloqueParObstacle(Vector3 centre, Vector3 direction, float distance, out RaycastHit premierImpact)
    {
        RaycastHit[] hits = Physics.SphereCastAll(centre, 0.4f, direction, distance, couchesObstacles, QueryTriggerInteraction.Ignore);
        float minDist = float.MaxValue;
        premierImpact = default;
        bool trouve = false;

        foreach (RaycastHit h in hits)
        {
            if (h.collider.transform.IsChildOf(transform)) continue;
            if (h.collider.CompareTag("Player") || h.collider.GetComponentInParent<PlayerController>() != null) continue;
            if (h.distance < minDist)
            {
                minDist = h.distance;
                premierImpact = h;
                trouve = true;
            }
        }
        return trouve;
    }

    private void MettreAJourRetour()
    {
        if (!AgentPret)
        {
            Vector3 cible = (pointsPatrouille != null && pointsPatrouille.Length > 0 && pointsPatrouille[indexPoint] != null)
                ? pointsPatrouille[indexPoint].position
                : positionDepart;

            float dist = Vector2.Distance(
                new Vector2(transform.position.x, transform.position.z),
                new Vector2(cible.x, cible.z));

            if (dist <= 0.6f)
            {
                PasserEnPatrouille();
            }
            else
            {
                DeplacerDirectement(cible, vitessePatrouille);
            }
            return;
        }

        // Une fois revenu sur son parcours, il reprend la patrouille.
        if (ArriveAuPoint()) PasserEnPatrouille();
    }

    // ------------------------ Outils ------------------------

    // Envoie le garde vers le point de patrouille courant
    // (ou vers sa position de départ s'il n'a aucun point).
    private void AllerAuPointActuel()
    {
        if (!AgentPret) return;
        agent.isStopped = false;

        if (pointsPatrouille != null && pointsPatrouille.Length > 0)
        {
            agent.SetDestination(pointsPatrouille[indexPoint].position);
        }
        else
        {
            agent.SetDestination(positionDepart);
        }
    }

    // Vrai si le garde a atteint sa destination.
    private bool ArriveAuPoint()
    {
        if (!AgentPret) return true;
        return !agent.pathPending
            && agent.remainingDistance <= agent.stoppingDistance + 0.1f;
    }

    // Le garde voit le joueur si :
    // 1. il est assez proche,
    // 2. il est dans le cône de vision,
    // 3. aucun mur ne bloque la vue (Raycast).
    private bool PeutVoirJoueur()
    {
        Vector3 yeux = transform.position + Vector3.up * hauteurYeux;
        Vector3 cibleVisee = joueur.position + Vector3.up * hauteurYeux;
        Vector3 versJoueur = cibleVisee - yeux;
        float distance = versJoueur.magnitude;

        if (distance > distanceVision) return false;

        // Dans le rayon proche (360°), le garde repère le joueur même dans son dos.
        bool dansRayonProche = distance <= rayonDetectionProche;

        // Sinon on vérifie le cône de vision devant le garde.
        if (!dansRayonProche && Vector3.Angle(transform.forward, versJoueur) > angleVision * 0.5f)
            return false;

        // Rayon vers le joueur : le premier objet touché doit être le joueur.
        if (Physics.Raycast(yeux, versJoueur.normalized, out RaycastHit impact,
                distance, couchesObstacles, QueryTriggerInteraction.Ignore))
        {
            return impact.collider.CompareTag("Player")
                || impact.collider.transform.IsChildOf(joueur);
        }

        return false;
    }

    // Envoie la vitesse réelle du garde à l'Animator, ramenée entre 0 et 1.
    // Marche (2 / 4.5 = 0.44) et course (4.5 / 4.5 = 1) tombent de part
    // et d'autre du seuil 0.6 des transitions Walking <-> Running.
    private void MettreAJourAnimation()
    {
        if (animator == null) return;

        float vitesseReelle = AgentPret ? agent.velocity.magnitude : vitesseFallback;
        float vitesse = vitesseReelle / Mathf.Max(vitessePoursuite, 0.01f);
        animator.SetFloat(ParamVitesse, vitesse, lissageAnimation, Time.deltaTime);
    }

    // Trigger de capture : le garde touche le joueur -> il frappe
    // et on prévient le GameManager.
    private void OnTriggerEnter(Collider autre)
    {
        if (!autre.CompareTag("Player") && autre.GetComponentInParent<PlayerController>() == null) return;

        // Évite de frapper plusieurs fois pendant la même attaque.
        if (Time.time < finAttaque || attaqueEnCours) return;

        finAttaque = Time.time + dureeAttaque;
        attaqueEnCours = true;
        if (AgentPret)
        {
            agent.isStopped = true;
            agent.velocity = Vector3.zero;
        }

        if (animator != null)
        {
            // Tourner le garde vers le joueur avant de frapper.
            Vector3 direction = autre.transform.position - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction);

            animator.SetTrigger(ParamAttaque);
        }

        StartCoroutine(AttendreEtCapturer());
    }

    private IEnumerator AttendreEtCapturer()
    {
        yield return new WaitForSeconds(delaiAvantCapture);

        // Pas de dégâts : on ne prévient pas le GameManager.
        if (!infligerDegats) yield break;

        if (GameManager.Instance != null)
        {
            GameManager.Instance.JoueurAttrape();
        }
    }

    private void OnTriggerStay(Collider autre)
    {
        OnTriggerEnter(autre);
    }

    // Dessine la zone de vision dans la vue Scene (aide au réglage).
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, distanceVision);

        Vector3 gauche = Quaternion.Euler(0f, -angleVision * 0.5f, 0f) * transform.forward;
        Vector3 droite = Quaternion.Euler(0f, angleVision * 0.5f, 0f) * transform.forward;
        Gizmos.DrawLine(transform.position, transform.position + gauche * distanceVision);
        Gizmos.DrawLine(transform.position, transform.position + droite * distanceVision);
    }
}