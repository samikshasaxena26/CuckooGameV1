using UnityEngine;
using UnityEngine.InputSystem; // for the mouse and the space bar

// This script is on Bird.
// She catches ONE loose letter with the tip of her beak and puts it on an empty grey letter.
public class CatchLetter : MonoBehaviour
{
    // ---------- BOXES I SEE IN THE INSPECTOR ----------

    public Transform romanNumbers;
    public Transform greyNumbers;
    public float placeDistance = 0.4f; // how close to the grey letter is close enough
    public float beakSize = 0.25f;     // how close to the beak tip a letter must be to catch it
    public AudioSource catchSound;     // drag CatchSound here, plays once when she catches


    public AudioSource chirpSound;     // drag ChirpSound here, repeats while she holds a letter

    public bool clickToCatch = false;  // tick: the player must left click or press space to pick a letter
    public LetterJuice juice;          // drag RomanNumbers here, for the colours and the jelly
    public AudioSource placeSound;     // plays when a letter is back in its place
    public ParticleSystem placeBurst;  // little dots when a letter is back in its place
    public ParticleSystem hitLines;    // drag the 3 lines here, they burst when the minute hand hits her
    public AudioSource hitSound;       // drag HitSound here, plays when the minute hand hits her

    // ---------- THINGS THE SCRIPT REMEMBERS ----------

    Rigidbody2D heldLetter;   // the letter she is holding (empty = nothing)
    Collider2D letterShape;   // the round shape of that letter
    FixedJoint2D glue;        // sticks the letter to her beak

    Rigidbody2D bird;
    Collider2D birdShape;     // the round shape of the bird
    Collider2D minuteHand;    // the shape of the minute hand
    DropNumber dropNumber;    // the script on the minute hand
    BirdSwing birdSwing;      // the script on BirdSpring
    Vector2 beakTip;          // where the tip of the beak is, on the bird

    bool handCanHit = false;  // can the hand knock the letter out now?
    float canCatchTime = 0f;  // she cannot catch before this time
    float clickTime = -1f;    // when did the player click?
    float normalGravity;      // to give the letter its own weight back
    float normalMass;
    SpriteRenderer handPicture; // the picture of the minute hand
    Color handColor;            // its normal colour

    // ---------- WHEN THE GAME STARTS, FIND EVERYTHING ----------

    void Start()
    {
        bird = GetComponent<Rigidbody2D>();
        birdShape = GetComponent<Collider2D>();
        birdSwing = GetComponentInParent<BirdSwing>();

        GameObject hand = GameObject.Find("MinuteHand");
        minuteHand = hand.GetComponent<Collider2D>();
        dropNumber = hand.GetComponent<DropNumber>();
        handPicture = hand.GetComponent<SpriteRenderer>();
        handColor = handPicture.color;

        // the tip is the right edge of the Beak picture
        Bounds beak = transform.Find("Beak").GetComponent<SpriteRenderer>().bounds;
        beakTip = transform.InverseTransformPoint(new Vector3(beak.max.x, beak.center.y, 0f));
    }

    void Update()
    {
        // left click or space = pick the letter
        if (Mouse.current.leftButton.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame) clickTime = Time.time;
    }

    // ---------- RUNS AGAIN AND AGAIN ----------

    void FixedUpdate()
    {
        if (heldLetter == null) TryCatch();   // empty beak: look for a letter
        else if (HandHitsHer()) LoseLetter(); // the minute hand hit her
        else TryPutBack();                    // is an empty grey letter near?
    }

    // ---------- 1. CATCH: only the ONE letter closest to the beak tip ----------

    void TryCatch()
    {
        if (!birdSwing.playerStarted) return; // wait until I press an arrow key
        if (Time.time < canCatchTime) return; // wait a moment after the last letter

        Vector2 tip = transform.TransformPoint(beakTip);
        Collider2D closest = null;
        float smallestDistance = 100f;

        // look at everything that touches a small circle on the beak tip
        foreach (Collider2D thing in Physics2D.OverlapCircleAll(tip, beakSize, LayerMask.GetMask("Letters")))
        {
            Rigidbody2D letter = thing.attachedRigidbody;
            if (letter.bodyType != RigidbodyType2D.Dynamic) continue; // it has not fallen
            if (!dropNumber.CanCatch(letter)) continue;               // it fell just now

            float distance = Vector2.Distance(letter.position, tip);
            if (distance < smallestDistance)
            {
                smallestDistance = distance;
                closest = thing;
            }
        }

        // in this scene she picks it only when the player clicks
        if (clickToCatch && Time.time > clickTime + 0.2f) return;

        if (closest != null) Catch(closest, tip);
    }

    void Catch(Collider2D shape, Vector2 tip)
    {
        letterShape = shape;
        heldLetter = shape.attachedRigidbody;
        handCanHit = false;

        normalGravity = heldLetter.gravityScale;
        normalMass = heldLetter.mass;
        heldLetter.gravityScale = 0f;  // light, so she does not sink
        heldLetter.mass = 0.2f;
        letterShape.isTrigger = true;  // it does not hit the wall now

        // put the top of the letter on the tip of her beak
        Vector2 letterTop = new Vector2(0f, 1.2f);
        Vector2 hang = transform.up * letterTop.y * heldLetter.transform.lossyScale.y;
        heldLetter.linearVelocity = Vector2.zero;
        heldLetter.angularVelocity = 0f;
        heldLetter.rotation = bird.rotation; // it turns together with her
        heldLetter.position = tip - hang;

        // glue it there
        glue = heldLetter.gameObject.AddComponent<FixedJoint2D>();
        glue.autoConfigureConnectedAnchor = false;
        glue.connectedBody = bird;
        glue.anchor = letterTop;
        glue.connectedAnchor = beakTip;

        clickTime = -1f;
        if (juice != null) // new colour and a little jump
        {
            juice.picked = heldLetter;
            juice.Pop(heldLetter);
        }

        birdSwing.NumberCaught(); // she moves more slowly and steadily now
        if (catchSound != null) catchSound.Play(); // she caught a letter
        if (chirpSound != null) chirpSound.Play(); // start chirping
    }

    // ---------- 2. THE MINUTE HAND ----------

    // the hand cannot touch her while the doors close, or at 12 o'clock
    bool HandIsOn() { return minuteHand.enabled && !dropNumber.alarmOn; }

    void ShowLines(Vector2 from) // 3 lines at the spot where they touch
    {
        if (hitLines == null) return; // no lines in this scene
        Vector2 spot = minuteHand.ClosestPoint(from);
        hitLines.transform.position = new Vector3(spot.x, spot.y, hitLines.transform.position.z);
        if (bird.position != spot) hitLines.transform.up = bird.position - spot; // from the hand to her
        hitLines.Play();
    }

    bool HandHitsHer()
    {
        if (!HandIsOn()) return false;

        bool touching = letterShape.Distance(minuteHand).isOverlapped
                     || birdShape.Distance(minuteHand).isOverlapped;

        if (!touching) handCanHit = true; // she is away from the hand, so now it can hit her

        // only count it when the letter is inside the clock
        bool insideClock = Vector2.Distance(heldLetter.position, greyNumbers.position) < 2.6f;
        return touching && handCanHit && insideClock;
    }

    void LoseLetter() // the letter falls again
    {
        ShowHit(); // show the player that the hand hit her

        Rigidbody2D letter = heldLetter;
        DropIt();
        if (dropNumber.houseWall != null) dropNumber.ThrowOut(letter); // NumbersGoOutside scene: it jumps out
    }

    // the letter falls out of her beak (CuckooTrip uses this too, when the string pulls her home)
    public void DropIt()
    {
        if (heldLetter == null) return; // her beak is empty
        heldLetter.gravityScale = normalGravity;
        heldLetter.mass = normalMass;
        letterShape.isTrigger = false; // it bounces on the wall again
        LetGo();
    }

    void ShowHit() // a sound and a red minute hand and 3 lines
    {
        if (hitSound == null) return; // not used in this scene, so stop here
        hitSound.Play();              // tonk!

        ShowLines(heldLetter.position);

        // the minute hand is red for a short moment
        handPicture.color = Color.red;
        Invoke(nameof(HandNormal), 0.25f);
    }

    void HandNormal() // back to its normal colour
    {
        handPicture.color = handColor;
    }

    // ---------- 3. PUT IT BACK ----------

    void TryPutBack()
    {
        Sprite myShape = heldLetter.GetComponent<SpriteRenderer>().sprite;
        SpriteRenderer closest = null;
        float smallestDistance = placeDistance;

        foreach (SpriteRenderer grey in greyNumbers.GetComponentsInChildren<SpriteRenderer>())
        {
            if (grey.sprite != myShape) continue; // I goes on I, V on V, X on X

            float distance = Vector2.Distance(heldLetter.position, grey.transform.position);
            if (distance > smallestDistance) continue;       // too far
            if (!IsEmpty(grey.transform.position)) continue; // a letter is already there

            smallestDistance = distance;
            closest = grey;
        }
        if (closest == null) return; // no empty place is near

        // in this scene she puts it back only when the player clicks
        if (clickToCatch && Time.time > clickTime + 0.2f) return;
        clickTime = -1f;

        PutBack(closest.transform.position);
    }

    // is no dark letter sitting there?
    bool IsEmpty(Vector3 place)
    {
        foreach (Rigidbody2D letter in romanNumbers.GetComponentsInChildren<Rigidbody2D>())
        {
            bool still = letter.bodyType == RigidbodyType2D.Static;
            if (still && Vector2.Distance(letter.transform.position, place) < 0.05f) return false;
        }
        return true;
    }

    void PutBack(Vector3 place)
    {
        heldLetter.bodyType = RigidbodyType2D.Static;
        heldLetter.transform.position = new Vector3(place.x, place.y, heldLetter.transform.position.z);
        heldLetter.transform.rotation = Quaternion.identity; // stand straight
        heldLetter.simulated = false; // it stays there, the hand cannot drop it again

        // tell the player: it is in!
        if (placeSound != null) placeSound.Play();
        if (juice != null) juice.Pop(heldLetter);
        if (placeBurst != null)
        {
            placeBurst.transform.position = new Vector3(place.x, place.y, placeBurst.transform.position.z);
            placeBurst.Play();
        }
        LetGo();
    }

    // ---------- HER BEAK IS EMPTY AGAIN ----------

    void LetGo()
    {
        glue.enabled = false; // let go right now
        Destroy(glue);
        heldLetter = null;
        if (juice != null) juice.picked = null;
        canCatchTime = Time.time + 0.6f; // wait a moment, so another letter does not stick at once
        birdSwing.NumberGone();
        if (chirpSound != null) chirpSound.Stop(); // her beak is empty, stop chirping
    }
}
