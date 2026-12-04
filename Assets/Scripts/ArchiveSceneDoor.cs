using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public sealed class ArchiveSceneDoor : MonoBehaviour
{
    [SerializeField] private string destinationScene = string.Empty;

    private XRSimpleInteractable interactable;
    private AsyncOperation sceneLoad;

    private void Awake()
    {
        interactable = GetComponent<XRSimpleInteractable>();
    }

    private void OnEnable()
    {
        interactable.selectEntered.AddListener(Enter);
    }

    private void OnDisable()
    {
        interactable.selectEntered.RemoveListener(Enter);
    }

    private void Enter(SelectEnterEventArgs args)
    {
        if (sceneLoad == null)
            sceneLoad = SceneManager.LoadSceneAsync(destinationScene);
    }
}
