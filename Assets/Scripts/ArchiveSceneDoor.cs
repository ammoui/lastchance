using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

[RequireComponent(typeof(XRSimpleInteractable))]
public sealed class ArchiveSceneDoor : MonoBehaviour, IXRSelectFilter
{
    [SerializeField] private string destinationScene = string.Empty;
    [SerializeField, Min(0f)] private float maxInteractionDistance = 1.5f;

    private XRSimpleInteractable interactable;
    private AsyncOperation sceneLoad;

    bool IXRSelectFilter.canProcess => isActiveAndEnabled;

    private void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
    }

    private void OnEnable()
    {
        interactable.selectFilters.Add(this);
        interactable.selectEntered.AddListener(Enter);
    }

    private void OnDisable()
    {
        interactable.selectFilters.Remove(this);
        interactable.selectEntered.RemoveListener(Enter);
    }

    bool IXRSelectFilter.Process(IXRSelectInteractor interactor, IXRSelectInteractable target)
    {
        return CanEnter();
    }

    private void Enter(SelectEnterEventArgs args)
    {
        if (CanEnter())
        {
            sceneLoad = SceneManager.LoadSceneAsync(destinationScene);
            if (sceneLoad != null)
                GameplaySounds.PlayDoorOpening();
        }
    }

    private bool CanEnter()
    {
        var playerCamera = Camera.main;
        if (sceneLoad != null || playerCamera == null)
            return false;

        if (playerCamera.TryGetComponent<PlayerHealth>(out var player) && player.Health == 0)
            return false;

        // Measure from the player on the floor plane so headset height doesn't affect reach.
        Vector3 offset = playerCamera.transform.position - transform.position;
        offset.y = 0f;
        return offset.sqrMagnitude <= maxInteractionDistance * maxInteractionDistance;
    }
}
