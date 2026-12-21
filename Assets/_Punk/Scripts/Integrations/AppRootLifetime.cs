using UnityEngine;

namespace PunkGame
{
    /// <summary>Keeps the GameStart composition root alive across scene transitions.</summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class AppRootLifetime : MonoBehaviour
    {
        private static AppRootLifetime _instance;

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this)
                _instance = null;
        }
    }
}
