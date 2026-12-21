using UnityEngine;

public class Obstacle : MonoBehaviour
{
    public enum ObstacleType { LB, MB, HB }
    public ObstacleType type;

    [Header("Картинки препятствий")]
    public Sprite lbSprite;
    public Sprite mbSprite;
    public Sprite hbSprite;

    private SpriteRenderer sr;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    public void Setup(ObstacleType newType)
    {
        type = newType;
        if (sr == null) return;

        Sprite targetSprite = null;
        switch (type)
        {
            case ObstacleType.LB: targetSprite = lbSprite; break;
            case ObstacleType.MB: targetSprite = mbSprite; break;
            case ObstacleType.HB: targetSprite = hbSprite; break;
        }

        if (targetSprite != null)
        {
            sr.sprite = targetSprite;
            sr.color = Color.white;
        }
        else
        {
            switch (type)
            {
                case ObstacleType.LB: sr.color = Color.yellow; break;
                case ObstacleType.MB: sr.color = Color.cyan; break;
                case ObstacleType.HB: sr.color = Color.red; break;
            }
        }
    }
}
