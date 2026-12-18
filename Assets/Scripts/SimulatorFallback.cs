using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

// Симулятор нужен только без шлема: если оставить его со шлемом, он отключает настоящее устройство.
public class SimulatorFallback : MonoBehaviour
{
    [SerializeField] private GameObject simulatorPrefab;
    [SerializeField] private bool preserveHorizontalSpawn;
    private GravityProvider gravity;
    private bool previousGravity;
    private bool gravityPaused;

    private void Awake()
    {
        var loader = XRGeneralSettings.Instance?.Manager?.activeLoader;
        if (loader is OpenXRLoaderBase)
        {
            if (preserveHorizontalSpawn && TryGetComponent(out XROrigin xrOrigin))
            {
                Vector3 spawn = xrOrigin.Origin.transform.position;
                gravity = xrOrigin.GetComponentInChildren<GravityProvider>();
                if (gravity != null)
                {
                    previousGravity = gravity.useGravity;
                    gravity.useGravity = false;
                    gravityPaused = true;
                }
                StartCoroutine(AlignHeadsetSpawn(xrOrigin, spawn));
            }
            return;
        }

        if (!preserveHorizontalSpawn || !TryGetComponent(out XROrigin origin))
        {
            Instantiate(simulatorPrefab);
            return;
        }

        Transform trackingOffset = origin.CameraFloorOffsetObject.transform;
        Vector3 spawnOffset = trackingOffset.localPosition;
        Instantiate(simulatorPrefab);

        // XR Simulation can reset the tracking offset in world space. Keep its height correction.
        Vector3 simulatedOffset = trackingOffset.localPosition;
        trackingOffset.localPosition = new Vector3(spawnOffset.x, simulatedOffset.y, spawnOffset.z);
    }

    private IEnumerator AlignHeadsetSpawn(XROrigin origin, Vector3 spawn)
    {
        // Wait for a valid headset pose. The camera's initial transform is not yet a tracked pose.
        while (true)
        {
            var headset = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (headset.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && tracked &&
                headset.TryGetFeatureValue(CommonUsages.devicePosition, out _))
                break;
            yield return null;
        }

        // Let the tracked pose driver and XROrigin apply the initial floor offset.
        yield return new WaitForEndOfFrame();
        if (origin != null && origin.Camera != null)
        {
            Vector3 head = origin.Camera.transform.position;
            float height = head.y - origin.Origin.transform.position.y;
            origin.MoveCameraToWorldLocation(new Vector3(spawn.x, spawn.y + height, spawn.z));
            Physics.SyncTransforms();
        }
        RestoreGravity();
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        RestoreGravity();
    }

    private void RestoreGravity()
    {
        if (gravityPaused && gravity != null)
        {
            gravity.ResetFallForce();
            gravity.useGravity = previousGravity;
        }
        gravityPaused = false;
    }
}
