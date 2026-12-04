using UnityEngine;

public class BillboardQuad : MonoBehaviour
{
    [SerializeField] private bool lockVerticalAxis = true;

    private Transform _targetCamera;

    private void Awake()
    {
        if (Camera.main != null)
        {
            _targetCamera = Camera.main.transform;
        }
    }

    private void LateUpdate()
    {
        if (_targetCamera == null)
        {
            if (Camera.main != null) _targetCamera = Camera.main.transform;
            else return;
        }

        Vector3 directionToCamera = _targetCamera.position - transform.position;

        if (lockVerticalAxis)
        {
            directionToCamera.y = 0f;
        }

        // Evita errores si la cámara está exactamente en la misma posición
        if (directionToCamera.sqrMagnitude < 0.0001f) return;

        // El Quad muestra su frente hacia +Z, así que alineamos +Z hacia la cámara
        transform.rotation = Quaternion.LookRotation(directionToCamera, Vector3.up);
    }
}
