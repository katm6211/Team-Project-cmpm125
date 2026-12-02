using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class NextSceneTrigger : MonoBehaviour
{
    [SerializeField] private string sceneToLoad;    // name of next scene
    [SerializeField] private float fadeOutTime = 0.4f;  // fade to black
    [SerializeField] private float holdTime = 0.3f;     // stay black after the load
    [SerializeField] private float fadeInTime = 0.8f;   // fade back in

    private bool triggered;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered || !other.CompareTag("Player")) return;

        triggered = true;

        GameObject go = new GameObject("SceneFader");
        DontDestroyOnLoad(go);
        FadeRunner runner = go.AddComponent<FadeRunner>();
        runner.StartCoroutine(runner.Run(sceneToLoad, fadeOutTime, holdTime, fadeInTime));
    }

    private class FadeRunner : MonoBehaviour
    {
        private float alpha;

        private void OnGUI()
        {
            if (alpha <= 0f) return;

            GUI.depth = -1000;                                 
            GUI.color = new Color(0f, 0f, 0f, alpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        }

        public IEnumerator Run(string sceneName, float fadeOut, float hold, float fadeIn)
        {
            yield return Fade(0f, 1f, fadeOut);                 // fade to black

            AsyncOperation op = SceneManager.LoadSceneAsync(sceneName);
            while (!op.isDone) yield return null;               // wait to load

            yield return null;                                  // let first heavy frame pass
            yield return null;
            yield return new WaitForSecondsRealtime(hold);      // hold black screen briefly

            yield return Fade(1f, 0f, fadeIn);                  // fade back in
            Destroy(gameObject);
        }

        private IEnumerator Fade(float from, float to, float time)
        {
            for (float t = 0f; t < time; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                alpha = Mathf.Lerp(from, to, t / time);
                yield return null;
            }
            alpha = to;
        }
    }
}