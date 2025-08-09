using UnityEngine;

public class CameraController : MonoBehaviour
{
    public float moveSpeed = 20f;
    public float zoomSpeed = 10f;
    public float zoomSmoothness = 5f;
    public float minZoom = 20f;
    public float maxZoom = 60f;

    public float panSensitivity = 1f;
    public float panSmoothing = 10f;
    public float panFriction = 5f; // neue Friction/Dämpfung

    private float targetFOV;
    private Vector3 panVelocity = Vector3.zero; // ersetzt targetPanOffset
    private Camera cam;

    void Start()
    {
        cam = Camera.main;
        if (cam != null)
        {
            targetFOV = cam.fieldOfView;
        }
    }

    void Update()
    {
        if (cam == null) return;

        // === Bewegung per Tastatur ===
        Vector3 forward = cam.transform.forward;
        Vector3 right = cam.transform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 inputDir = Input.GetAxis("Horizontal") * right + Input.GetAxis("Vertical") * forward;
        transform.position += inputDir * moveSpeed * Time.deltaTime;

        // === Zoom ===
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0)
        {
            targetFOV -= scroll * zoomSpeed;
            targetFOV = Mathf.Clamp(targetFOV, minZoom, maxZoom);
        }
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFOV, Time.deltaTime * zoomSmoothness);

        // === Panning ===
        if (Input.GetMouseButton(2)) // Mittlere Maustaste
        {
            float mouseX = -Input.GetAxis("Mouse X");
            float mouseY = -Input.GetAxis("Mouse Y");

            Vector3 panRight = cam.transform.right;
            Vector3 panForward = cam.transform.forward;
            panRight.y = 0f;
            panForward.y = 0f;
            panRight.Normalize();
            panForward.Normalize();

            Vector3 inputPan = (panRight * mouseX + panForward * mouseY) * panSensitivity;
            panVelocity = inputPan * panSmoothing; // setzt Geschwindigkeit sofort
        }
        else
        {
            // Sanft abbremsen (Friction)
            panVelocity = Vector3.Lerp(panVelocity, Vector3.zero, Time.deltaTime * panFriction);
        }

        // Anwenden der aktuellen Pan-Bewegung
        transform.position += panVelocity * Time.deltaTime;
    }
}
