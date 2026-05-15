using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class CricketBallController : MonoBehaviour
{
    [Header("Core References")]
    public Transform bounceMarker;
    public TextMeshProUGUI modeText;
    public Image meterFill;
    private Vector3 startPosition;

    [Header("Trajectory Tuning")]
    public float speed = 15f;
    public float swingCurveSize = 0.5f;
    public float spinAngle = 25f;
    public float arcHeight = 1.5f;

    [Header("Bounce Physics")]
    public float postBounceUpSpeed = 4f; // How high it bounces off the pitch!

    [Header("UI Meter Tuning")]
    public float meterSpeed = 2f;
    private bool isMeterRunning = true;

    [Header("State")]
    public bool isSwingMode = true;
    public float direction = 1f;

    private bool isBowled = false;
    private bool hasBounced = false;
    private float flightTimer = 0f;
    private float totalFlightTime = 0f;
    private float currentVerticalSpeed = 0f; // Tracks the up/down bounce

    private Vector3 p0, p1, p2;
    private Vector3 postBounceDirection;

    void Start()
    {
        startPosition = transform.position;
        if (GetComponent<Rigidbody>() != null)
            GetComponent<Rigidbody>().isKinematic = true;

        UpdateUI();
    }

    void Update()
    {
        HandleInputs();

        if (isMeterRunning && meterFill != null)
        {
            meterFill.fillAmount = Mathf.PingPong(Time.time * meterSpeed, 1f);
        }

        if (isBowled)
        {
            if (!hasBounced) FlyThroughAir();
            else BounceAndRoll(); // Renamed to reflect the new bounce!
        }
    }

    void HandleInputs()
    {
        if (!isBowled)
        {
            float moveX = -Input.GetAxis("Horizontal");
            float moveZ = -Input.GetAxis("Vertical");
            bounceMarker.Translate(new Vector3(moveX, 0, moveZ) * 5f * Time.deltaTime);
        }

        bool changed = false;

        if (Input.GetKeyDown(KeyCode.Alpha1)) { isSwingMode = true; changed = true; }
        if (Input.GetKeyDown(KeyCode.Alpha2)) { isSwingMode = false; changed = true; }
        if (Input.GetKeyDown(KeyCode.Q)) { direction = -1f; changed = true; }
        if (Input.GetKeyDown(KeyCode.E)) { direction = 1f; changed = true; }

        if (changed) UpdateUI();

        if (Input.GetKeyDown(KeyCode.Space) && !isBowled)
        {
            isMeterRunning = false;
            CalculateTrajectory();
        }

        if (Input.GetKeyDown(KeyCode.R)) ResetBall();
    }

    void UpdateUI()
    {
        if (modeText != null)
        {
            string currentMode = isSwingMode ? "SWING" : "SPIN";
            string currentDir = direction == 1f ? "RIGHT" : "LEFT";
            modeText.text = $"MODE: <color=yellow>{currentMode}</color>\nDIRECTION: <color=yellow>{currentDir}</color>";
        }
    }

    void CalculateTrajectory()
    {
        isBowled = true;
        hasBounced = false;
        flightTimer = 0f;
        currentVerticalSpeed = 0f;

        p0 = startPosition;
        p2 = bounceMarker.position;

        float distXZ = Vector2.Distance(new Vector2(p0.x, p0.z), new Vector2(p2.x, p2.z));
        totalFlightTime = distXZ / speed;

        if (isSwingMode)
        {
            Vector3 midPoint = (p0 + p2) / 2f;
            Vector3 sidewaysOffset = transform.right * (swingCurveSize * direction);
            Vector3 upwardOffset = Vector3.up * arcHeight;
            p1 = midPoint + sidewaysOffset + upwardOffset;
        }
        else
        {
            Vector3 midPoint = (p0 + p2) / 2f;
            Vector3 upwardOffset = Vector3.up * arcHeight;
            p1 = midPoint + upwardOffset;
        }
    }

    void FlyThroughAir()
    {
        flightTimer += Time.deltaTime;
        float t = flightTimer / totalFlightTime;

        if (t >= 1f)
        {
            t = 1f;
            hasBounced = true;
            transform.position = p2;

            // THE MAGIC BOUNCE: Give it a burst of upward speed the exact frame it hits the marker!
            currentVerticalSpeed = postBounceUpSpeed;

            if (isSwingMode)
            {
                postBounceDirection = (p2 - p1).normalized;
                postBounceDirection.y = 0;
            }
            else
            {
                Vector3 originalDir = (p2 - p0).normalized;
                originalDir.y = 0;
                postBounceDirection = Quaternion.Euler(0, spinAngle * direction, 0) * originalDir;
            }
        }
        else
        {
            Vector3 position = Mathf.Pow(1 - t, 2) * p0 +
                               2 * (1 - t) * t * p1 +
                               Mathf.Pow(t, 2) * p2;
            transform.position = position;
        }
    }

    void BounceAndRoll()
    {
        // 1. Apply virtual gravity to our vertical speed
        currentVerticalSpeed -= 9.81f * Time.deltaTime;

        // 2. Combine our flat forward movement with our new vertical bounce movement
        Vector3 frameMovement = postBounceDirection * speed;
        frameMovement.y = currentVerticalSpeed;

        // 3. Move the ball
        transform.position += frameMovement * Time.deltaTime;

        // 4. Stop it from falling through the floor! If it hits the ground again, make it take tiny micro-bounces.
        if (transform.position.y < p2.y)
        {
            Vector3 fixedPos = transform.position;
            fixedPos.y = p2.y; // Snap it back to ground level
            transform.position = fixedPos;

            // Reverse the speed to bounce it back up, but lose 50% of the energy each time
            currentVerticalSpeed = -currentVerticalSpeed * 0.5f;
        }
    }

    void ResetBall()
    {
        isBowled = false;
        hasBounced = false;
        isMeterRunning = true;
        transform.position = startPosition;
    }
}