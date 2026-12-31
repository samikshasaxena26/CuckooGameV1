using System.Collections; // for the ending
using TMPro;               // for the small text
using UnityEngine;
using UnityEngine.InputSystem; // for the click and the space bar

// This script is on String, in the hole.
// Turn in circles = the string wraps. Outside it opens again, and then it pulls her home.
public class BirdString : MonoBehaviour
{
    public BirdFly bird;
    public BirdBeak beak;
    public LineRenderer line;
    public TextMeshPro helpText;     // the small instructions

    public float circlesNeeded = 2f; // this many circles = 3 loops = full
    public float seconds = 15f;      // how long 3 loops last
    public float warnSeconds = 5f;   // red and shaking before it pulls
    public float pullForce = 40f;    // how hard it pulls her home
    public Color calmColor = new Color(0.13f, 0.41f, 0.52f);
    public Color weakColor = new Color(0.83f, 0.16f, 0.1f);

    public AudioSource windSound;
    public AudioSource cuckooSound;  // when she jumps out
    public AudioSource snapSound;    // when the string pulls her
    public AudioSource happySound;   // the cuckoo at the end
    public int cuckoos = 3;

    float loops = 0f;        // 0 = empty, 3 = full
    float pullSpeed = 0f;    // more than 0 = the string pulls her now
    bool wasFar = false;     // did she leave the hole already?
    bool mouseLeft = false;  // did the mouse leave the hole after she jumped out?
    bool ending = false;
    int clicks = 0;
    Vector2 mouseBefore;

    void Update()
    {
        ShowHelp();
        if (GameButtons.busy) return; // paused, or this click is for a button
        if (bird.inHole && !ending) Wind();
    }

    void ShowHelp()
    {
        if (helpText == null) return; // no text in this scene

        if (ending) helpText.text = "";
        else if (bird.inHole && loops < 1f) helpText.text = "Spin the mouse to wind the string";
        else if (bird.inHole) helpText.text = "Left click to fly out";
        else if (IsWeak()) helpText.text = "The string is weak! Go home and wind it";
        else if (beak.IsFull()) helpText.text = "Left click on the empty place";
        else helpText.text = "Left click to catch a letter";
    }

    bool IsWeak() { return !bird.inHole && !ending && loops / 3f * seconds < warnSeconds; }

    void FixedUpdate()
    {
        if (bird.inHole || ending) return;
        if (pullSpeed > 0f) PullHome();
        else OpenLoops();
    }

    // ---------- 1. WIND ----------

    void Wind()
    {
        Vector2 mouse = bird.mouseFromHole;
        float turned = Vector2.Angle(mouseBefore, mouse);
        mouseBefore = mouse;
        if (mouse.magnitude > 0.15f && turned < 100f) loops = Mathf.Min(3f, loops + 3f * turned / (360f * circlesNeeded));

        // click click click, higher and higher
        int clicksNow = Mathf.FloorToInt(loops * 5f);
        if (clicksNow > clicks)
        {
            windSound.pitch = 0.8f + loops * 0.23f;
            windSound.Play();
        }
        clicks = clicksNow;

        // she can jump out when she has one loop
        bool clicked = Mouse.current.leftButton.wasPressedThisFrame || Keyboard.current.spaceKey.wasPressedThisFrame;
        if (!clicked || loops < 1f) return;
        wasFar = false;
        mouseLeft = false;
        bird.JumpOut();
        cuckooSound.Play();
    }

    // ---------- 2. OUTSIDE ----------

    void OpenLoops()
    {
        loops -= 3f / seconds * Time.fixedDeltaTime;
        if (loops <= 0f) // empty: snap!
        {
            loops = 0f;
            pullSpeed = 4f;
            bird.flyHome = false;
            snapSound.Play();
            beak.Drop();
            beak.game.LoseBall(); // she did not go home in time
            return;
        }

        // she flew home by herself: she keeps the loops that are left
        float away = Vector2.Distance(bird.transform.position, transform.position);
        bool mouseOnHole = bird.mouseFromHole.magnitude < 1.2f;
        if (!mouseOnHole) mouseLeft = true;
        if (!mouseLeft) return; // she just jumped out, so wait until the mouse leaves the hole

        if (away > 1.5f) wasFar = true;
        bird.flyHome = wasFar && mouseOnHole; // point at the hole = she flies home
        if (wasFar && away < 0.6f) GoHome();
    }

    void PullHome() // faster and faster, the player cannot stop it
    {
        Rigidbody2D body = bird.GetComponent<Rigidbody2D>();
        pullSpeed += pullForce * Time.fixedDeltaTime;
        body.linearVelocity = Vector2.zero;
        body.position = Vector2.MoveTowards(body.position, transform.position, pullSpeed * Time.fixedDeltaTime);
        if (Vector2.Distance(body.position, transform.position) < 0.3f) GoHome();
    }

    void GoHome()
    {
        beak.Drop();
        bird.inHole = true;
        bird.flyHome = false;
        pullSpeed = 0f;
        clicks = Mathf.FloorToInt(loops * 5f);
    }

    // ---------- 3. DRAW THE STRING ----------

    void LateUpdate()
    {
        bool weak = IsWeak();
        line.startColor = line.endColor = weak ? weakColor : calmColor;
        Vector3 shake = weak ? (Vector3)Random.insideUnitCircle * 0.05f : Vector3.zero;

        // the loops around the hole
        int points = Mathf.CeilToInt(loops * 24f) + 1;
        line.positionCount = points + 1;
        for (int i = 0; i < points; i++)
        {
            float part = points > 1 ? (float)i / (points - 1) : 0f; // 0 = first point, 1 = last point
            float size = loops > 0f ? 0.5f + loops * 0.08f * (1f - part) : 0f;
            Vector3 loop = Quaternion.Euler(0f, 0f, -360f * loops * part) * Vector3.up * size;
            line.SetPosition(i, transform.position + loop + shake);
        }

        // the last point is the bird
        Vector3 end = bird.transform.position;
        line.SetPosition(points, new Vector3(end.x, end.y, transform.position.z));
    }

    // ---------- 4. THE END: cuckoo! cuckoo! cuckoo! ----------

    public IEnumerator Cuckoo()
    {
        ending = true; // now this script moves her
        loops = 0f;
        beak.Drop();
        bird.enabled = false;
        beak.enabled = false;
        bird.GetComponent<Rigidbody2D>().simulated = false;
        bird.transform.rotation = Quaternion.identity;

        Vector3 small = bird.transform.localScale;
        Vector3 inside = new Vector3(transform.position.x, transform.position.y, bird.transform.position.z);
        Vector3 front = inside + Vector3.down * 1.2f;

        yield return Move(inside, small, 0.5f);
        yield return new WaitForSeconds(0.3f);

        for (int i = 0; i < cuckoos; i++)
        {
            happySound.pitch = 1f + i * 0.06f;
            happySound.Play();
            yield return Move(front, small * 2f, 0.18f); // out: bigger = closer to us
            yield return new WaitForSeconds(0.5f);
            yield return Move(inside, small, 0.18f);     // back in
            yield return new WaitForSeconds(0.2f);
        }
    }

    IEnumerator Move(Vector3 place, Vector3 size, float time)
    {
        Vector3 oldPlace = bird.transform.position, oldSize = bird.transform.localScale;
        for (float t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            bird.transform.position = Vector3.Lerp(oldPlace, place, t);
            bird.transform.localScale = Vector3.Lerp(oldSize, size, t);
            yield return null; // wait for the next picture
        }
        bird.transform.position = place;
        bird.transform.localScale = size;
    }
}
