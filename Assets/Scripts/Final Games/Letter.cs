using UnityEngine;

// This script is on every black letter: I, V and X.
// A letter sits in its place, or it is loose inside, or loose outside, or in her beak.
public class Letter : MonoBehaviour
{
    public enum State { InPlace, Inside, Outside, InBeak }

    public Color fallColor = new Color(0.83f, 0.26f, 0.07f);
    public Color beakColor = new Color(0.07f, 0.55f, 0.55f);

    [HideInInspector] public State state = State.InPlace;
    [HideInInspector] public Transform place; // the grey letter under it (empty = it is loose)

    ClockGame game;
    Rigidbody2D body;
    CircleCollider2D shape;
    SpriteRenderer picture;
    Color normalColor;
    float normalSize;
    float jelly = 0f;     // 1 = big squash, 0 = calm
    float catchTime = 0f; // she cannot catch it before this time
    Vector2 speedBefore;

    void Awake()
    {
        game = FindAnyObjectByType<ClockGame>();
        body = GetComponent<Rigidbody2D>();
        shape = GetComponent<CircleCollider2D>();
        picture = GetComponent<SpriteRenderer>();
        normalColor = picture.color;
        normalSize = transform.localScale.x;
        body.bodyType = RigidbodyType2D.Dynamic;
        body.simulated = false; // no physics while it sits in its place
    }

    public bool CanCatch() { return (state == State.Inside || state == State.Outside) && Time.time > catchTime; }

    // ---------- WHAT CAN HAPPEN TO A LETTER ----------

    public void Shake()
    {
        Vector2 move = Random.insideUnitCircle * 0.035f;
        transform.position = new Vector3(place.position.x + move.x, place.position.y + move.y, transform.position.z);
    }

    public void Fall()
    {
        place = null;
        StartMoving(State.Inside);
        PushToOtherSide();
    }

    public void GoInBeak()
    {
        state = State.InBeak;
        body.simulated = false; // the beak moves it now
        jelly = 1f;
    }

    public void LeaveBeak() // she drops it
    {
        StartMoving(game.house.OverlapPoint(transform.position) ? State.Inside : State.Outside);
    }

    public void ThrowOut() // the minute hand hit her
    {
        StartMoving(State.Outside);
        float side = transform.position.x < 0f ? -1f : 1f;
        body.linearVelocity = new Vector2(side * Random.Range(5f, 7f), Random.Range(3.5f, 5.5f));
    }

    public void PutBack(Transform newPlace)
    {
        state = State.InPlace;
        place = newPlace;
        body.simulated = false;
        transform.position = new Vector3(place.position.x, place.position.y, transform.position.z);
        transform.rotation = Quaternion.identity;
        jelly = 1f;
    }

    void StartMoving(State newState)
    {
        state = newState;
        body.simulated = true;
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = Random.Range(-250f, 250f);
        shape.excludeLayers = 1 << game.house.gameObject.layer; // it can pass through the house now
        catchTime = Time.time + 0.6f;
    }

    // ---------- MOVING ----------

    void FixedUpdate()
    {
        if (state != State.Inside && state != State.Outside) return;

        if (state == State.Inside) StayInside();
        else StayOutside();

        // the speed changed a lot, so it hit something
        if ((body.linearVelocity - speedBefore).magnitude > 2.5f)
        {
            jelly = 1f;
            game.bounceSound.Play();
        }
        speedBefore = body.linearVelocity;
    }

    void StayInside()
    {
        game.face.KeepInside(body);
        bool low = body.position.y < game.pivot.position.y - 1.6f;
        if (low && body.linearVelocity.magnitude < 3f) PushToOtherSide();
    }

    void PushToOtherSide()
    {
        Vector2 toMiddle = game.pivot.position - transform.position;
        body.linearVelocity = toMiddle.normalized * 5f + Vector2.right * Random.Range(-1.5f, 1.5f);
    }

    void StayOutside()
    {
        // it left the house, so now the house is solid for it
        if (!shape.Distance(game.house).isOverlapped) shape.excludeLayers = 0;

        // it never leaves the screen
        Vector2 spot = body.position;
        Vector2 speed = body.linearVelocity;
        if (spot.x < -8f) speed.x = Mathf.Abs(speed.x);
        if (spot.x > 8f) speed.x = -Mathf.Abs(speed.x);
        if (spot.y > 8.5f) speed.y = -Mathf.Abs(speed.y);
        if (spot.y < -0.4f) speed = new Vector2(speed.x + Random.Range(-1f, 1f), Random.Range(5f, 6.5f)); // the floor: jump
        // still in front of the house? then it goes out faster
        if (game.house.OverlapPoint(spot) && Mathf.Abs(speed.x) < 3f) speed.x = spot.x < 0f ? -5f : 5f;

        body.linearVelocity = speed;
        body.position = new Vector2(Mathf.Clamp(spot.x, -8f, 8f), Mathf.Clamp(spot.y, -0.4f, 8.5f));
    }

    // ---------- COLOUR AND JELLY ----------

    void Update()
    {
        picture.color = state == State.InPlace ? normalColor : state == State.InBeak ? beakColor : fallColor;

        jelly = Mathf.Max(0f, jelly - Time.deltaTime * 2.5f);
        float squash = jelly * 0.35f * Mathf.Cos((1f - jelly) * 14f);
        transform.localScale = new Vector3(normalSize * (1f + squash), normalSize * (1f - squash), 1f);
    }
}
