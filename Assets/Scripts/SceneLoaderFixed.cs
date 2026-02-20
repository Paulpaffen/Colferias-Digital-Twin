using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Oculus.Interaction.Samples
{
    public class SceneLoaderFixed : MonoBehaviour
    {
        private bool _loading = false;
        public Action<string> WhenLoadingScene = delegate { };
        public Action<string> WhenSceneLoaded = delegate { };
        private int _waitingCount = 0;

        public void Load(string sceneName)
        {
            if (_loading) return;
            _loading = true;
            _waitingCount = WhenLoadingScene.GetInvocationList().Length - 1;
            if (_waitingCount == 0)
            {
                HandleReadyToLoad(sceneName);
            }
            else
            {
                WhenLoadingScene.Invoke(sceneName);
            }
        }

        public void HandleReadyToLoad(string sceneName)
        {
            _waitingCount--;
            if (_waitingCount <= 0)
            {
                StartCoroutine(LoadSceneAsync(sceneName));
            }
        }

#if UNITY_EDITOR
        private Dictionary<string, string> _sceneNameToPath = new();
        internal void LoadByPath(string sceneName, string scenePath)
        {
            if (_loading)
            {
                return;
            }
            _sceneNameToPath[sceneName] = scenePath;
            Load(sceneName);
        }
#endif

        private IEnumerator LoadSceneAsync(string sceneName)
        {
            AsyncOperation asyncLoad;
#if UNITY_EDITOR
            if (_sceneNameToPath.TryGetValue(sceneName, out string scenePath))
            {
                asyncLoad = UnityEditor.SceneManagement.EditorSceneManager
                    .LoadSceneAsyncInPlayMode(scenePath, new LoadSceneParameters(LoadSceneMode.Single));
            }
            else
#endif
            {
                asyncLoad = SceneManager.LoadSceneAsync(sceneName);
            }

            while (!asyncLoad.isDone)
            {
                yield return null;
            }

            _loading = false;
            WhenSceneLoaded.Invoke(sceneName);
        }
    }
}
