using System.Collections;         // for things that happen one after another
using System.Collections.Generic; // lets me use a Dictionary
using UnityEngine;                // lets me use Unity's tools

// This script is on MinuteHand.
// When the two hands make 90 degrees, the number near the minute hand falls.
// There are never more than 4 loose letters. Number 12 falls last, at 12 o'clock.
public class DropNumber : MonoBehaviour
{
    // ---------- BOXES I SEE IN THE INSPECTOR ----------

    public Transform hourHand;     // drag HourHand here
    public Transform romanNumbers; // drag RomanNumbers here
    public Transform number12;     // drag number_12 here, it falls last
    public float pushPower = 5f;   // how strongly a letter jumps to the other side
    public int maxLetters = 4;     // never more loose letters than this
    public float nearAngle = 45f;  // a number falls only if the minute hand is this near
    public float catchDelay = 2f;  // the bird must wait this many seconds after a letter falls
    public float fastClock = 4f;   // how many times faster the clock runs when no letter is loose (1 = never faster)
    public ParticleSystem confetti; // drag Confetti here, it bursts when number 12 is back

    public AudioSource newYearSound; // drag the New Year sound object here
    public AudioSource yaySound;     // drag YaySound here. It plays first, then Happy New Year comes
    public float yaySeconds = 1.4f;  // how long to wait for the yay
    public CuckooTrip cuckooTrip;    // drag SpringLine here. At the end she comes out like a cuckoo

    public GameObject newYearText;   // drag HappyNewYearText here, it shows at the end

    public bool fallWhenHandsMeet = false; // tick: the number under the hour hand falls when the minute hand reaches it
    public AudioSource fallSound;          // boing when a number falls

    public Collider2D house; // only for the OutsideClock scene. Empty = numbers stay inside the clock

    // only for the NumbersGoOutside scene: a letter hit by the minute hand jumps out. Empty = it stays inside
    public Collider2D houseWall;
    HashSet<Rigidbody2D> outside = new HashSet<Rigidbody2D>(); // the letters that jumped out

    public ShapeClock shapeClock; // only for the ShapeClock scene: it decides which number falls

    [HideInInspector] public bool alarmOn = false; // DoorAlarm changes this when the doors must close

    // ---------- THINGS THE SCRIPT REMEMBERS ----------

    bool dropped = false;    // did a number already fall for this 90 degrees?
    [HideInInspector] public bool itIsTwelve = false; // did the clock reach 12:00?
    [HideInInspector] public bool finished = false;   // did number 12 fall?
    bool celebrated = false; // did the confetti burst?
    float clockSpeed = 1f;   // 0 = stopped, 1 = normal, 4 = fast

    // a list that remembers at what time each letter fell
    Dictionary<Rigidbody2D, float> fallTime = new Dictionary<Rigidbody2D, float>();

    // ---------- WHEN THE GAME STARTS ----------

    void Start()
    {
        if (houseWall == null) return;

        // the letters inside the clock must not feel the wall of the house
        foreach (Collider2D letter in romanNumbers.GetComponentsInChildren<Collider2D>())
        {
            letter.excludeLayers = 1 << houseWall.gameObject.layer;
        }
    }

    // ---------- RUNS AGAIN AND AGAIN, about 50 times a second ----------

    void FixedUpdate()
    {
        KeepBouncing();       // push the slow letters at the bottom

        if (finished) // number 12 already fell
        {
            // no loose letters means number 12 is back in its place: celebrate once!
            if (LooseLetters() == 0 && !celebrated)
            {
                celebrated = true;
                StartCoroutine(TheEnd());
            }
            return; // nothing else falls, so stop here
        }

        // are both hands pointing up? then it is 12:00
        bool minuteUp = Vector2.Angle(transform.up, Vector2.up) < 3f;
        bool hourUp = Vector2.Angle(hourHand.up, Vector2.up) < 3f;
        if (minuteUp && hourUp && !itIsTwelve)
        {
            itIsTwelve = true;
            MoveClock(false);                              // the clock stops at 12
            GetComponent<Collider2D>().enabled = false;    // the hand cannot hit her now
        }

        if (itIsTwelve)
        {
            LastNumber();
            return;
        }

        if (alarmOn) // the hands make a straight line, so the clock stops
        {
            MoveClock(false);
            return;
        }

        MoveClock(true); // normal speed, or fast if no letter is loose

        if (shapeClock != null) // ShapeClock scene
        {
            shapeClock.HandMoves();
            return;
        }

        // how far the angle between the hands is from 90 (or from 0, if they must meet)
        float angle = Vector2.Angle(transform.up, hourHand.up);
        float awayFrom90 = fallWhenHandsMeet ? angle : Mathf.Abs(angle - 90f);

        // it is 90 now, and nothing fell yet
        if (awayFrom90 < 2f && !dropped)
        {
            // the number of this hour (at 5:27 it is 5), or the nearest number in my other scenes
            Transform number = fallWhenHandsMeet ? HourNumber() : FindNearest(nearAngle, true);
            bool mustWait = fallWhenHandsMeet ? number != null : FindNearest(nearAngle, false) != null;

            if (number != null && HasRoom(number)) // there is room, so it falls
            {
                Drop(number);
                dropped = true;
                MoveClock(true);
            }
            else if (mustWait) // a number is near, but there is no room
            {
                MoveClock(false); // the clock waits until she puts some letters back
            }
            else dropped = true; // no number is near the hand, so nothing falls
        }

        // the hands moved away from 90, so get ready for the next one
        if (awayFrom90 > 5f) dropped = false;
    }

    // the end, one thing after another: cuckoo, yay, Happy New Year
    IEnumerator TheEnd()
    {
        if (cuckooTrip != null) yield return cuckooTrip.Cuckoo();
        if (yaySound != null)
        {
            yaySound.Play(); // yaaay!
            yield return new WaitForSeconds(yaySeconds);
        }
        confetti.Play();
        HappyNewYear();
    }

    void HappyNewYear()
    {
        if (newYearSound != null) newYearSound.Play(); // happy new year!
        if (newYearText != null) newYearText.SetActive(true); // show the text
    }

    // ---------- 12 O'CLOCK: THE LAST NUMBER ----------

    void LastNumber()
    {
        if (shapeClock != null) // ShapeClock scene: the whole clock must be complete at 12
        {
            if (LooseLetters() == 0) finished = true;
            shapeClock.AtTwelve(); // no more bar, only the text
            return;
        }

        // is any other number still waiting? then it falls first
        if (!fallWhenHandsMeet && FindNearest(360f, false) != null)
        {
            Transform number = FindNearest(360f, true);
            if (number != null) Drop(number);
            return;
        }

        // 11 has not fallen yet, so it falls first (when there is room)
        Transform eleven = romanNumbers.Find("number_11");
        if (fallWhenHandsMeet && StillOnClock(eleven))
        {
            if (HasRoom(eleven)) Drop(eleven);
            return;
        }

        // every other letter is back, so now 12 falls
        if (LooseLetters() == 0)
        {
            finished = true;
            Drop(number12);
        }
    }

    // ---------- WHICH HOUR IS IT NOW? ----------

    Transform HourNumber()
    {
        // the hour hand moves 30 degrees in one hour, so 150 degrees = 5 o'clock
        float turned = Mathf.Repeat(-hourHand.eulerAngles.z, 360f);
        int hour = Mathf.FloorToInt(turned / 30f);

        Transform number = romanNumbers.Find("number_" + hour);
        if (number == null || !StillOnClock(number)) return null; // it already fell
        return number;
    }

    // ---------- START OR STOP THE CLOCK ----------

    void MoveClock(bool move)
    {
        float speed = 0f;                               // 0 means the clock stops
        if (move)
        {
            speed = 1f;                                 // normal speed
            if (LooseLetters() == 0) speed = fastClock; // nothing to catch, so go fast
        }

        if (clockSpeed == speed) return; // it already has this speed
        clockSpeed = speed;
        SetHand(transform);              // change the minute hand
        SetHand(hourHand);               // change the hour hand
    }

    void SetHand(Transform hand)
    {
        HingeJoint2D hinge = hand.GetComponent<HingeJoint2D>();
        JointMotor2D handMotor = hinge.motor;

        // the speed from the Inspector, times 0, 1 or 4
        handMotor.motorSpeed = hand.GetComponent<ChangemotorSpeed>().myMotorSpeed * clockSpeed;
        hinge.motor = handMotor;
    }

    // ---------- HOW MANY LETTERS ARE LOOSE? ----------

    public int LooseLetters() // public, so DoorAlarm can ask too
    {
        int loose = 0; // start counting from 0
        foreach (Rigidbody2D letter in romanNumbers.GetComponentsInChildren<Rigidbody2D>())
        {
            // Dynamic means it is loose, and loose++ means add 1
            if (letter.bodyType == RigidbodyType2D.Dynamic) loose++;
        }
        return loose;
    }

    // ---------- IS THERE ROOM FOR THIS NUMBER? (answers yes or no) ----------

    bool HasRoom(Transform numberBox)
    {
        int newLetters = numberBox.GetComponentsInChildren<Rigidbody2D>().Length;
        return LooseLetters() + newLetters <= maxLetters;
    }

    // ---------- IS THIS NUMBER STILL ON THE CLOCK? (answers yes or no) ----------

    bool StillOnClock(Transform numberBox)
    {
        foreach (Rigidbody2D letter in numberBox.GetComponentsInChildren<Rigidbody2D>())
        {
            if (letter.bodyType != RigidbodyType2D.Static) return false; // this letter is loose
            if (!letter.simulated) return false; // the bird already put it back, so it fell before
        }
        return true; // no letter has fallen yet
    }

    // ---------- FIND THE NUMBER NEAREST TO THE MINUTE HAND ----------
    // biggestGap: how far it may be.  mustFit: skip the numbers that make more than 4 letters

    Transform FindNearest(float biggestGap, bool mustFit)
    {
        Transform nearest = null;       // nothing found yet
        float smallestGap = biggestGap; // it must be closer than this

        // look at every number, one by one ("continue" means skip to the next)
        foreach (Transform numberBox in romanNumbers)
        {
            if (!numberBox.gameObject.activeSelf) continue;  // skip the spare Letters
            if (numberBox == number12) continue;             // skip 12, it falls last
            if (!StillOnClock(numberBox)) continue;          // skip it, it already fell
            if (mustFit && !HasRoom(numberBox)) continue;    // skip it, there is no room

            foreach (Rigidbody2D letter in numberBox.GetComponentsInChildren<Rigidbody2D>())
            {
                // the direction from the middle of the clock to this letter
                Vector2 direction = letter.transform.position - romanNumbers.position;

                // how far this letter is from where the minute hand points
                float gap = Vector2.Angle(transform.up, direction);
                if (gap < smallestGap)
                {
                    smallestGap = gap;   // remember the smaller gap
                    nearest = numberBox; // remember this number
                }
            }
        }
        return nearest; // give back the closest number
    }

    // ---------- MAKE A NUMBER FALL ----------

    void Drop(Transform numberBox)
    {
        if (fallSound != null) fallSound.Play(); // boing!
        foreach (Rigidbody2D letter in numberBox.GetComponentsInChildren<Rigidbody2D>())
        {
            letter.bodyType = RigidbodyType2D.Dynamic;          // Static to Dynamic, so it can fall
            letter.angularVelocity = Random.Range(-200f, 200f); // spin it left or right
            fallTime[letter] = Time.time;                       // remember when it fell
            if (house != null) PushOutside(letter);             // OutsideClock scene: jump out of the clock
            else PushAcross(letter);                            // other scenes: push it to the other side
        }
    }

    // one letter falls (ShapeClock calls this)
    public void DropLetter(Rigidbody2D letter)
    {
        letter.simulated = true; // she put it back before, so wake it up
        letter.bodyType = RigidbodyType2D.Dynamic;
        letter.GetComponent<Collider2D>().isTrigger = false;
        letter.angularVelocity = Random.Range(-200f, 200f);
        fallTime[letter] = Time.time;
        if (houseWall != null) // it was outside before, but now it is inside again
        {
            outside.Remove(letter);
            letter.GetComponent<Collider2D>().excludeLayers = 1 << houseWall.gameObject.layer;
        }
        PushAcross(letter);
    }

    // ---------- CAN THE BIRD CATCH THIS LETTER NOW? (CatchLetter asks this) ----------

    public bool CanCatch(Rigidbody2D letter)
    {
        if (!fallTime.ContainsKey(letter)) return false;    // it never fell
        return Time.time > fallTime[letter] + catchDelay;   // it had time to fly away from her
    }

    // ---------- PUSH A LETTER TO THE OTHER SIDE OF THE CLOCK ----------

    void PushAcross(Rigidbody2D letter)
    {
        // the direction from the letter to the middle of the clock
        Vector2 toCentre = romanNumbers.position - letter.transform.position;

        // a small random push to the side, so the letters spread out
        Vector2 littleSide = new Vector2(Random.Range(-1.5f, 1.5f), 0f);

        // "normalized" keeps only the direction, and pushPower gives the speed
        letter.linearVelocity = toCentre.normalized * pushPower + littleSide;
    }

    // ---------- KEEP THE LETTERS BOUNCING ----------

    void KeepBouncing()
    {
        foreach (Rigidbody2D letter in romanNumbers.GetComponentsInChildren<Rigidbody2D>())
        {
            if (letter.bodyType != RigidbodyType2D.Dynamic) continue; // skip it, it is not loose
            if (letter.gravityScale == 0f) continue;                  // skip it, the bird is holding it

            if (house != null) { KeepOutside(letter, house); continue; } // OutsideClock scene
            if (outside.Contains(letter)) // the hand threw it out
            {
                KeepOutside(letter, houseWall);
                if (shapeClock != null) KeepOnScreen(letter);
                continue;
            }

            bool atBottom = letter.transform.position.y < romanNumbers.position.y - 1.5f;
            bool slow = letter.linearVelocity.magnitude < 3f;
            if (atBottom && slow) PushAcross(letter); // at the bottom and slow, so push it again
        }
    }

    // ---------- A LETTER NEVER LEAVES THE SCREEN ----------

    void KeepOnScreen(Rigidbody2D letter)
    {
        Vector2 place = letter.position;
        Vector2 speed = letter.linearVelocity;

        // too far left, right, down or up: turn around
        if (place.x < -7.3f) speed.x = Mathf.Abs(speed.x);
        if (place.x > 7.3f) speed.x = -Mathf.Abs(speed.x);
        if (place.y < -0.4f) speed.y = Mathf.Max(5f, Mathf.Abs(speed.y));
        if (place.y > 8.7f) speed.y = -Mathf.Abs(speed.y);

        // and put it back inside the screen
        Vector2 inside = new Vector2(Mathf.Clamp(place.x, -7.3f, 7.3f), Mathf.Clamp(place.y, -0.4f, 8.7f));
        if (inside == place) return; // it is fine
        letter.position = inside;
        letter.linearVelocity = speed;
    }

    // ---------- THE MINUTE HAND THROWS A LETTER OUT (CatchLetter calls this) ----------

    // did the hand throw this letter out? (ShapeClock asks this)
    public bool IsOutside(Rigidbody2D letter) { return outside.Contains(letter); }

    public void ThrowOut(Rigidbody2D letter)
    {
        outside.Add(letter);              // remember that this one is outside
        fallTime[letter] = Time.time;     // she cannot catch it at once
        PushOutside(letter);              // jump!
        letter.angularVelocity = Random.Range(-400f, 400f); // spin

        // from now on it feels the wall, so it cannot come back in by itself
        letter.GetComponent<Collider2D>().excludeLayers = 0;
    }

    // ---------- KEEP LETTERS OUTSIDE THE HOUSE ----------

    // jump out of the clock, to the nearer side
    void PushOutside(Rigidbody2D letter)
    {
        float side = letter.position.x < 0f ? -1f : 1f;            // left or right
        letter.GetComponent<Collider2D>().isTrigger = true;        // it can pass through the house now
        letter.linearVelocity = new Vector2(side * Random.Range(5f, 7f), Random.Range(3.5f, 5.5f));
    }

    // keep the letter outside, bouncing
    void KeepOutside(Rigidbody2D letter, Collider2D wall)
    {
        Collider2D shape = letter.GetComponent<Collider2D>();

        // it left the house, so now the house is solid for it
        if (shape.isTrigger && !shape.Distance(wall).isOverlapped) shape.isTrigger = false;

        // it fell inside the house (the hand hit the bird), so jump out again
        if (!shape.isTrigger && wall.OverlapPoint(letter.position)) PushOutside(letter);

        // it is slow at the bottom, so jump up again
        if (letter.position.y < 0.3f && letter.linearVelocity.magnitude < 3f)
        {
            letter.linearVelocity = new Vector2(Random.Range(-3f, 3f), Random.Range(5f, 6.5f));
        }
    }
}
