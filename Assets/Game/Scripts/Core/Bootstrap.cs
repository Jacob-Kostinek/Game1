using UnityEngine;
using UnityEngine.SceneManagement;

namespace InfinityForge.Core
{
    /// <summary>
    /// Entry point of the game. Lives in the Bootstrap scene, which is the first scene in the build.
    /// For now it only loads the first gameplay scene. Later it will create and connect the core systems
    /// (save data, economy, etc.) before loading gameplay.
    /// </summary>
    public class Bootstrap : MonoBehaviour
    {
        [SerializeField] private string firstSceneName = "Arena";

        private void Start()
        {
            Debug.Log($"Bootstrap: loading scene '{firstSceneName}'.");
            SceneManager.LoadScene(firstSceneName);
        }
    }
}
