using TMPro;       // for the text
using UnityEngine; // lets me use Unity's tools

// This script is on HutDetails.
// When the two hands make a straight line, the clock stops, 3 2 1 comes, and the doors slide closed.
public class DoorAlarm : MonoBehaviour
{
    // ---------- BOXES I SEE IN THE INSPECTOR ----------

    public Transform doorLeft;
    public Transform doorRight;
    public Transform minuteHand;
    public Transform hourHand;
    public Rigidbody2D bird;
    public TMP_Text doorText;       // shows 3, 2, 1
    public AudioSource alarmSound;  // empty for now, I will add my alarm here
    public AudioSource doorSound;   // when the doors close
    public AudioSource loseSound;   // do do do do do, when she loses a ball
    public WindUpKey windUpKey;     // the gear she must charge (empty = she only has to be home)
    public GameObject[] balls;      // her lives (later I can change them to feathers)
    public GameObject endScreen;    // the Game Over screen
    public float flyHomeTime = 10f; // seconds to fly home when letters are floating
    public float shortTime = 3f;    // seconds to fly home when no letter is floating
    public float closedTime = 2f;   // how many seconds the doors stay closed
    public float doorSpeed = 4f;    // how fast the doors slide

    // ---------- WHERE THE DOORS GO (left door uses minus) ----------

    float openPlace = 1.15f;    // open: at the side
    float closedPlace = 0.385f; // closed: in the middle

    // ---------- THINGS THE SCRIPT REMEMBERS ----------

    float timer = 0f;         // counts down to 0, then everything is normal again
    bool alreadyRang = false; // did it ring for this straight line?
    bool doorsClosed = false; // are the doors closed now?
    int ballsLeft;            // how many lives she has now

    void Start()
    {
        ballsLeft = balls.Length; // she starts with all her balls
        endScreen.SetActive(false); // hide the Game Over screen
    }

    void Update()
    {
        // 1. is it a straight line? (180 degrees between the hands)
        float angle = Vector2.Angle(minuteHand.up, hourHand.up);
        if (angle > 177f && !alreadyRang)
        {
            alreadyRang = true;                 // ring only once for this line

            // are any letters floating? then she gets the long time, if not the short time
            int floating = minuteHand.GetComponent<DropNumber>().LooseLetters();
            float flyTime = floating > 0 ? flyHomeTime : shortTime;

            timer = flyTime + closedTime; // start counting down
            if (alarmSound != null) alarmSound.Play(); // play the alarm, if there is one
            if (windUpKey != null) windUpKey.Begin();  // show the gear
        }
        if (angle < 170f) alreadyRang = false;  // the hands moved on, ready for the next line

        // 2. count down
        if (timer > 0f)
        {
            timer -= Time.deltaTime;

            // the key is charged, so she is safe and the doors can close now
            if (windUpKey != null && windUpKey.charged && timer > closedTime)
            {
                timer = closedTime;
                if (alarmSound != null) alarmSound.Stop();
            }
            if (windUpKey != null && timer <= 0f) windUpKey.End(); // the doors open, she can fly again
        }

        // 3. the clock stops while the timer is running
        minuteHand.GetComponent<DropNumber>().alarmOn = timer > 0f;

        // 4. show the seconds (Ceil rounds up, so 2.4 becomes 3)
        if (timer > closedTime) doorText.text = Mathf.Ceil(timer - closedTime).ToString();
        else doorText.text = "";
        if (windUpKey != null && timer > closedTime) // tell the player what to do
        {
            doorText.text += bird.GetComponentInParent<BirdSwing>().inHole ? "<size=60%>\nTurn clockwise!" : "<size=60%>\nGo home!";
        }

        // 5. the doors are closed at the end of the timer
        bool closedBefore = doorsClosed; // remember how the doors were a moment ago
        doorsClosed = timer > 0f && timer <= closedTime;

        // the doors start to close now: if she is not home, she loses a ball
        if (doorsClosed && !closedBefore)
        {
            if (doorSound != null) doorSound.Play();
            if (!BirdIsHome())
            {
                if (windUpKey != null) // the key is not charged, so the door throws her out
                {
                    windUpKey.End();
                    bird.GetComponentInParent<BirdSwing>().KnockOut();
                }
                LoseBall();
            }
        }

        // 6. slide the doors to the middle or to the sides
        float place = doorsClosed ? closedPlace : openPlace;
        SlideDoor(doorLeft, -place);
        SlideDoor(doorRight, place);
    }

    // is the bird inside her house? (answers yes or no)
    bool BirdIsHome()
    {
        if (windUpKey != null) return windUpKey.charged; // she must charge the key
        return bird.position.y > 6f && Mathf.Abs(bird.position.x) < 0.6f;
    }

    // take one ball away (HourTimer uses this too)
    public void LoseBall()
    {
        if (ballsLeft == 0) return;        // no balls left to lose
        ballsLeft--;                       // one less
        if (loseSound != null) loseSound.Play();
        balls[ballsLeft].SetActive(false); // hide that ball

        if (ballsLeft == 0) // that was the last one: Game Over
        {
            endScreen.SetActive(true); // show the Game Over screen
            Time.timeScale = 0f;       // freeze the game
        }
    }

    // move a door a little towards its place (later my animation can replace this)
    void SlideDoor(Transform door, float x)
    {
        Vector3 place = new Vector3(x, door.position.y, door.position.z);
        door.position = Vector3.MoveTowards(door.position, place, doorSpeed * Time.deltaTime);
    }

    // if she is home when the doors are closed, keep her inside
    void FixedUpdate()
    {
        if (doorsClosed && BirdIsHome() && windUpKey == null)
        {
            bird.linearVelocity = Vector2.zero;
            bird.position = new Vector2(0f, 6.45f);
        }
    }
}
