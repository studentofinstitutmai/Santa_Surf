using UnityEngine;

public class RoadScroller : MonoBehaviour
{
    public float scrollSpeedMultiplier = 0.25f;
    private Renderer roadRenderer;
    private float offsetY;

    void Awake()
    {
        roadRenderer = GetComponent<Renderer>();
    }

    void Update()
    {
        if (!GameManager.Instance.IsRunning) return;

        offsetY += GameManager.Instance.CurrentSpeed * scrollSpeedMultiplier * Time.deltaTime;
        roadRenderer.material.mainTextureOffset = new Vector2(0f, offsetY);
    }
}
