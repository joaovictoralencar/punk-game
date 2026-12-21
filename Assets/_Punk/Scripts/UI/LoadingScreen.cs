using System;
using HelloDev.Loader;
using UnityEngine;

namespace PunkGame.UI
{
    public class LoadingScreen : MonoBehaviour, ILoadingScreen
    {
        [SerializeField] private Camera _camera;

        private void Update()
        {
            if (Camera.main == null)
            {
                _camera.gameObject.SetActive(true);
            }
            else if (Camera.main != _camera)
            {
                _camera.gameObject.SetActive(false);
            }
        }

        public void OnStart(string sceneName)
        {
        }

        public void OnProgress(float progress)
        {
        }

        public void OnComplete(string sceneName)
        {
            _camera.gameObject.SetActive(false);
        }
    }
}