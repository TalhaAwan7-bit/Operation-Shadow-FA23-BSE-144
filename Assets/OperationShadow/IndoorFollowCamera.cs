using UnityEngine;

[RequireComponent(typeof(Camera))]
public sealed class IndoorFollowCamera : MonoBehaviour
{
    public Transform target;
    public LayerMask obstructionMask = (1 << 8) | (1 << 2);
    public float distance = 3.65f;
    public float pitch = 9f;
    public float shoulder = .92f;

    private Vector3 focus, cameraPosition;
    private float yaw, orbitPitch;
    private bool initialized;
    public Vector3 PlanarForward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

    private void LateUpdate()
    {
        if (target == null) return;
        if (!initialized)
        {
            orbitPitch = pitch;
            focus = target.position + Vector3.up * 1.25f;
        }
        if (Input.GetMouseButton(1))
        {
            yaw += Input.GetAxisRaw("Mouse X") * 4f;
            orbitPitch = Mathf.Clamp(orbitPitch - Input.GetAxisRaw("Mouse Y") * 3f, 5f, 22f);
        }

        float follow = 1f - Mathf.Exp(-Time.deltaTime * 14f);
        Vector3 anchor = target.position + Vector3.up * 1.25f;
        focus = Vector3.Lerp(focus, anchor, follow);
        Quaternion orbit = Quaternion.Euler(orbitPitch, yaw, 0);
        Vector3 arm = orbit * new Vector3(shoulder, .10f, -distance);
        Vector3 ideal = Resolve(anchor, anchor + arm);
        // Use the other shoulder near a corner before collapsing the camera arm.
        if ((ideal - anchor).sqrMagnitude < 2.25f)
        {
            Vector3 alternate = Resolve(anchor, anchor + orbit * new Vector3(-shoulder, .1f, -distance));
            if ((alternate - anchor).sqrMagnitude > (ideal - anchor).sqrMagnitude)
                ideal = alternate;
        }

        if ((ideal - anchor).sqrMagnitude < 1.44f)
        {
            float bestLength = (ideal - anchor).sqrMagnitude;
            for (int angle = 65; angle <= 130 && bestLength < 2.25f; angle += 65)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 alternate = Resolve(anchor, anchor + Quaternion.Euler(0, angle * side, 0) * arm);
                    float length = (alternate - anchor).sqrMagnitude;
                    if (length <= bestLength) continue;
                    ideal = alternate;
                    bestLength = length;
                }
            }
        }
        cameraPosition = Resolve(anchor, initialized ? Vector3.Lerp(cameraPosition, ideal, follow) : ideal);
        if ((cameraPosition - anchor).sqrMagnitude < .81f) cameraPosition = ideal;
        Vector3 lookAt = (cameraPosition - anchor).sqrMagnitude < 2.25f ? anchor : focus;
        float framing = Mathf.Min(.52f, Vector3.Distance(anchor, cameraPosition) * .17f);
        Vector3 view = lookAt - cameraPosition + orbit * new Vector3(framing, .10f, 0);
        if (view.sqrMagnitude < .01f) view = orbit * Vector3.forward;
        transform.SetPositionAndRotation(cameraPosition, Quaternion.LookRotation(view));
        initialized = true;
    }

    private Vector3 Resolve(Vector3 anchor, Vector3 destination)
    {
        Vector3 direction = destination - anchor;
        float length = direction.magnitude;
        if (length < .001f) return anchor;
        direction /= length;
        if (Physics.SphereCast(anchor, .18f, direction, out var hit, length, obstructionMask, QueryTriggerInteraction.Ignore))
            length = Mathf.Max(.06f, hit.distance - .06f);
        return anchor + direction * length;
    }
}
