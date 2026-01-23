using UnityEngine;

public class PulseEffect : MonoBehaviour
{
    public float speed = 2f;
    public float amount = 0.1f;

    private Vector3 startScale;

    void Start()
    {
        startScale = transform.localScale;
    }

    void Update()
    {
        float scale = Mathf.Sin(Time.time * speed) * amount;
        transform.localScale = startScale + Vector3.one * scale;
    }
}