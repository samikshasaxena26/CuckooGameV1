using System.Collections; // for things that happen one after another
using TMPro; // for the text
using UnityEngine;
using UnityEngine.InputSystem; // for the mouse and the space bar

// This script is on SpringLine, in the hole. Only in the Final Iteration 1 scene.
// She winds the clock in the hole. The string is the power of the clock:
// the loops open one by one while she is out, and then the string pulls her home.
public class CuckooTrip : MonoBehaviour
{
    // ---------- BOXES I SEE IN THE INSPECTOR ----------

    public BirdSwing birdSwing;
    public CatchLetter catchLetter;     // drag the Bird here
    public DropNumber dropNumber;       // drag MinuteHand here
    public LineRenderer line;           // the string
    public TextMeshPro helpText;        // the warning when the string is weak
    public AudioSource windSound;       // click click click
    public AudioSource cuckooSound;     // when she pops out
    public AudioSource snapSound;       // when the string pulls her home
    public AudioSource happySound;      // the happy cuckoo at the end
    public int cuckoos = 3;             // how many times she comes out at the end

    public float circlesNeeded = 2f;    // this many circles = 3 loops = full
    public float tripSeconds = 15f;     // how long the 3 loops last (so one loop = 5 seconds)
    public float warnSeconds = 4f;      // the string is red and shakes this long before it pulls
    public float pullForce = 40f;       // how hard the string pulls her home (bigger = faster)
    public float reach = 13f;           // how far she can go
    public Color calmColor = new Color(0.13f, 0.41f, 0.52f);
    public Color hurryColor = new Color(0.83f, 0.16f, 0.1f);

    // ---------- THINGS THE SCRIPT REMEMBERS ----------

    bool outside = false;    // is she outside now?
    bool wasFar = false;     // did she already leave the hole on this trip?
    float loops = 0f;        // 0 = empty, 3 = full
    int clicks = 0;          // for the winding sound
    bool pulled = false;     // is the string pulling her home now?
    float pullSpeed = 0f;    // it starts slow and gets faster and faster
    Vector2 moveBefore;

    void Start() { GoHome(); }

    void Update()
    {
        if (!outside && !dropNumber.finished) Wind();
        ShowText();
    }

    // how many seconds are left in the string?
    float SecondsLeft() { return loops / 3f * tripSeconds; }

    // ---------- 1. WIND: turn in circles, the string wraps ----------
    // the clock and the bar do not wait for her, so she must be quick

    void Wind()
    {
        Vector2 move = birdSwing.steer;
        if (move.magnitude > 0.15f)
        {
            float turned = moveBefore == Vector2.zero ? 0f : Vector2.Angle(moveBefore, move);
            moveBefore = move;
            if (turned < 100f) loops = Mathf.Min(3f, loops + 3f * turned / (360f * circlesNeeded));
        }

        // click, higher and higher
        int clicksNow = Mathf.FloorToInt(loops * 5f);
        if (clicksNow > clicks)
        {
            windSound.pitch = 0.8f + loops * 0.23f;
            windSound.Play();
        }
        clicks = clicksNow;

        // left click or space = pop out! (she needs one loop first)
        bool clicked = Mouse.current.leftButton.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame;
        if (clicked && loops >= 1f) PopOut();
    }

    // ---------- 2. POP ----------

    void PopOut()
    {
        outside = true;
        wasFar = false;
        birdSwing.KnockOut();       // she jumps out of the hole
        cuckooSound.Play();
    }

    // ---------- 3. OUTSIDE: the loops open, one by one ----------

    void FixedUpdate()
    {
        if (!outside || dropNumber.finished) return;

        Rigidbody2D bird = catchLetter.GetComponent<Rigidbody2D>();
        Vector2 hole = transform.position;

        if (pulled) // the string is empty, so it pulls her up. The player cannot stop it
        {
            pullSpeed += pullForce * Time.fixedDeltaTime;
            bird.linearVelocity = Vector2.zero;
            bird.position = Vector2.MoveTowards(bird.position, hole, pullSpeed * Time.fixedDeltaTime);
            if (Vector2.Distance(bird.position, hole) < 0.3f) GoHome();
            return;
        }

        // the loops open
        int before = Mathf.CeilToInt(loops);
        loops = Mathf.Max(0f, loops - 3f / tripSeconds * Time.fixedDeltaTime);
        if (Mathf.CeilToInt(loops) < before) // one loop is gone: a low click
        {
            windSound.pitch = 0.6f;
            windSound.Play();
        }

        if (loops <= 0f) // no loops left: snap! she loses the letter and flies up
        {
            pulled = true;
            pullSpeed = 4f;
            snapSound.Play();
            catchLetter.DropIt();
            return;
        }

        // she cannot go further than the string
        Vector2 way = bird.position - hole;
        if (way.magnitude > reach)
        {
            Vector2 direction = way.normalized;
            bird.position = hole + direction * reach;
            float away = Vector2.Dot(bird.linearVelocity, direction);
            if (away > 0f) bird.linearVelocity -= direction * away; // stop flying away
        }

        // she flew home by herself: she keeps the loops she still has
        if (way.magnitude > 1.5f) wasFar = true;
        if (wasFar && way.magnitude < 0.6f) GoHome();
    }

    // ---------- 4. HOME ----------

    void GoHome()
    {
        catchLetter.DropIt();
        outside = false;
        pulled = false;
        clicks = Mathf.FloorToInt(loops * 5f);
        moveBefore = Vector2.zero;
        birdSwing.hole = transform.position;
        birdSwing.inHole = true;
    }

    // ---------- 5. THE END: cuckoo! cuckoo! cuckoo! (DropNumber starts this) ----------

    public IEnumerator Cuckoo()
    {
        // now I move her, not the player and not the physics
        loops = 0f;
        outside = false; // so the string is not red
        birdSwing.enabled = false;
        catchLetter.enabled = false;
        catchLetter.GetComponent<Rigidbody2D>().simulated = false;

        Transform bird = catchLetter.transform;
        bird.rotation = Quaternion.identity;
        Vector3 small = bird.localScale;
        Vector3 inside = new Vector3(transform.position.x, transform.position.y, bird.position.z);
        Vector3 front = inside + Vector3.down * 1.2f; // in front of the clock

        yield return Move(bird, inside, small, 0.5f); // first she flies home
        yield return new WaitForSeconds(0.3f);

        for (int i = 0; i < cuckoos; i++)
        {
            happySound.pitch = 1f + i * 0.06f;               // happier every time
            happySound.Play();
            yield return Move(bird, front, small * 2f, 0.18f); // out: bigger = closer to us
            yield return new WaitForSeconds(0.5f);
            yield return Move(bird, inside, small, 0.18f);     // back in
            yield return new WaitForSeconds(0.2f);
        }
    }

    // moves her smoothly to a place and a size
    IEnumerator Move(Transform bird, Vector3 place, Vector3 size, float time)
    {
        Vector3 oldPlace = bird.position, oldSize = bird.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            float smooth = Mathf.SmoothStep(0f, 1f, t);
            bird.position = Vector3.Lerp(oldPlace, place, smooth);
            bird.localScale = Vector3.Lerp(oldSize, size, smooth);
            yield return null; // wait for the next picture
        }
        bird.position = place;
        bird.localScale = size;
    }

    // ---------- DRAW THE STRING ----------

    void LateUpdate()
    {
        // red and shaking when it will pull her soon
        bool warning = outside && SecondsLeft() < warnSeconds;
        line.startColor = line.endColor = warning ? hurryColor : calmColor;
        Vector3 shake = warning ? (Vector3)Random.insideUnitCircle * 0.05f : Vector3.zero;

        // the loops around the hole. One end always stays there
        int points = Mathf.CeilToInt(loops * 24f) + 1;
        line.positionCount = points + 1;
        for (int i = 0; i < points; i++)
        {
            float part = points > 1 ? (float)i / (points - 1) : 0f; // 0 = first point, 1 = last point
            float size = loops > 0f ? Mathf.Lerp(0.5f, 0.5f + loops * 0.08f, 1f - part) : 0f;
            Vector3 loop = Quaternion.Euler(0f, 0f, -360f * loops * part) * Vector3.up * size;
            line.SetPosition(i, transform.position + loop + shake);
        }

        // the last point is the bird
        Vector3 bird = catchLetter.transform.position;
        line.SetPosition(points, new Vector3(bird.x, bird.y, transform.position.z));
    }

    void ShowText() // no instructions, only a warning when the string is weak
    {
        bool weak = outside && !pulled && !dropNumber.finished && SecondsLeft() < warnSeconds;
        helpText.text = weak ? "The string is getting weak!\nGo home and wind it!" : "";
    }
}
