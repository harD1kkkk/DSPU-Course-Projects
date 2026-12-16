using UnityEngine;

public class SnakePartController : MonoBehaviour
{
    [SerializeField] private Sprite headUp;
    [SerializeField] private Sprite headDown;
    [SerializeField] private Sprite headLeft;
    [SerializeField] private Sprite headRight;

    [SerializeField] private Sprite bodyHorizontal;
    [SerializeField] private Sprite bodyVertical;

    [SerializeField] private Sprite tailUp;
    [SerializeField] private Sprite tailDown;
    [SerializeField] private Sprite tailLeft;
    [SerializeField] private Sprite tailRight;

    [SerializeField] private Sprite leftUp;
    [SerializeField] private Sprite rightUp;
    [SerializeField] private Sprite leftDown;
    [SerializeField] private Sprite rightDown;

    public Vector2 Direction { get; private set; }

    private SpriteRenderer spriteRenderer;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void SetHead(Vector2 direction)
    {
        if (direction == Vector2.left)
        {
            spriteRenderer.sprite = headLeft;
        }
        else if (direction == Vector2.right)
        {
            spriteRenderer.sprite = headRight;
        }
        else if (direction == Vector2.up)
        {
            spriteRenderer.sprite = headUp;
        }
        else if (direction == Vector2.down)
        {
            spriteRenderer.sprite = headDown;
        }

        Direction = direction;
    }

    public void SetTail(Vector2 direction)
    {
        if (direction == Vector2.up)
        {
            spriteRenderer.sprite = tailUp;
        }
        else if (direction == Vector2.down)
        {
            spriteRenderer.sprite = tailDown;
        }
        else if (direction == Vector2.left)
        {
            spriteRenderer.sprite = tailLeft;
        }
        else if (direction == Vector2.right)
        {
            spriteRenderer.sprite = tailRight;
        }

        Direction = direction;
    }

    public void SetBody(Vector2 direction)
    {
        if (direction == Vector2.left || direction == Vector2.right)
        {
            spriteRenderer.sprite = bodyHorizontal;
        }
        else
        {
            spriteRenderer.sprite = bodyVertical;
        }

        Direction = direction;
    }

    public void SetCorner(Vector2 newDirection)
    {
        bool leftToUp = Direction == Vector2.left && newDirection == Vector2.up;
        bool downToRight = Direction == Vector2.down && newDirection == Vector2.right;

        bool leftToDown = Direction == Vector2.left && newDirection == Vector2.down;
        bool upToRight = Direction == Vector2.up && newDirection == Vector2.right;

        bool rightToUp = Direction == Vector2.right && newDirection == Vector2.up;
        bool downToLeft = Direction == Vector2.down && newDirection == Vector2.left;

        bool rightToDown = Direction == Vector2.right && newDirection == Vector2.down;
        bool upToLeft = Direction == Vector2.up && newDirection == Vector2.left;

        if (leftToUp || downToRight)
        {
            spriteRenderer.sprite = leftUp;
        }
        else if (leftToDown || upToRight)
        {
            spriteRenderer.sprite = leftDown;
        }
        else if (rightToUp || downToLeft)
        {
            spriteRenderer.sprite = rightUp;
        }
        else if (rightToDown || upToLeft)
        {
            spriteRenderer.sprite = rightDown;
        }

        Direction = newDirection;
    }
}
