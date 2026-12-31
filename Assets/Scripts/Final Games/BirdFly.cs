using UnityEngine;
using UnityEngine.InputSystem; // for the mouse

// This script is on Bird. She flies to the mouse. In the hole she turns in small circles.
public class BirdFly : MonoBehaviour
{
    public Transform hole;         // drag String here
    public float sidePower = 27f;
    public float downPower = 18f;
    public float upPower = 10f;
    public float tilt = 35f;       // how much her beak turns up and down
    public float homeSpeed = 12f;  // how fast she flies home when the mouse is on the hole

    [HideInInspector] public bool inHole = true;
    [HideInInspector] public bool flyHome = false; // BirdString says: go straight into the hole
    [HideInInspector] public Vector2 mouseFromHole; // BirdString uses this to feel the circles

    Rigidbody2D bird;

    void Awake()
    {
        bird = GetComponent<Rigidbody2D>();
        bird.linearDamping = 8f; // keeps her steady
    }

    void FixedUpdate()
    {
        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        mouseFromHole = mouse - (Vector2)hole.position;

        if (inHole)
        {
            Vector2 circle = (Vector2)hole.position + Vector2.ClampMagnitude(mouseFromHole, 0.2f);
            bird.position = Vector2.Lerp(bird.position, circle, 0.3f);
            bird.linearVelocity = Vector2.zero;
            bird.rotation = Mathf.Lerp(bird.rotation, 0f, 0.2f);
            return;
        }

        if (flyHome) // the mouse is on the hole: she goes straight home, no effort
        {
            Vector2 way = (Vector2)hole.position - bird.position;
            bird.linearVelocity = way.normalized * homeSpeed;
            bird.rotation = Mathf.Lerp(bird.rotation, 0f, 0.2f);
            return;
        }

        mouse.x -= 0.7f; // her beak goes to the mouse, not her body
        Vector2 pull = (mouse - bird.position) * 3f;
        pull.x = Mathf.Clamp(pull.x, -1.5f, 1.5f);
        pull.y = Mathf.Clamp(pull.y, -1.5f, 1.5f);
        float upDown = pull.y > 0f ? upPower : downPower;
        bird.AddForce(new Vector2(pull.x * sidePower, pull.y * upDown) * bird.gravityScale);

        // turn her: beak up or down, and lean when she moves sideways
        float lean = Mathf.Clamp(-bird.linearVelocity.x * 5f, -25f, 25f);
        float angle = Mathf.Clamp(Mathf.Clamp(pull.y, -1f, 1f) * tilt + lean, -50f, 50f);
        bird.rotation = Mathf.Lerp(bird.rotation, angle, 6f * Time.fixedDeltaTime);
    }

    public void JumpOut()
    {
        inHole = false;
        bird.linearVelocity = Vector2.down * 14f;
    }
}
