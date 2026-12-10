using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class PlayerHealth : MonoBehaviour
{
    public const int MaxHealth = 6;
    public int Health { get; private set; } = MaxHealth;

    private HealthBarUI bar;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= AttachInGameplayScene;
        SceneManager.sceneLoaded += AttachInGameplayScene;
    }

    private static void AttachInGameplayScene(Scene scene, LoadSceneMode mode)
    {
        if (scene.path != "Assets/Scenes/Room.unity" &&
            scene.path != "Assets/Scenes/RoomGap.unity" &&
            scene.path != "Assets/Scenes/Lobby.unity" &&
            scene.path != "Assets/Scenes/RoomLevel1.unity")
            return;

        var camera = Camera.main;
        if (camera != null && !camera.TryGetComponent<PlayerHealth>(out _))
            camera.gameObject.AddComponent<PlayerHealth>();
    }

    private void Awake()
    {
        bar = HealthBarUI.Create(transform, new Vector3(0f, -0.28f, 1.15f), true);
        bar.SetHealth(Health, MaxHealth);
    }

    public void TakeDamage(int amount)
    {
        if (amount <= 0 || Health == 0)
            return;

        Health = Mathf.Max(0, Health - amount);
        bar.SetHealth(Health, MaxHealth);
    }
}
