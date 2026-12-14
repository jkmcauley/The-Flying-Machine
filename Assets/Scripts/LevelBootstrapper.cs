using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Project.Managers;

namespace Project.Core
{
    /// <summary>
    /// Files loose scene objects into folders so the Hierarchy stays readable.
    /// Objects that already have a parent, including chunk prefabs, are left where they are.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class LevelBootstrapper : MonoBehaviour
    {
        [Header("Scene Requirements")]
        [SerializeField] private GameObject _uiSystemPrefab;
        [SerializeField] private GameObject _gameManagerPrefab;

        private void Awake()
        {
            OrganizeHierarchy();
            InitializeSystems();
        }

        private void OrganizeHierarchy()
        {
            Transform systems = Folder("--- SYSTEMS ---");
            Transform cameras = Folder("--- CAMERA ---");
            Transform environment = Folder("--- ENVIRONMENT ---");
            Transform player = Folder("--- PLAYER ---");

            GameObject[] roots = SceneManager.GetActiveScene().GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject root = roots[i];
                Transform parent = root.transform;
                if (parent == systems || parent == cameras || parent == environment || parent == player)
                    continue;

                if (root.GetComponent<LevelBootstrapper>() != null)
                    Keep(parent, systems);
                else if (root.GetComponent<Camera>() != null || HasComponentNamed(root, "CinemachineCamera"))
                    Keep(parent, cameras);
                else if (root.GetComponent<FlappyMachineController>() != null || root.GetComponent<PlayerHealth>() != null)
                    Keep(parent, player);
                else if (root.GetComponent<GameManager>() != null)
                    continue;
                else if (root.GetComponent<Background>() != null || root.GetComponent<Light2D>() != null)
                    Keep(parent, environment);
            }
        }

        static Transform Folder(string folderName)
        {
            GameObject existing = GameObject.Find(folderName);
            if (existing != null)
                return existing.transform;

            return new GameObject(folderName).transform;
        }

        static void Keep(Transform child, Transform folder)
        {
            if (child.parent == folder)
                return;

            child.SetParent(folder, true);
        }

        static bool HasComponentNamed(GameObject root, string typeName)
        {
            MonoBehaviour[] behaviours = root.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour behaviour = behaviours[i];
                if (behaviour != null && behaviour.GetType().Name == typeName)
                    return true;
            }

            return false;
        }

        private void InitializeSystems()
        {
            if (FindAnyObjectByType<GameManager>() == null)
            {
                GameObject systemsFolder = GameObject.Find("--- SYSTEMS ---");
                GameObject gm = _gameManagerPrefab != null
                    ? Instantiate(_gameManagerPrefab)
                    : new GameObject();
                if (gm.GetComponent<GameManager>() == null)
                    gm.AddComponent<GameManager>();
                gm.name = "P_GameManager";
                if (systemsFolder != null)
                    gm.transform.SetParent(systemsFolder.transform);
            }

            if (FindAnyObjectByType<UIManager>() == null)
                new GameObject("UIManager").AddComponent<UIManager>();

            if (FindAnyObjectByType<DamagePro>() == null)
                new GameObject("DamagePro").AddComponent<DamagePro>();
        }
    }
}
