using System.Collections.Generic;
using TMPro; // for the text
using UnityEngine;

// This script is on StrechDial, in the ShapeClock and Final Iteration 1 scenes.
// The white face is a rubber band. Every number holds one corner of it.
// A number falls = its corner lets go, the edge gets straight, and the orange grows.
public class ShapeClock : MonoBehaviour
{
    // ---------- BOXES I SEE IN THE INSPECTOR ----------

    public Transform bird;
    public SpriteRenderer clockDial;   // gives the white colour
    public DropNumber dropNumber;      // drag MinuteHand here
    public Transform hourHand;
    public Transform romanNumbers;
    public Transform greyNumbers;      // the places of the letters
    public GameObject endScreen;       // Game Over
    public AudioSource stretchSound;   // her voice when she pulls the edge
    public AudioSource fallSound;      // boing when a corner lets go
    public AudioSource loseSound;

    public int[] fallsEachHour = { 2, 2, 2, 2, 3, 3, 3, 4 }; // at 4 to 7 o'clock two numbers fall, then three, then four
    public float loseBelow = 0.52f;    // Game Over when less white than this is left (1 = all of it)
    public float dialSize = 2.86f;     // from the middle to a corner
    public float birdSize = 0.65f;     // space around the bird
    public float orangeTop = 2.95f;    // where the orange ends
    public float orangeSide = 3.17f;
    public float handLength = 2.7f;    // the minute hand pushes the edge too

    // ---------- ONLY FOR FINAL ITERATION 1 ----------
    public bool oneByOne = false;      // tick: numbers fall one after another, 4, 5, 6...
    public float shakeSeconds = 1f;    // a number shakes this long before it falls
    public int maxNumbers = 5;         // never more missing numbers than this
    public bool cornersLetGo = true;   // Final Iteration 1: tick. Final Iteration 2: no tick, only the bird stretches the clock
    public int twoFallFrom = 4;        // after this many rotations two numbers fall together, not one
    public TextMeshPro timerText;      // "3 rotations"
    public Transform timerFill;        // the coloured part of the small bar. One bar = one rotation
    public Color goodColor = new Color(0.07f, 0.55f, 0.55f);
    public Color hurryColor = new Color(0.83f, 0.16f, 0.1f);
    public GameObject[] hearts;        // drag the hearts here. One rotation too late = one heart is gone

    [HideInInspector] public float whiteLeft = 1f; // how much white is left

    // ---------- THINGS THE SCRIPT REMEMBERS ----------

    float[] hold = new float[13];      // how strongly corner 1 to 12 holds: 1 = pulled out, 0 = let go
    float[] holdSpeed = new float[13]; // makes the corner wobble like rubber
    float[] full = new float[13];      // how many letters of this number are in place (1 = all)
    int lastNumber = 12;               // the number the minute hand passed last
    int fallen = 3;                    // the number that fell last (3, so the first one is 4)
    int heartsLeft;                    // how many hearts she still has
    int shaking = 0;                   // the number that shakes now (0 = none)
    float shakeLeft = 0f;
    float turned = 0f;                 // how far the minute hand turned (360 = one rotation)
    float[] turnedAtFall = new float[13]; // how far it was when number 1 to 12 fell
    int rotations = 0;                 // how many rotations are done
    int toFall = 0;                    // how many numbers must fall now
    float barSize, barLeft;            // how long the full bar is, and where its left end is
    float angleBefore = 0f;
    float faceSize = 1f;               // 1 = normal, 0 = the white is gone
    bool stretching = false;
    bool gameOver = false;
    Mesh shape;
    List<Vector2> face = new List<Vector2>(); // the edge of the white face, without the bird
    Rigidbody2D[] letters;

    void Start()
    {
        clockDial.enabled = false; // I draw my own face
        shape = new Mesh();
        GetComponent<MeshFilter>().mesh = shape;
        Material paint = new Material(Shader.Find("Sprites/Default"));
        paint.color = clockDial.color;
        GetComponent<MeshRenderer>().material = paint;

        letters = romanNumbers.GetComponentsInChildren<Rigidbody2D>();
        for (int n = 1; n <= 12; n++) { hold[n] = 1f; full[n] = 1f; } // every corner holds
        FindFace();

        if (!oneByOne) return;
        heartsLeft = hearts.Length;
        angleBefore = dropNumber.transform.eulerAngles.z;
        barSize = timerFill.localScale.x;
        barLeft = timerFill.localPosition.x - barSize / 2f;
        ShowRotations();
    }

    // ---------- WHICH NUMBERS FALL (DropNumber asks this again and again) ----------

    public void HandMoves()
    {
        if (oneByOne) { OneByOne(); return; } // Final Iteration 1

        // which number did the minute hand reach?
        int number = Mathf.FloorToInt(Mathf.Repeat(-dropNumber.transform.eulerAngles.z, 360f) / 30f);
        if (number == 0) number = 12;
        if (number == lastNumber) return;
        lastNumber = number;

        // the hour, for example 5. Then 5 falls, and the next ones too, side by side
        int hour = Mathf.FloorToInt(Mathf.Repeat(-hourHand.eulerAngles.z, 360f) / 30f);
        int howMany = fallsEachHour[Mathf.Clamp(hour - 4, 0, fallsEachHour.Length - 1)];
        int step = (number - hour + 12) % 12; // 0 = this hour, 1 = the next number...
        if (step < howMany) LetGo(number);
    }

    // ---------- FINAL ITERATION 1: ONE NUMBER AFTER ANOTHER ----------
    void OneByOne()
    {
        if (gameOver) return;

        // how far did the minute hand turn?
        float angle = dropNumber.transform.eulerAngles.z;
        turned += Mathf.DeltaAngle(angle, angleBefore);
        angleBefore = angle;

        // the bar is empty = one rotation is over
        if (turned >= (rotations + 1) * 360f)
        {
            rotations++;
            if (SomethingIsLate()) LoseHeart();
            toFall = rotations >= twoFallFrom ? 2 : 1;
        }
        ShowRotations();

        if (shaking > 0) // a number shakes, so everybody can see what falls next
        {
            shakeLeft -= Time.fixedDeltaTime;
            Shake(shaking);
            if (shakeLeft > 0f) return;

            LetGo(shaking); // now it falls
            turnedAtFall[shaking] = turned;
            fallen = shaking;
            shaking = 0;
            return;
        }

        // she put everything back: the next number falls at once
        int missing = HowManyMissing();
        if (missing == 0 && toFall == 0) toFall = 1;

        // never more than 5 missing numbers
        if (missing >= maxNumbers) toFall = 0;
        if (toFall == 0) return;

        toFall--;
        shaking = NextNumber();
        shakeLeft = shakeSeconds;
    }

    // is a number missing? (a number that fell just now gets time until the next rotation)
    bool SomethingIsLate()
    {
        for (int n = 1; n <= 12; n++)
        {
            if (full[n] < 1f && turned - turnedAtFall[n] > 180f) return true;
        }
        return false;
    }

    int HowManyMissing()
    {
        int missing = 0;
        for (int n = 1; n <= 12; n++) if (full[n] < 1f) missing++;
        return missing;
    }

    // the bar, and under it a big number and a small word, for example "3 rotations"
    void ShowRotations()
    {
        // the left end of the bar stays, the right end gets shorter
        float part = Mathf.Clamp01(1f - (turned / 360f - rotations));
        timerFill.localScale = new Vector3(barSize * part, timerFill.localScale.y, 1f);
        timerFill.localPosition = new Vector3(barLeft + barSize * part / 2f, timerFill.localPosition.y, timerFill.localPosition.z);
        timerFill.GetComponent<SpriteRenderer>().color = part < 0.3f ? hurryColor : goodColor;

        timerText.text = "<size=16>" + rotations + "</size> <size=8>" + (rotations == 1 ? "rotation" : "rotations") + "</size>";
    }

    // 12 o'clock: nothing falls now. She fixes what is still missing
    public void AtTwelve()
    {
        if (!oneByOne) return;
        shaking = 0;
        rotations = Mathf.RoundToInt(turned / 360f); // the last rotation is over
        turned = (rotations + 1) * 360f;             // so the bar is empty
        ShowRotations();
        turned = rotations * 360f;
    }

    void LoseHeart()
    {
        if (heartsLeft == 0) return; // no hearts in this scene
        heartsLeft--;
        hearts[heartsLeft].SetActive(false); // the last heart disappears
        loseSound.Play();
        if (heartsLeft == 0) gameOver = true; // the white shrinks, then Game Over
    }

    // the next number around the clock that still has letters
    int NextNumber()
    {
        int number = fallen;
        for (int i = 0; i < 12; i++)
        {
            number = number % 12 + 1; // after 12 comes 1
            if (full[number] > 0f) return number;
        }
        return number;
    }

    void Shake(int number)
    {
        if (cornersLetGo) holdSpeed[number] += Random.Range(-2f, 2f); // its corner shakes too
        foreach (Transform place in greyNumbers.Find("number_" + number))
        {
            Rigidbody2D letter = LetterAt(place.position);
            if (letter == null) continue;
            Vector2 move = Random.insideUnitCircle * 0.035f;
            letter.transform.position = new Vector3(place.position.x + move.x, place.position.y + move.y, letter.transform.position.z);
        }
    }

    // every letter that sits on this number falls
    void LetGo(int number)
    {
        bool somethingFell = false;
        foreach (Transform place in greyNumbers.Find("number_" + number))
        {
            Rigidbody2D letter = LetterAt(place.position);
            if (letter == null) continue; // it is missing already
            dropNumber.DropLetter(letter);
            somethingFell = true;
        }
        if (somethingFell) fallSound.Play();
    }

    // which letter sits on this place? (null = nobody)
    Rigidbody2D LetterAt(Vector2 place)
    {
        foreach (Rigidbody2D letter in letters)
        {
            if (letter.bodyType != RigidbodyType2D.Static) continue; // it is loose
            if (Vector2.Distance(letter.transform.position, place) < 0.05f) return letter;
        }
        return null;
    }

    // ---------- THE CORNERS ----------

    void FixedUpdate()
    {
        for (int n = 1; n <= 12; n++)
        {
            // how many letters of this number are in place?
            Transform places = greyNumbers.Find("number_" + n);
            float filled = 0f;
            foreach (Transform place in places) if (LetterAt(place.position) != null) filled++;
            full[n] = filled / places.childCount;

            // the corner goes there like a spring
            float wanted = cornersLetGo ? full[n] : 1f; // Final Iteration 2: every corner always holds
            holdSpeed[n] += (wanted - hold[n]) * 160f * Time.fixedDeltaTime;
            holdSpeed[n] *= 0.86f;
            hold[n] += holdSpeed[n] * Time.fixedDeltaTime * 3f;
        }
        FindFace();
        KeepLettersInside();

        // too little white is left: the clock collapsed
        if (whiteLeft < loseBelow && !gameOver)
        {
            gameOver = true;
            loseSound.Play();
            if (!oneByOne) ShowGameOver();
        }

        // Final Iteration 1: the last white disappears first, then Game Over. Final Iteration 2: at once
        if (gameOver && oneByOne)
        {
            if (!cornersLetGo) { ShowGameOver(); return; }
            faceSize -= Time.fixedDeltaTime;
            if (faceSize < -0.3f) ShowGameOver();
        }
    }

    void ShowGameOver()
    {
        endScreen.SetActive(true);
        Time.timeScale = 0f;
    }

    // the place of a corner on the full clock
    Vector2 FullCorner(int n) { return Quaternion.Euler(0f, 0f, -30f * n) * Vector2.up * dialSize; }

    Vector2 Corner(int n)
    {
        // the nearest whole numbers before and after it
        int before = 1, after = 1;
        while (before < 12 && full[(n - before + 11) % 12 + 1] < 1f) before++;
        while (after < 12 && full[(n + after - 1) % 12 + 1] < 1f) after++;

        // the straight line between them: this is where the edge goes when the corner lets go
        Vector2 a = FullCorner(n - before), b = FullCorner(n + after);
        Vector2 straight = Vector2.Lerp(a, b, (float)before / (before + after));
        return Vector2.LerpUnclamped(straight, FullCorner(n), hold[n]);
    }

    void FindFace()
    {
        List<Vector2> points = new List<Vector2>();
        for (int n = 1; n <= 12; n++) points.Add(Corner(n));
        face = RubberBand(points);

        // how big is the white part? (a full clock is 3 x size x size)
        float size = 0f;
        for (int i = 0; i < face.Count; i++)
        {
            Vector2 a = face[i], b = face[(i + 1) % face.Count];
            size += (a.x * b.y - b.x * a.y) / 2f;
        }
        whiteLeft = size / (3f * dialSize * dialSize);
    }

    // ---------- LETTERS BOUNCE ON THE NEW, SMALLER EDGE ----------

    void KeepLettersInside()
    {
        Vector2 middle = Vector2.zero;
        foreach (Vector2 p in face) middle += p / face.Count;

        foreach (Rigidbody2D letter in letters)
        {
            if (letter.bodyType != RigidbodyType2D.Dynamic || letter.gravityScale == 0f) continue;
            if (dropNumber.IsOutside(letter)) continue; // the hand threw it out of the clock
            Vector2 place = letter.position - (Vector2)transform.position;
            Vector2 speed = letter.linearVelocity;
            bool hit = false;

            for (int i = 0; i < face.Count; i++)
            {
                Vector2 a = face[i], b = face[(i + 1) % face.Count];
                Vector2 inwards = Vector2.Perpendicular(b - a).normalized;
                float room = Vector2.Dot(place - a, inwards) - 0.2f; // how far from this edge
                if (room > 0f) continue;

                hit = true;
                place -= inwards * room; // push it back in
                float into = Vector2.Dot(speed, inwards);
                if (into < 0f) speed -= inwards * into * 1.9f; // bounce
            }
            if (!hit) continue;
            if (speed.magnitude < 3f) speed = (middle - place).normalized * 5f + Vector2.right * Random.Range(-1.5f, 1.5f);
            letter.position = place + (Vector2)transform.position;
            letter.linearVelocity = speed;
        }
    }

    // ---------- DRAW THE WHITE FACE ----------

    void LateUpdate()
    {
        List<Vector2> points = new List<Vector2>(face);

        // the two hands push the edge out when it is too near
        points.Add(dropNumber.transform.up * handLength);
        points.Add(hourHand.up * handLength * 0.55f);

        // the bird pulls the edge, but only inside the orange part
        Vector2 birdPoint = bird.position - transform.position;
        Vector2 pull = birdPoint + birdPoint.normalized * birdSize;
        pull.y = Mathf.Min(pull.y, orangeTop);
        pull.x = Mathf.Clamp(pull.x, -orangeSide, orangeSide);
        float near = Mathf.Clamp01(1f - (birdPoint.y - orangeTop)) * Mathf.Clamp01(1f - (Mathf.Abs(birdPoint.x) - orangeSide));
        points.Add(pull * near);

        // her voice, once for every pull
        float outside = Outside(pull * near);
        if (outside > 0.25f && !stretching) { stretching = true; stretchSound.Play(); }
        if (outside < 0.05f) stretching = false;

        // draw it, like pizza slices from the first point
        List<Vector2> edge = RubberBand(points);
        Vector3[] corners = new Vector3[edge.Count];
        int[] slices = new int[(edge.Count - 2) * 3];
        for (int i = 0; i < edge.Count; i++) corners[i] = edge[i] * Mathf.Max(faceSize, 0f);
        for (int i = 0; i < edge.Count - 2; i++)
        {
            slices[i * 3] = 0;
            slices[i * 3 + 1] = i + 1;
            slices[i * 3 + 2] = i + 2;
        }
        shape.Clear();
        shape.vertices = corners;
        shape.triangles = slices;
        shape.RecalculateBounds();
    }

    // how far is this point outside the white face? (less than 0 = inside)
    float Outside(Vector2 point)
    {
        float most = -100f;
        for (int i = 0; i < face.Count; i++)
        {
            Vector2 a = face[i], b = face[(i + 1) % face.Count];
            most = Mathf.Max(most, -Vector2.Dot(point - a, Vector2.Perpendicular(b - a).normalized));
        }
        return most;
    }

    // ---------- A RUBBER BAND AROUND ALL THE POINTS ----------
    // it keeps only the points on the outside (this is called a "convex hull")

    List<Vector2> RubberBand(List<Vector2> points)
    {
        points.Sort((p, q) => p.x != q.x ? p.x.CompareTo(q.x) : p.y.CompareTo(q.y)); // left to right
        List<Vector2> band = new List<Vector2>();
        for (int round = 0; round < 2; round++) // first the bottom half, then the top half
        {
            int first = band.Count;
            foreach (Vector2 p in points)
            {
                // remove the last point if it is not on the outside
                while (band.Count >= first + 2 && Turn(band[band.Count - 2], band[band.Count - 1], p) <= 0.00001f)
                    band.RemoveAt(band.Count - 1);
                band.Add(p);
            }
            band.RemoveAt(band.Count - 1); // it is the first point of the other half
            points.Reverse();
        }
        return band;
    }

    // is a > b > c a left turn (plus) or a right turn (minus)?
    float Turn(Vector2 a, Vector2 b, Vector2 c)
    {
        return (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
    }
}
