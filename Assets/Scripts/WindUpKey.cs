using UnityEngine;

// This script is on WindUpKey, in the white hole.
// When the alarm rings, the bird goes in and turns in circles to charge the gear.
// The gear turns the wrong way by itself. She must force it the other way (clockwise).
public class WindUpKey : MonoBehaviour
{
    public BirdSwing birdSwing;
    public Transform gear;             // the gear picture
    public Transform minuteHand;
    public Transform hourHand;
    public Transform clockMiddle;      // the hands turn around this point
    public int circlesNeeded = 2;      // how many times the hands go round (whole numbers only)
    public float gearForce = 150f;     // how fast the gear turns the wrong way (bigger = harder)
    public float homeSize = 1.1f;      // how near the hole she must be to go in
    public AudioSource chargeSound;    // click click click
    public AudioSource readySound;     // the key is charged!
    public Color emptyColor = new Color(0.05f, 0.44f, 0.44f);
    public Color fullColor = new Color(1f, 0.54f, 0f);

    [HideInInspector] public bool charged = false; // is she safe?

    float charge = 0f;     // 0 = empty, 1 = full
    float shown = 0f;      // follows the charge smoothly, this is what I see
    float gearTurn = 0f;   // where the gear should be
    float gearShown = 0f;  // follows it smoothly
    int clicks = 0;
    Vector2 moveBefore;
    Vector3 gearPlace;

    // where the hands were when the alarm started
    Vector3 minutePlace, hourPlace;
    Quaternion minuteTurn, hourTurn;

    public void Begin() // the alarm starts
    {
        gameObject.SetActive(true);
        charged = false;
        charge = 0f;
        shown = 0f;
        clicks = 0;
        moveBefore = Vector2.zero;
        gearPlace = gear.localPosition;

        minutePlace = minuteHand.position;
        minuteTurn = minuteHand.rotation;
        hourPlace = hourHand.position;
        hourTurn = hourHand.rotation;
        HandsArePhysics(false); // now I turn the hands, not the motor
        Show();
    }

    public void End() // everything is over, she can fly again
    {
        if (!gameObject.activeSelf) return; // it ended already
        TurnHands(0f);                      // the hands are back at the right time
        HandsArePhysics(true);
        gear.localPosition = gearPlace;
        birdSwing.inHole = false;
        gameObject.SetActive(false);
    }

    void Update()
    {
        if (!charged) Charge();
        shown = Mathf.MoveTowards(shown, charge, 2f * Time.deltaTime);
        Show();
    }

    void Charge()
    {
        // she is near the hole, so she goes in
        Vector2 hole = transform.position;
        if (Vector2.Distance(birdSwing.BirdPlace(), hole) < homeSize)
        {
            birdSwing.inHole = true;
            birdSwing.hole = hole;
        }

        // how much did the player turn? (mouse circles, or arrow keys one after another)
        // clockwise is plus, the wrong way is minus
        float turned = 0f;
        Vector2 move = birdSwing.steer;
        if (birdSwing.inHole && move.magnitude > 0.15f)
        {
            if (moveBefore != Vector2.zero) turned = -Vector2.SignedAngle(moveBefore, move);
            if (Mathf.Abs(turned) > 100f) turned = 0f; // that is not a circle, just left and right
            moveBefore = move;
        }

        // the gear turns the wrong way all the time, and stronger when it is fuller
        float wrongWay = gearForce * (1f + 0.7f * charge) * Time.deltaTime;

        // her push minus the gear's push: who is winning?
        float result = turned - wrongWay;
        gearTurn += result;
        charge = Mathf.Clamp01(charge + result / (360f * circlesNeeded));

        // the gear shakes, because it is hard work
        Vector2 shake = Random.insideUnitCircle * 0.04f * charge;
        gear.localPosition = gearPlace + (Vector3)shake;

        // click, higher and higher
        int clicksNow = Mathf.FloorToInt(charge * 14f);
        if (clicksNow > clicks)
        {
            chargeSound.pitch = 0.8f + charge * 0.7f;
            chargeSound.Play();
        }
        clicks = clicksNow;

        if (charge >= 1f)
        {
            charged = true;
            gear.localPosition = gearPlace;
            readySound.Play();
        }
    }

    void Show() // turn the gear and the hands, and colour the gear
    {
        float angle = shown * 360f * circlesNeeded;
        gearShown = Mathf.Lerp(gearShown, gearTurn, 12f * Time.deltaTime);
        gear.localRotation = Quaternion.Euler(0f, 0f, -gearShown);
        gear.GetComponent<SpriteRenderer>().color = Color.Lerp(emptyColor, fullColor, shown);
        TurnHands(angle);
    }

    // both hands turn together around the middle. After whole circles they show the right time again
    void TurnHands(float angle)
    {
        Quaternion turn = Quaternion.Euler(0f, 0f, -angle);
        Vector3 middle = clockMiddle.position;
        minuteHand.SetPositionAndRotation(middle + turn * (minutePlace - middle), turn * minuteTurn);
        hourHand.SetPositionAndRotation(middle + turn * (hourPlace - middle), turn * hourTurn);
    }

    void HandsArePhysics(bool on)
    {
        minuteHand.GetComponent<Rigidbody2D>().simulated = on;
        hourHand.GetComponent<Rigidbody2D>().simulated = on;
    }
}
