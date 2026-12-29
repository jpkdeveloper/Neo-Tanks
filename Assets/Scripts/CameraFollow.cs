using UnityEngine;
using UnityEngine.InputSystem;

// Press C to cycle: Angled perspective -> Top-down perspective -> Isometric (orthographic).
public class CameraFollow : MonoBehaviour
{
    public enum Mode { Angled, TopDown, Isometric }
    public Mode mode = Mode.Angled;
    public float smooth = 6f;
    public float angledPitch = 65f, angledDistance = 42f, topDownHeight = 62f, isoDistance = 120f, isoSize = 26f;

    Camera cam;
    static float shake;
    public static void Shake(float amount) { shake = Mathf.Min(0.6f, Mathf.Max(shake, amount)); }

    void Awake() { cam = GetComponent<Camera>(); Apply(); }

    void Apply()
    {
        cam.orthographic = mode == Mode.Isometric;
        if (cam.orthographic) cam.orthographicSize = isoSize;
        else cam.fieldOfView = 50f;
        cam.farClipPlane = 600f;
    }

    void LateUpdate()
    {
        if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame)
        {
            mode = (Mode)(((int)mode + 1) % 3);
            Apply();
        }
        var p = PlayerTank.Instance;
        if (!p) return;
        Vector3 focus = p.transform.position;
        Quaternion rot; Vector3 pos;
        switch (mode)
        {
            case Mode.TopDown:
                rot = Quaternion.Euler(90f, 0f, 0f);
                pos = focus + Vector3.up * topDownHeight;
                break;
            case Mode.Isometric:
                rot = Quaternion.Euler(35.264f, 45f, 0f);
                pos = focus - rot * Vector3.forward * isoDistance;
                break;
            default:
                rot = Quaternion.Euler(angledPitch, 0f, 0f);
                pos = focus - rot * Vector3.forward * angledDistance;
                break;
        }
        float k = 1 - Mathf.Exp(-smooth * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, pos, k);
        transform.rotation = Quaternion.Slerp(transform.rotation, rot, k);
        if (shake > 0.001f)
        {
            transform.position += Random.insideUnitSphere * shake;
            shake = Mathf.MoveTowards(shake, 0f, 2.5f * Time.deltaTime);
        }
    }
}
