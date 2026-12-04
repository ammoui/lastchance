using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

// Симулятор нужен только без шлема: если оставить его со шлемом, он отключает настоящее устройство.
public class SimulatorFallback : MonoBehaviour
{
    [SerializeField] private GameObject simulatorPrefab;
    [SerializeField] private bool preserveHorizontalSpawn;

    private void Awake()
    {
        var loader = XRGeneralSettings.Instance.Manager.activeLoader;
        if (loader is OpenXRLoaderBase)
            return;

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
}
