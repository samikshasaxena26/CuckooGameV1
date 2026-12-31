using UnityEngine;
using UnityEngine.InputSystem; // for the click and the space bar

// This script is on Bird. Click = catch a letter. Click again = put it back.
public class BirdBeak : MonoBehaviour
{
    public ClockGame game;
    public SpriteRenderer beak;
    public BoxCollider2D minuteHand;
    public float catchDistance = 0.6f; // how near a letter must be to catch it
    public float placeDistance = 0.7f; // how near an empty place must be

    public AudioSource catchSound;
    public AudioSource chirpSound;     // repeats while she carries a letter
    public AudioSource placeSound;
    public AudioSource hitSound;
    public ParticleSystem placeDots;   // when a letter is back
    public ParticleSystem hitLines;    // when the minute hand hits her

    Letter letter;             // the letter in her beak (empty = nothing)
    Vector3 tipOnBird;         // where the tip of the beak is
    float clickTime = -1f;
    float waitUntil = 0f;      // a short rest after every letter
    bool handWasAway = false;  // the hand must go away first, then it can hit her
    Color handColor;

    void Start()
    {
        tipOnBird = transform.InverseTransformPoint(new Vector3(beak.bounds.max.x, beak.bounds.center.y, transform.position.z));
        handColor = minuteHand.GetComponent<SpriteRenderer>().color;
    }

    Vector3 Tip() { return transform.TransformPoint(tipOnBird); }

    void Update()
    {
        if (GameButtons.busy) return; // this click is for a button
        if (Mouse.current.leftButton.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame) clickTime = Time.time;
    }

    public bool IsFull() { return letter != null; }

    bool Clicked() { return Time.time < clickTime + 0.2f; }

    void FixedUpdate()
    {
        if (letter == null) TryCatch();
        else if (HandHitsHer()) LoseLetter();
        else TryPutBack();
    }

    void LateUpdate() // the letter hangs on her beak
    {
        if (letter == null) return;
        Vector3 spot = Tip() - transform.up * 0.144f;
        letter.transform.position = new Vector3(spot.x, spot.y, letter.transform.position.z);
        letter.transform.rotation = transform.rotation;
    }

    // ---------- CATCH ----------

    void TryCatch()
    {
        if (!Clicked() || Time.time < waitUntil) return;

        Letter nearest = null;
        float distance = catchDistance;
        foreach (Letter other in game.letters)
        {
            float away = Vector2.Distance(other.transform.position, Tip());
            if (!other.CanCatch() || away > distance) continue;
            distance = away;
            nearest = other;
        }
        if (nearest == null) return;

        letter = nearest;
        letter.GoInBeak();
        clickTime = -1f;
        handWasAway = false;
        catchSound.Play();
        chirpSound.Play();
    }

    // ---------- PUT IT BACK ----------

    void TryPutBack()
    {
        if (!Clicked()) return;
        Transform place = game.FindPlace(letter, placeDistance);
        if (place == null) return;

        letter.PutBack(place);
        placeSound.Play();
        placeDots.transform.position = new Vector3(place.position.x, place.position.y, placeDots.transform.position.z);
        placeDots.Play();
        clickTime = -1f;
        EmptyBeak();
    }

    // ---------- THE MINUTE HAND ----------

    bool HandHitsHer()
    {
        if (game.twelve) return false; // the clock stands still at 12

        bool touching = HandIsNear(letter.transform.position, 0.18f) || HandIsNear(transform.position, 0.45f);
        if (!touching) handWasAway = true;

        bool insideClock = Vector2.Distance(letter.transform.position, game.pivot.position) < 2.6f;
        return touching && handWasAway && insideClock;
    }

    bool HandIsNear(Vector2 spot, float size) { return Vector2.Distance(minuteHand.ClosestPoint(spot), spot) < size; }

    void LoseLetter()
    {
        // lines, a sound and a red hand for a short moment
        Vector2 spot = minuteHand.ClosestPoint(letter.transform.position);
        hitLines.transform.position = new Vector3(spot.x, spot.y, hitLines.transform.position.z);
        hitLines.transform.up = (Vector2)transform.position - spot;
        hitLines.Play();
        hitSound.Play();
        minuteHand.GetComponent<SpriteRenderer>().color = Color.red;
        Invoke(nameof(HandNormal), 0.25f);

        letter.ThrowOut();
        EmptyBeak();
    }

    void HandNormal() { minuteHand.GetComponent<SpriteRenderer>().color = handColor; }

    // ---------- EMPTY BEAK ----------

    public void Drop() // the string pulls her home, so she loses the letter
    {
        if (letter == null) return;
        letter.LeaveBeak();
        EmptyBeak();
    }

    void EmptyBeak()
    {
        letter = null;
        waitUntil = Time.time + 0.6f;
        chirpSound.Stop();
    }
}
