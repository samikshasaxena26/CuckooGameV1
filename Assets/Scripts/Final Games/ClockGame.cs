using System.Collections; // for the ending, one thing after another
using TMPro;               // for the number on the screen
using UnityEngine;

// This script is on Game. It is the boss: time, falling numbers, balls (lives) and the ending.
public class ClockGame : MonoBehaviour
{
    [Header("Rules")]
    public float rotationSeconds = 15f; // one turn of the minute hand
    public int rotationsToWin = 8;      // from 4 o'clock to 12 o'clock
    public int nextNumber = 4;          // the number that falls first
    public int maxLetters = 5;          // never more loose letters than this
    public float shakeSeconds = 0.5f;   // a number shakes before it falls

    [Header("Clock")]
    public Transform minuteHand;
    public Transform hourHand;
    public Transform pivot;             // the orange dot in the middle
    public Transform greyNumbers;       // the empty places
    public Collider2D house;
    public ClockFace face;

    [Header("Screen")]
    public GameObject[] balls;          // the bird's lives
    public TextMeshPro rotationText;
    public Transform bar;
    public Color barColor = new Color(0.07f, 0.55f, 0.55f);
    public Color hurryColor = new Color(0.83f, 0.16f, 0.1f);
    public GameObject gameOverScreen;
    public GameObject happyNewYear;
    public ParticleSystem confetti;

    [Header("Bird and sounds")]
    public BirdString birdString;
    public AudioSource fallSound;
    public AudioSource bounceSound;
    public AudioSource loseSound;
    public AudioSource yaySound;
    public AudioSource newYearSound;

    [HideInInspector] public Letter[] letters;   // every I, V and X
    [HideInInspector] public bool twelve = false; // is it 12 o'clock?

    Transform[] numbers = new Transform[13];     // the places of number 1 to 12
    float time = 0f;           // seconds in this rotation
    int rotations = 0;
    int ballsLeft;
    bool mustFall = true;      // must a number fall now?
    int shaking = 0;           // the number that shakes now (0 = none)
    float shakeLeft;
    bool over = false;
    float barSize, barLeft;

    void Awake()
    {
        for (int n = 1; n <= 12; n++) numbers[n] = greyNumbers.Find("number_" + n);

        // every letter finds the place where it sits
        letters = FindObjectsByType<Letter>(FindObjectsSortMode.None);
        foreach (Letter letter in letters) letter.place = FindPlace(letter, 0.05f);

        ballsLeft = balls.Length;
        barSize = bar.localScale.x;
        barLeft = bar.localPosition.x - barSize / 2f;
    }

    void FixedUpdate()
    {
        if (over) return;

        if (!twelve)
        {
            MoveClock();
            DropNumbers();
        }
        else if (LooseLetters() == 0) // 12 o'clock, and everything is back: she wins!
        {
            over = true;
            StartCoroutine(TheEnd());
        }
    }

    // ---------- 1. THE CLOCK AND THE BAR ----------

    void MoveClock()
    {
        time += Time.fixedDeltaTime;
        float turn = 360f / rotationSeconds * Time.fixedDeltaTime;
        minuteHand.RotateAround(pivot.position, Vector3.back, turn);
        hourHand.RotateAround(pivot.position, Vector3.back, turn / 12f);

        if (time >= rotationSeconds) RotationIsOver();

        // the left end of the bar stays, the right end gets shorter
        float part = twelve ? 0f : 1f - time / rotationSeconds;
        bar.localScale = new Vector3(barSize * part, bar.localScale.y, 1f);
        bar.localPosition = new Vector3(barLeft + barSize * part / 2f, bar.localPosition.y, bar.localPosition.z);
        bar.GetComponent<SpriteRenderer>().color = part < 0.3f ? hurryColor : barColor;
    }

    void RotationIsOver()
    {
        time -= rotationSeconds;
        rotations++;
        rotationText.text = rotations.ToString();

        twelve = rotations == rotationsToWin;
        if (twelve) return;

        mustFall = true; // the next number falls
    }

    // ---------- 2. FALLING NUMBERS ----------

    void DropNumbers()
    {
        if (shaking > 0) // it shakes first, then it falls
        {
            shakeLeft -= Time.fixedDeltaTime;
            foreach (Letter letter in letters)
                if (SitsOn(letter, shaking)) letter.Shake();

            if (shakeLeft > 0f) return;

            foreach (Letter letter in letters)
                if (SitsOn(letter, shaking)) letter.Fall();
            fallSound.Play();
            shaking = 0;
            return;
        }

        if (LooseLetters() == 0) mustFall = true; // she was fast, so the next one falls at once
        if (!mustFall) return;

        while (Filled(nextNumber) < 1f) nextNumber = nextNumber % 12 + 1; // skip a number that is missing already

        // not enough room? then it waits until she puts some letters back
        if (LooseLetters() + numbers[nextNumber].childCount > maxLetters) return;

        shaking = nextNumber;
        shakeLeft = shakeSeconds;
        nextNumber = nextNumber % 12 + 1; // after 12 comes 1
        mustFall = false;
    }

    // ---------- 3. QUESTIONS ABOUT THE LETTERS ----------

    bool SitsOn(Letter letter, int number) { return letter.place != null && letter.place.parent == numbers[number]; }

    int LooseLetters()
    {
        int loose = 0;
        foreach (Letter letter in letters) if (letter.place == null) loose++;
        return loose;
    }

    // 1 = the number is complete, 0 = all of it is missing
    public float Filled(int number)
    {
        float filled = 0f;
        foreach (Letter letter in letters) if (SitsOn(letter, number)) filled++;
        return filled / numbers[number].childCount;
    }

    // the nearest empty place for this letter (I goes on I, V on V, X on X)
    public Transform FindPlace(Letter letter, float distance)
    {
        Transform nearest = null;
        Sprite sprite = letter.GetComponent<SpriteRenderer>().sprite;
        foreach (SpriteRenderer grey in greyNumbers.GetComponentsInChildren<SpriteRenderer>())
        {
            float away = Vector2.Distance(letter.transform.position, grey.transform.position);
            if (grey.sprite != sprite || away > distance) continue;
            if (System.Array.Exists(letters, other => other.place == grey.transform)) continue; // not empty
            distance = away;
            nearest = grey.transform;
        }
        return nearest;
    }

    // ---------- 4. LOSE OR WIN ----------

    // the string broke and pulled her home (BirdString calls this)
    public void LoseBall()
    {
        if (over) return;
        ballsLeft--;
        balls[ballsLeft].SetActive(false);
        loseSound.Play();
        if (ballsLeft > 0) return;

        over = true;
        gameOverScreen.SetActive(true);
        Time.timeScale = 0f; // everything stops
    }

    IEnumerator TheEnd()
    {
        yield return birdString.Cuckoo();      // cuckoo! cuckoo! cuckoo!
        yaySound.Play();
        yield return new WaitForSeconds(1.2f);
        newYearSound.Play();
        confetti.Play();
        happyNewYear.SetActive(true);
    }
}
