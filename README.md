# 🐱 Oh my god! My cat is about to die!

> **Projet final 3D — Développement de jeux vidéo 2D et 3D avec Unity**  
> **Équipe :** MHL (Groupe 1)  
> **Version de Unity :** `6000.2.2f1`  
> **Dépôt Git :** [Lien vers le dépôt GitHub](https://github.com/Yassine3232/OmgMCIATD)

---

## 📋 Description du projet

**Oh my god! My cat is about to die!** est un jeu de parkour urbain 3D à la troisième personne se déroulant sur les toits d'une ville en fin de journée. Dans une ambiance de course contre la montre, le joueur incarne un personnage qui doit sauter de toit en toit, ramasser les **3 nourritures pour chat** dispersées dans le niveau tout en évitant le vide et des **agents de sécurité** en patrouille, afin de rejoindre et sauver son chat avant de perdre toutes ses vies.

---

## 🎮 Boucle de jeu et mécaniques

| Étape | Action dans le jeu |
| :--- | :--- |
| **Explorer** | Se déplacer et sauter de toit en toit dans un environnement urbain 3D. |
| **Interagir** | Ramasser les 5 nourritures pour chat réparties dans le niveau. |
| **Éviter** | Éviter de tomber dans le vide entre les immeubles et échapper aux agents de sécurité. |
| **Progresser** | Franchir des sauts de plus en plus exigeants, des plateformes mobiles et des zones patrouillées. |
| **Terminer** | **Victoire :** Atteindre le chat avec les 5 nourritures. <br>**Défaite :** Perdre ses 3 vies (chutes ou capture par un garde). |

---

## 🕹️ Commandes

| Touche / Action | Effet |
| :--- | :--- |
| `W`, `A`, `S`, `D` ou `Flèches` | Déplacer le personnage |
| `Espace` | Sauter |
| `Souris` | Orienter la caméra autour du joueur |
| `Échap` | Ouvrir / Fermer le menu Pause |

---

## 🏗️ Architecture technique

### Scripts principaux
* `GameManager.cs` : Gestion centrale du score, des vies (3 max), du compteur de nourriture (X/5) et des conditions de victoire/défaite.
* `PlayerController.cs` : Déplacement normalisé via `Rigidbody`, gestion du saut et mise à jour des paramètres de l'Animator (`Speed`, `IsGrounded`).
* `CameraFollow.cs` : Caméra suiveuse à la troisième personne avec décalage et interpolation fluide.
* `GuardAI.cs` : Machine à états simple pour les agents de sécurité (`Patrouille`, `Poursuite`, `Retour`).
* `MovingPlatform.cs` : Déplacement automatisé en va-et-vient entre deux points (`MoveTowards`).
* `Collectible.cs` : Gestion de la collecte de la nourriture via déclencheurs (`Is Trigger`).
* `UIManager.cs` : Mise à jour dynamique du HUD (`TextMeshPro`, barre de progression, vies) et gestion des écrans (Menu principal, Pause, Victoire, Défaite).
* `AudioManager.cs` : Gestion de la musique d'ambiance et des effets sonores (`AudioSource` / `PlayOneShot`).

### Prefabs réutilisables
* `Collectible_CatFood` (Nourriture pour chat)
* `SecurityGuard` (Agent de sécurité avec ses points de patrouille)
* `MovingPlatform` (Plateforme mobile)

---

## ✅ Suivi des réalisations et répartition des tâches

*Complétez la colonne **Responsable(s)** avec les noms des membres de l'équipe à côté de chaque élément réalisé.*

| Catégorie | Fonctionnalité / Tâche réalisée | Statut | Responsable(s) |
| :--- | :--- | :---: | :--- |
| **Environnement 3D** | Construction du niveau urbain (immeubles, toits, routes) et Colliders | ✅ Fait | Taha |
| **Environnement 3D** | Création et application des matériaux et textures (brique, béton, asphalte) | ✅ Fait | Khaled |
| **Joueur & Caméra** | Contrôleur du personnage (`Rigidbody`, déplacements normalisés, saut) | ✅ Fait | Kersen |
| **Joueur & Caméra** | Caméra suiveuse 3e personne avec décalage et interpolation | ✅ Fait | Kersen |
| **Animations 3D** | Importation du personnage et configuration de l'Animator Controller (`Idle`, `Walk`, `Run`, `Jump`) | ✅ Fait | Kersen |
| **Gameplay & IA** | Mécanique de collecte des 5 nourritures pour chat (`Is Trigger`) | ✅ Fait | Taha |
| **Gameplay & IA** | IA des agents de sécurité (machine à états : Patrouille, Poursuite, Retour) | ✅ Fait | Salah |
| **Gameplay & IA** | Plateformes mobiles automatisées entre deux points | ✅ Fait | Khaled |
| **Gameplay & IA** | Gestion des zones de chute (vide mortel) et réapparition au départ | ✅ Fait | Taha |
| **Système de jeu** | `GameManager` (gestion des 3 vies, compteur 0/3, victoire et défaite) | ✅ Fait | Taha |
| **Système de jeu** | Zone d'arrivée du chat (vérification des 3 nourritures pour valider la victoire) | ✅ Fait | Taha |
| **Audio** | Musique d'ambiance en boucle et effets sonores (collecte, saut, dégâts, victoire/défaite) | ✅ Fait | Kersen |
| **Interface (UI)** | HUD en jeu (affichage des vies, compteur `X/5`, barre de progression, objectif) | ✅ Fait | Taha |
| **Interface (UI)** | Écrans de navigation (Menu principal, Pause avec `Time.timeScale`, Victoire, Défaite) | ✅ Fait | Taha |

---

## 👥 Équipe MHL

* **Taha Yassine El Maaroufi** — GitHub : `@Yassine3232`
* **Khaled Abou Hechmeh** — GitHub : `@KhaledAbHe`
* **Nyle Kersen Joseph** — GitHub : `@KersenJ-Project`
* **Salah-Eddine Hajjar** — GitHub : `@Sal-inf12`

---

## 🚀 Installation et exécution

1. Cloner le dépôt Git :
   ```bash
   git clone https://github.com/Yassine3232/OmgMCIATD.git
   ```
2. Ouvrir le projet via **Unity Hub** en sélectionnant la version **Unity 6000.2.2f1**.
3. Ouvrir la scène principale dans le dossier `Assets/Scenes/` et appuyer sur **Play** (ou lancer le build PC généré).
