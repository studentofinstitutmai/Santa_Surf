using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Полосы (Ось X)")]
    public float laneDistance = 2.2f;
    public float laneSwitchSpeed = 16f;
    public float tiltAngle = 15f;
    public int CurrentLane { get; private set; } = 1;

    [Header("Имитация бега прыжками")]
    public float runBounceHeight = 0.15f;
    public float runTiltAmount = 6f;
    public float runFrequency = 2.2f;
    private float runTimer;

    [Header("Прыжок (Ось Y)")]
    public float baseY = 0f;
    public float jumpForce = 14f;
    public float gravity = -40f;
    private float jumpHeight;
    private float verticalVelocity;
    public bool IsGrounded => jumpHeight <= 0f;

    [Header("Подкат")]
    public float slideDuration = 0.6f;
    private float slideTimer;
    public bool IsSliding { get; private set; }

    [Header("Наклон спрайта к камере")]
    public float billboardTiltX = 20f;

    public bool IsDead { get; private set; }

    private Vector3 origScale;
    private Vector3 targetScale;
    private Vector2 touchStart;
    private bool touchActive;
    private const float SwipeThreshold = 50f;

    void Awake()
    {
        var rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;

        origScale = transform.localScale;
        targetScale = origScale;
    }

    void Update()
    {
        if (IsDead || !GameManager.Instance.IsRunning) return;

        ReadInput();
        UpdateRunBounce();
        MoveHorizontal();
        UpdateJump();
        UpdateSlide();
        UpdateVisualScale();
    }

    void ReadInput()
    {
#if UNITY_EDITOR || UNITY_STANDALONE
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A)) ChangeLane(-1);
        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D)) ChangeLane(1);
        if (Input.GetKeyDown(KeyCode.UpArrow) || Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.Space)) Jump();
        if (Input.GetKeyDown(KeyCode.DownArrow) || Input.GetKeyDown(KeyCode.S)) Slide();
#endif
        if (Input.touchCount == 0) return;

        Touch t = Input.GetTouch(0);
        switch (t.phase)
        {
            case TouchPhase.Began:
                touchStart = t.position;
                touchActive = true;
                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                if (!touchActive) break;
                touchActive = false;

                Vector2 delta = t.position - touchStart;
                if (delta.magnitude < SwipeThreshold) break;

                if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
                    ChangeLane(delta.x > 0 ? 1 : -1);
                else if (delta.y > 0)
                    Jump();
                else
                    Slide();
                break;
        }
    }

    void ChangeLane(int dir)
    {
        CurrentLane = Mathf.Clamp(CurrentLane + dir, 0, 2);
    }

    void UpdateRunBounce()
    {
        if (!IsGrounded || IsSliding) return;

        float speed = GameManager.Instance.CurrentSpeed;
        runTimer += Time.deltaTime * speed * runFrequency;

        float bounceOffset = Mathf.Abs(Mathf.Sin(runTimer)) * runBounceHeight;
        Vector3 pos = transform.position;
        pos.y = baseY + bounceOffset;
        transform.position = pos;

        float squash = Mathf.Sin(runTimer * 2f) * 0.05f;
        targetScale = new Vector3(origScale.x - squash, origScale.y + squash, origScale.z);
    }

    void MoveHorizontal()
    {
        float targetX = (CurrentLane - 1) * laneDistance;
        Vector3 pos = transform.position;

        pos.x = Mathf.Lerp(pos.x, targetX, laneSwitchSpeed * Time.deltaTime);
        transform.position = pos;

        float diffX = targetX - pos.x;
        float laneTilt = Mathf.Clamp(-diffX * 8f, -tiltAngle, tiltAngle);
        float runWobble = (IsGrounded && !IsSliding) ? Mathf.Sin(runTimer) * runTiltAmount : 0f;

        Quaternion targetRot = Quaternion.Euler(billboardTiltX, 0f, laneTilt + runWobble);
        transform.rotation = Quaternion.Lerp(transform.rotation, targetRot, 18f * Time.deltaTime);
    }

    public void Jump()
    {
        if (!IsGrounded) return;

        if (IsSliding) EndSlide();

        verticalVelocity = jumpForce;
        jumpHeight = 0.01f;

        transform.localScale = new Vector3(origScale.x * 0.85f, origScale.y * 1.2f, origScale.z);
        targetScale = origScale;
    }

    void UpdateJump()
    {
        if (IsGrounded && verticalVelocity <= 0f) return;

        verticalVelocity += gravity * Time.deltaTime;
        jumpHeight += verticalVelocity * Time.deltaTime;

        if (jumpHeight <= 0f)
        {
            jumpHeight = 0f;
            verticalVelocity = 0f;

            if (!IsSliding)
                transform.localScale = new Vector3(origScale.x * 1.2f, origScale.y * 0.8f, origScale.z);
        }

        Vector3 pos = transform.position;
        pos.y = baseY + jumpHeight;
        transform.position = pos;
    }

    public void Slide()
    {
        if (!IsGrounded)
        {
            jumpHeight = 0f;
            verticalVelocity = 0f;
            Vector3 pos = transform.position;
            pos.y = baseY;
            transform.position = pos;
        }

        IsSliding = true;
        slideTimer = slideDuration;
        targetScale = new Vector3(origScale.x * 1.15f, origScale.y * 0.5f, origScale.z);
    }

    void UpdateSlide()
    {
        if (!IsSliding) return;

        slideTimer -= Time.deltaTime;
        if (slideTimer <= 0f) EndSlide();
    }

    void EndSlide()
    {
        IsSliding = false;
        targetScale = origScale;
    }

    void UpdateVisualScale()
    {
        transform.localScale = Vector3.Lerp(transform.localScale, targetScale, 16f * Time.deltaTime);
    }

    void OnTriggerEnter(Collider other)
    {
        if (IsDead) return;

        if (other.CompareTag("Present"))
        {
            other.gameObject.SetActive(false);
            GameManager.Instance.AddPresent(1);
            return;
        }

        if (other.TryGetComponent(out Obstacle obs))
        {
            if (obs.type == Obstacle.ObstacleType.LB && jumpHeight > 0.8f) return;
            if (obs.type == Obstacle.ObstacleType.MB && IsSliding) return;

            Die();
        }
    }

    public void Die()
    {
        if (IsDead) return;
        IsDead = true;

        GameManager.Instance.GameOver();
        StartCoroutine(FallFlatAnimation());
    }

    IEnumerator FallFlatAnimation()
    {
        float fallDirection = Random.value > 0.5f ? 90f : -90f;
        Quaternion startRot = transform.rotation;
        Quaternion endRot = Quaternion.Euler(75f, 0f, fallDirection);

        Vector3 startPos = transform.position;
        Vector3 endPos = new Vector3(startPos.x + (fallDirection > 0 ? -0.3f : 0.3f), baseY + 0.1f, startPos.z);

        Vector3 startScale = transform.localScale;
        Vector3 endScale = origScale;

        float duration = 0.25f;
        float elapsed = 0f;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float easeT = t * t;

            transform.rotation = Quaternion.Lerp(startRot, endRot, easeT);
            transform.position = Vector3.Lerp(startPos, endPos, easeT);
            transform.localScale = Vector3.Lerp(startScale, endScale, easeT);

            yield return null;
        }

        transform.rotation = endRot;
        transform.position = endPos;
        transform.localScale = endScale;
    }
}
