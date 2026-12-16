using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public float smoothSpeed = 0.125f;
    public Vector3 offset = new Vector3(0, 0, -10);

    // POLISH: smooth follow that is the same at any frame rate, plus camera shake
    private Vector3 _follow;
    private bool _followStarted;

    void LateUpdate()
    {
        if (SSPolish.On)
        {
            if (!_followStarted) { _followStarted = true; _follow = transform.position; }
            if (target != null)
            {
                float k = 1f - Mathf.Pow(1f - smoothSpeed, Time.deltaTime * 60f);
                _follow = Vector3.Lerp(_follow, target.position + offset + SSPolish.CameraLead(), k); // POLISH: looks a little toward the aim (option)
            }
            transform.position = _follow + SSShake.Offset;
            transform.rotation = Quaternion.Euler(0f, 0f, SSShake.Angle);
            return;
        }

        if (target != null)
        {
            Vector3 desiredPosition = target.position + offset;
            Vector3 smoothedPosition = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed);
            transform.position = smoothedPosition;
        }
    }
}