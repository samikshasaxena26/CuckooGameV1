using System.Collections.Generic;
using UnityEngine;

// This script is on StrechDial. The white face is a rubber band, and every number holds one corner.
public class ClockFace : MonoBehaviour
{
    public ClockGame game;
    public Transform bird;
    public SpriteRenderer dialPicture; // only for the Scene window. In the game I draw my own face
    public AudioSource stretchSound;
    public bool cornersLetGo = true;   // Final Iteration 1: tick. Final Iteration 2: no tick, only the bird stretches it

    public float size = 2.86f;         // from the middle to a corner
    public float birdSize = 0.65f;     // space around the bird
    public float orangeTop = 2.95f;    // where the orange ends
    public float orangeSide = 3.17f;
    public float handLength = 2.7f;    // the hands push the edge too

    float[] hold = new float[13];      // how strongly corner 1 to 12 holds: 1 = all, 0 = let go
    float[] holdSpeed = new float[13]; // makes it wobble like rubber
    bool stretching = false;
    Mesh mesh;
    List<Vector2> edge = new List<Vector2>(); // the edge without the bird

    void Start()
    {
        dialPicture.enabled = false;
        mesh = new Mesh();
        GetComponent<MeshFilter>().mesh = mesh;
        Material paint = new Material(Shader.Find("Sprites/Default"));
        paint.color = dialPicture.color;
        GetComponent<MeshRenderer>().material = paint;
        for (int n = 1; n <= 12; n++) hold[n] = 1f;
        FindEdge();
    }

    // ---------- THE CORNERS ----------

    void FixedUpdate()
    {
        if (!cornersLetGo) return; // Final Iteration 2: the corners never move

        for (int n = 1; n <= 12; n++) // every corner moves like a spring
        {
            holdSpeed[n] += (game.Filled(n) - hold[n]) * 160f * Time.fixedDeltaTime;
            holdSpeed[n] *= 0.86f;
            hold[n] += holdSpeed[n] * Time.fixedDeltaTime * 3f;
        }
        FindEdge();
    }

    void FindEdge()
    {
        List<Vector2> corners = new List<Vector2>();
        for (int n = 1; n <= 12; n++) corners.Add(Corner(n));
        edge = RubberBand(corners);
    }

    Vector2 FullCorner(int n) { return Quaternion.Euler(0f, 0f, -30f * n) * Vector2.up * size; }

    Vector2 Corner(int n)
    {
        if (!cornersLetGo) return FullCorner(n);

        // the nearest complete numbers before and after it
        int before = 1, after = 1;
        while (before < 12 && game.Filled((n - before + 11) % 12 + 1) < 1f) before++;
        while (after < 12 && game.Filled((n + after - 1) % 12 + 1) < 1f) after++;

        // the straight line between them: the edge goes there when this corner lets go
        Vector2 straight = Vector2.Lerp(FullCorner(n - before), FullCorner(n + after), (float)before / (before + after));
        return Vector2.LerpUnclamped(straight, FullCorner(n), hold[n]);
    }

    // ---------- LETTERS BOUNCE ON THE EDGE (Letter calls this) ----------

    public void KeepInside(Rigidbody2D letter)
    {
        Vector2 middle = Vector2.zero;
        foreach (Vector2 p in edge) middle += p / edge.Count;

        Vector2 spot = letter.position - (Vector2)transform.position;
        Vector2 speed = letter.linearVelocity;
        bool hit = false;

        for (int i = 0; i < edge.Count; i++)
        {
            Vector2 a = edge[i], b = edge[(i + 1) % edge.Count];
            Vector2 inwards = Vector2.Perpendicular(b - a).normalized;
            float room = Vector2.Dot(spot - a, inwards) - 0.2f;
            if (room > 0f) continue; // far enough from this edge

            hit = true;
            spot -= inwards * room; // push it back in
            float into = Vector2.Dot(speed, inwards);
            if (into < 0f) speed -= inwards * into * 1.9f; // bounce
        }
        if (!hit) return;

        if (speed.magnitude < 3f) speed = (middle - spot).normalized * 5f + Vector2.right * Random.Range(-1.5f, 1.5f);
        letter.position = spot + (Vector2)transform.position;
        letter.linearVelocity = speed;
    }

    // ---------- DRAW THE FACE ----------

    void LateUpdate()
    {
        List<Vector2> points = new List<Vector2>(edge);

        // the hands push the edge
        points.Add(game.minuteHand.up * handLength);
        points.Add(game.hourHand.up * handLength * 0.55f);

        // the bird pulls the edge, but only inside the orange part
        Vector2 birdSpot = bird.position - transform.position;
        Vector2 pull = birdSpot + birdSpot.normalized * birdSize;
        pull.y = Mathf.Min(pull.y, orangeTop);
        pull.x = Mathf.Clamp(pull.x, -orangeSide, orangeSide);
        pull *= Mathf.Clamp01(1f - (birdSpot.y - orangeTop)) * Mathf.Clamp01(1f - (Mathf.Abs(birdSpot.x) - orangeSide));
        points.Add(pull);

        // her voice, once for every pull
        float outside = Outside(pull);
        if (outside > 0.25f && !stretching) { stretching = true; stretchSound.Play(); }
        if (outside < 0.05f) stretching = false;

        // draw it like pizza slices from the first point
        List<Vector2> band = RubberBand(points);
        Vector3[] corners = new Vector3[band.Count];
        int[] slices = new int[(band.Count - 2) * 3];
        for (int i = 0; i < band.Count; i++) corners[i] = band[i];
        for (int i = 0; i < band.Count - 2; i++)
        {
            slices[i * 3] = 0;
            slices[i * 3 + 1] = i + 1;
            slices[i * 3 + 2] = i + 2;
        }
        mesh.Clear();
        mesh.vertices = corners;
        mesh.triangles = slices;
        mesh.RecalculateBounds();
    }

    // how far is this point outside the face? (less than 0 = inside)
    float Outside(Vector2 point)
    {
        float most = -100f;
        for (int i = 0; i < edge.Count; i++)
        {
            Vector2 a = edge[i], b = edge[(i + 1) % edge.Count];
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
