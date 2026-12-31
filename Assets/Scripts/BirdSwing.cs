using UnityEngine;
using UnityEngine.InputSystem;

// This script is on BirdSpring. It moves the bird with the arrow keys.
public class BirdSwing : MonoBehaviour
{
    // numbers I can change in the Inspector
    public float sidePower = 12f;     //how far she swings left and right
    public float downPower = 18f;     //how far she stretches down
    public float upPower = 10f;       //how far she goes up
    public float tiltDown = 35f;      //how much her beak turns down (or up) with the arrow keys
    public float swingAmount = 5f;    //how much she leans when she moves sideways
    public float turnSpeed = 6f;      //how quickly she turns

    public bool useMouse = false; //tick this to play with the mouse
    public bool mouseWithoutHolding = false; //she always follows the mouse, no button needed

    public float stretchNeeded = 3.5f; //how far below her house she must stretch to jump

    [HideInInspector] public Vector2 steer;       //where the player pulls her (WindUpKey uses it)
    [HideInInspector] public bool inHole = false; //is she inside the white hole, charging the key?
    [HideInInspector] public Vector2 hole;        //where the hole is
    bool mouseMoves = false;                      //did the player use the mouse last (true) or the keys (false)?
    Vector2 mouseBefore;

    [HideInInspector] public bool playerStarted = false; //did I press an arrow key yet?

    Rigidbody2D[] birdSpring; //the list: 12 bars and the bird
    Rigidbody2D bird;

    Vector2 birdStart;   //the place where the bird begins
    Vector2[] partStart; //the place where each bar begins

    bool hasNumber = false;   //is she holding the 12?
    float pullTime = 0f;      //how long I have been pulling her down with the 12
    bool jumping = false;     //did we let go, so she is flying up?
    bool downBefore = false;  //was the down key held a moment ago?

    void Start() //GET READY (runs once, when I press Play)
    {
        birdSpring = GetComponentsInChildren<Rigidbody2D>();
        foreach (Rigidbody2D part in birdSpring) //the one with the most gravity is the bird
        {
            if (bird == null || part.gravityScale > bird.gravityScale) bird = part;
        }

        birdStart = bird.position;
        mouseBefore = Mouse.current.position.ReadValue();
        partStart = new Vector2[birdSpring.Length];
        for (int i = 0; i < birdSpring.Length; i++) partStart[i] = birdSpring[i].position;
    }

    void FixedUpdate()
    {
        //1. which arrow key am I holding?
        float side = 0f;
        float down = 0f;
        if (Keyboard.current.leftArrowKey.isPressed) side = -1f;
        if (Keyboard.current.rightArrowKey.isPressed) side = 1f;
        if (Keyboard.current.downArrowKey.isPressed) down = -1f;
        if (Keyboard.current.upArrowKey.isPressed) down = 1f;

        steer = new Vector2(side, down);

        //did the player move the mouse, or press an arrow key?
        Vector2 mouseNow = Mouse.current.position.ReadValue();
        if (Vector2.Distance(mouseNow, mouseBefore) > 2f) mouseMoves = true;
        if (steer != Vector2.zero) mouseMoves = false;
        mouseBefore = mouseNow;

        //she goes towards the mouse (in some scenes only while I hold the button)
        bool mouseOn = mouseWithoutHolding ? mouseMoves : Mouse.current.leftButton.isPressed;
        if (useMouse && mouseOn)
        {
            Vector2 mousePlace = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            steer = mousePlace - hole; //for turning circles in the hole
            if (mouseWithoutHolding) mousePlace.x -= 0.7f; //her beak goes to the mouse, not her body
            Vector2 pull = (mousePlace - bird.position) * 3f; //the direction from her to the mouse
            side = Mathf.Clamp(pull.x, -1.5f, 1.5f); //left and right have their own full power
            down = Mathf.Clamp(pull.y, -1.5f, 1.5f); //up and down too, so she reaches 7 and 8
        }

        if (side != 0f || down != 0f) playerStarted = true;

        if (inHole) //she is in the hole: she turns in a small circle
        {
            Vector2 circle = hole + Vector2.ClampMagnitude(steer, 0.2f);
            bird.position = Vector2.Lerp(bird.position, circle, 0.3f);
            bird.linearVelocity = Vector2.zero;
            bird.rotation = Mathf.Lerp(bird.rotation, 0f, 0.2f);
            MoveBars();
            return;
        }

        //2. stretch and let go
        CheckJump(down < 0f);

        //3. slow and heavy while I pull (or while she hangs with the 12), free and bouncy when she jumps
        bool pulling = side != 0f || down != 0f;
        bool hanging = hasNumber && !jumping;
        bird.linearDamping = (pulling || hanging) ? 3f : 1.2f;

        if (useMouse && pulling) bird.linearDamping = 8f; //keeps her steady

        //4. push the bird
        float weight = bird.gravityScale * bird.mass;
        float upDownPower = down > 0f ? upPower : downPower;
        bird.AddForce(new Vector2(side * sidePower, down * upDownPower) * weight);
        Swing(Mathf.Clamp(down, -1f, 1f));

        //5. the bars follow the bird, so she never leaves her spring
        MoveBars();
    }

    void Swing(float upDown) //turn the bird: beak down, beak up, or lean while she swings sideways
    {
        float lean = Mathf.Clamp(-bird.linearVelocity.x * swingAmount, -25f, 25f); //lean with her speed
        float wantedAngle = Mathf.Clamp(upDown * tiltDown + lean, -50f, 50f);
        bird.rotation = Mathf.Lerp(bird.rotation, wantedAngle, turnSpeed * Time.fixedDeltaTime); //turn smoothly
    }

    void CheckJump(bool downNow)
    {
        if (hasNumber)
        {
            float stretch = birdStart.y - bird.position.y; //how far she is stretched

            if (downNow) //I am pulling her down
            {
                pullTime += Time.fixedDeltaTime;
                jumping = false;
            }
            else if (downBefore) //I just let go
            {
                jumping = pullTime > 0.3f && stretch > stretchNeeded; //pulled long enough and far enough? then jump
                pullTime = 0f;
            }
            else if (jumping && bird.linearVelocity.y < 0f && stretch < stretchNeeded) //she is coming down again
            {
                jumping = false;
            }
        }
        downBefore = downNow;
    }

    void MoveBars()
    {
        Vector2 moved = bird.position - birdStart; //how far the bird is from her start
        for (int i = 0; i < birdSpring.Length; i++)
        {
            Rigidbody2D part = birdSpring[i];
            if (part == bird) continue;
            float share = part.gravityScale / bird.gravityScale; //bars near the bird move more
            part.position = partStart[i] + moved * share;
            part.linearVelocity = bird.linearVelocity * share;
        }
    }

    public Vector2 BirdPlace() { return bird.position; }

    //the door hits her, so she falls down
    public void KnockOut()
    {
        inHole = false;
        bird.linearVelocity = new Vector2(0f, -14f);
    }

    //the CatchNumber script calls these two
    public void NumberCaught() { hasNumber = true; pullTime = 0f; jumping = false; }
    public void NumberGone() { hasNumber = false; pullTime = 0f; jumping = false; }
}
