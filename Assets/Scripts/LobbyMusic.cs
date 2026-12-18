using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class LobbyMusic : MonoBehaviour
{
    private const string LobbyScene = "Assets/Scenes/Lobby.unity";
    private const float MusicVolume = 0.3f;
    private const float FadeInSeconds = 1.5f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != LobbyScene)
            return;

        var clip = Resources.Load<AudioClip>("GameplaySounds/LobbyMusic");
        if (clip == null)
            return;

        var music = new GameObject("Lobby Music");
        SceneManager.MoveGameObjectToScene(music, scene);
        music.AddComponent<LobbyMusic>().StartMusic(clip);
    }

    private void StartMusic(AudioClip clip)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.clip = clip;
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 0f;
        source.volume = 0f;
        source.Play();
        StartCoroutine(FadeIn(source));
    }

    private IEnumerator FadeIn(AudioSource source)
    {
        float elapsed = 0f;
        while (elapsed < FadeInSeconds)
        {
            elapsed += Time.unscaledDeltaTime;
            source.volume = MusicVolume * Mathf.Clamp01(elapsed / FadeInSeconds);
            yield return null;
        }

        source.volume = MusicVolume;
    }
}
