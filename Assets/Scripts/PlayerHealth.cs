using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PlayerHealth : MonoBehaviour
{
    public const int MaxHealth = 6;
    private const float DefeatDelay = 4f;
    private const string LobbyScene = "Assets/Scenes/Lobby.unity";

    public int Health { get; private set; } = MaxHealth;

    private HealthBarUI bar;
    private AudioSource damageAudio;
    private bool pausedForDefeat;
    private float previousTimeScale;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= AttachInGameplayScene;
        SceneManager.sceneLoaded += AttachInGameplayScene;
    }

    private static void AttachInGameplayScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != LobbyScene &&
            scene.path != "Assets/Scenes/Room.unity" &&
            scene.path != "Assets/Scenes/RoomGap.unity" &&
            scene.path != "Assets/Scenes/RoomLevel1.unity")
            return;

        var camera = Camera.main;
        if (camera == null)
            return;

        SparkGuide.Create(camera.transform);
        if (!camera.TryGetComponent<PlayerHealth>(out _))
            camera.gameObject.AddComponent<PlayerHealth>();
    }

    private void Awake()
    {
        damageAudio = gameObject.AddComponent<AudioSource>();
        damageAudio.playOnAwake = false;
        bar = HealthBarUI.Create(transform, new Vector3(0f, -0.28f, 1.15f), true);
        bar.SetHealth(Health, MaxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || Health == 0)
            return;

        Health = Mathf.Max(0, Health - amount);
        bar.SetHealth(Health, MaxHealth);
        GameplaySounds.PlayPlayerHit(damageAudio);
        if (Health == 0)
            StartCoroutine(ReturnToLobby());
    }

    private IEnumerator ReturnToLobby()
    {
        var guide = transform.Find("SparkGuide");
        if (guide != null)
            guide.gameObject.SetActive(false);

        bar.ShowDefeat();
        previousTimeScale = Time.timeScale;
        pausedForDefeat = true;
        Time.timeScale = 0f;
        yield return new WaitForSecondsRealtime(DefeatDelay);
        RestoreTimeScale();
        SceneManager.LoadSceneAsync(LobbyScene, LoadSceneMode.Single);
    }

    private void OnDisable()
    {
        if (pausedForDefeat)
        {
            StopAllCoroutines();
            RestoreTimeScale();
        }
    }

    private void RestoreTimeScale()
    {
        Time.timeScale = previousTimeScale;
        pausedForDefeat = false;
    }
}
