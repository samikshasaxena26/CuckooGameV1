using UnityEngine;

// This script is on 12Number, 3Number, 6Number and 9Number_0. The number falls, gets caught, drops, and goes in its hole.
public class CatchNumber : MonoBehaviour
{
    public BirdSwing birdSpring;   //the BirdSpring object
    public float startPush = 3f;   //push to the side when the game starts
    public float upPush = 0f;      //push upwards when it falls off the clock (the 6 needs it, it is already at the bottom)
    public float hangBelow = 0.8f; //how far below the bird the 12 hangs
    public ParticleSystem confetti; //the confetti burst
    public string holeName = "BlankHole"; //the name of this number's own hole
    public bool waitForHand = false; //tick this if the number must stay on the clock until the minute hand touches it
    public CatchNumber nextNumber;   //the number that falls after this one (leave empty if this is the last)

    Rigidbody2D number;
    Collider2D numberShape;     //the round shape of the 12
    Collider2D minuteHand;      //the shape of the minute hand
    bool handCanHit = false;    //the hand cannot hit the ball when it starts
    FixedJoint2D glue; //Fixed joint is the joint which sticks the bird to 12
    Vector2 glueSpot;       //where on the bird the 12 is stuck
    float hangSpot; //how far below her it should end up adjusted to the bird's size
    float canCatchTime = 0f; //
    float normalMass;
    float normalGravity;

    bool caught = false; //when the game starts the bird hasn't caught the 12
    bool inHole = false; //and the 12 is not back in its hole
    bool waiting = false; //is it still sitting on the clock?
    bool myTurn = false;  //is the number before it already home?

    void Start()
    {
        number = GetComponent<Rigidbody2D>();
        normalMass = number.mass;
        normalGravity = number.gravityScale;

        glue = GetComponent<FixedJoint2D>();
        if (glue == null) glue = gameObject.AddComponent<FixedJoint2D>();
        glue.enabled = false; //no glue yet

        numberShape = GetComponent<Collider2D>();
        minuteHand = GameObject.Find("MinuteHand").GetComponent<Collider2D>();
        LetHandHit(false); //in the beginning the hand passes over the 12, so it bounces freely

        if (waitForHand) //stay on the clock for now
        {
            waiting = true;
            number.bodyType = RigidbodyType2D.Static; //it cannot move
            numberShape.isTrigger = true;             //other things can pass over it
        }
        else number.linearVelocity = new Vector2(startPush, 0f);
    }

    public void MyTurn() { myTurn = true; } //the number before this one calls this when it is home

    void Fall() //the minute hand touched it, so it falls off the clock
    {
        waiting = false;
        numberShape.isTrigger = false;
        number.bodyType = RigidbodyType2D.Dynamic;
        LetHandHit(false); //the hand passes over it, so it bounces freely
        number.linearVelocity = new Vector2(startPush, upPush);
        canCatchTime = Time.time + 0.6f; //let it fall a little before she can catch it

        SimpleTimer timer = FindAnyObjectByType<SimpleTimer>(FindObjectsInactive.Include);
        if (timer != null) timer.Restart(); //full time again for this number
    }

    void OnTriggerStay2D(Collider2D other) //the 12 is touching the bird or the hole
    {
        if (waiting || inHole || !birdSpring.playerStarted) return; //she can't catch before I press an arrow key
        if (!caught && other.name == "Bird" && Time.time >= canCatchTime) Catch(other);
        else if (caught && other.name == holeName) PutInHole(other);
    }

    void OnCollisionEnter2D(Collision2D hit) { CheckHand(hit); } //the 12 bumped into something hard
    void OnCollisionStay2D(Collision2D hit) { CheckHand(hit); }  //the 12 is still touching it

    void CheckHand(Collision2D hit)
    {
        if (caught && hit.gameObject.name == "MinuteHand") Drop();
    }

    void LetHandHit(bool yes) //switch the hand's hit on or off, only for the 12
    {
        handCanHit = yes;
        Physics2D.IgnoreCollision(numberShape, minuteHand, !yes);
    }

    void FixedUpdate()
    {
        if (waiting) //still on the clock: fall when it is my turn and the hand touches me
        {
            if (myTurn && numberShape.Distance(minuteHand).isOverlapped) Fall();
            return;
        }

        if (!caught) return;

        //she is holding the 12, so now the hand can hit it (but wait if the hand is on top of it at this moment)
        if (!handCanHit && !numberShape.Distance(minuteHand).isOverlapped) LetHandHit(true);

        //the 12 slides to hang just below her
        glueSpot = Vector2.MoveTowards(glueSpot, new Vector2(0f, -hangSpot), 3f * Time.fixedDeltaTime);
        glue.connectedAnchor = glueSpot;
    }

    void Catch(Collider2D bird)
    {
        caught = true;
        number.gravityScale = 0f; //light, so the bird does not sink
        number.mass = 0.2f;

        hangSpot = hangBelow / bird.transform.lossyScale.y;
        glueSpot = bird.transform.InverseTransformPoint(number.position); //stick it where they touched
        glue.autoConfigureConnectedAnchor = false;
        glue.anchor = Vector2.zero;
        glue.connectedAnchor = glueSpot;
        glue.connectedBody = bird.attachedRigidbody;
        glue.enabled = true;

        birdSpring.NumberCaught();
    }

    void Drop() //the minute hand hit it, so it falls like normal
    {
        caught = false;
        glue.enabled = false;
        number.gravityScale = normalGravity;
        number.mass = normalMass;
        LetHandHit(false); //it is loose again, so it bounces freely
        canCatchTime = Time.time + 0.6f; //wait a moment before she can catch it again

        birdSpring.NumberGone();
    }

    void PutInHole(Collider2D hole) //the 12 is home
    {
        caught = false;
        inHole = true;
        Destroy(glue); //take the glue away, so the bird is free

        number.linearVelocity = Vector2.zero;
        number.angularVelocity = 0f;
        number.bodyType = RigidbodyType2D.Static;     //it stays there
        GetComponent<Collider2D>().enabled = false;   //the minute hand can pass over it
        transform.position = new Vector3(hole.transform.position.x, hole.transform.position.y, transform.position.z);
        transform.rotation = Quaternion.identity;

        birdSpring.NumberGone();
        if (confetti != null) //the number is home, so celebrate!
        {
            Vector3 spot = transform.position;
            confetti.transform.position = new Vector3(spot.x, spot.y, confetti.transform.position.z); //burst from this hole
            confetti.Play();
        }

        SimpleTimer timer = FindAnyObjectByType<SimpleTimer>(); //find the timer
        if (timer != null) timer.enabled = false; //stop it, so Game Over does not come

        if (nextNumber != null) nextNumber.MyTurn(); //now the next number can fall
    }
}
