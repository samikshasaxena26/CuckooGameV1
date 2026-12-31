using UnityEngine;

// Unity needs these two parts to show a shape made by code
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class StretchDial : MonoBehaviour
{
    // ---- BOXES I FILL IN THE INSPECTOR ----
    public Transform bird;           // drag the Bird here
    public SpriteRenderer clockDial; // drag the ClockDial here
    public float dialSize = 2.86f;   // from the middle to a corner
    public float birdSize = 0.65f;   // space around the bird, so she stays inside
    public float orangeTop = 0f;     // where the orange part ends at the top (0 = my old way, for my other scenes)
    public float orangeSide = 0f;    // where the orange part ends at the sides (0 = no limit)

    public ParticleSystem stretchLines; // little lines when she stretches the edge (can be empty)
    public AudioSource stretchSound;    // her voice when she stretches (can be empty)

    // ---- THINGS THE SCRIPT REMEMBERS ----
    bool stretching = false;              // is she pulling the edge now?
    Mesh shape;                           // the shape we draw
    Vector3[] corners = new Vector3[13];  // 1 bird point + 12 nails
    int[] slices = new int[36];           // 12 slices, 3 corners each

    // ---- GET READY (runs once, when I press Play) ----
    void Start()
    {
        // hide the normal dial, because we draw a stretchy one
        clockDial.enabled = false;

        // make an empty shape
        shape = new Mesh();
        GetComponent<MeshFilter>().mesh = shape;

        // paint it with the same colour as ClockDial
        Material paint = new Material(Shader.Find("Sprites/Default"));
        paint.color = clockDial.color;
        GetComponent<MeshRenderer>().material = paint;

        // put 12 nails in a circle, like the 12 hours
        for (int i = 0; i < 12; i++)
        {
            float angle = i * 30f; // every nail is 30 degrees apart
            corners[i + 1] = Quaternion.Euler(0f, 0f, angle) * Vector3.up * dialSize;

            int thisNail = i + 1;
            int nextNail = i + 2;
            if (nextNail > 12) nextNail = 1; // after the last nail, go back to the first

            // one slice = the bird, this nail, the next nail
            slices[i * 3] = 0;
            slices[i * 3 + 1] = thisNail;
            slices[i * 3 + 2] = nextNail;
        }
    }

    // ---- KEEP REPEATING ----
    void LateUpdate()
    {
        // where is the bird, measured from the middle of the dial?
        Vector3 birdPoint = transform.InverseTransformPoint(bird.position);
        birdPoint.z = 0f; // keep it flat

        // if she is up near her house, don't stretch
        if (orangeTop == 0f && birdPoint.y > 2f) birdPoint = Vector3.zero;

        // go a little past her, so her body stays inside
        Vector3 pullPoint = birdPoint + birdPoint.normalized * birdSize;

        if (orangeTop > 0f)
        {
            // never stretch higher than the orange part
            pullPoint.y = Mathf.Min(pullPoint.y, orangeTop);

            // when she flies up into her house, let go slowly (1 = full stretch, 0 = no stretch)
            float hold = Mathf.Clamp01(1f - (birdPoint.y - orangeTop));

            if (orangeSide > 0f)
            {
                // the same for the sides: stop at the orange edge, and let go slowly when she flies out
                pullPoint.x = Mathf.Clamp(pullPoint.x, -orangeSide, orangeSide);
                hold = hold * Mathf.Clamp01(1f - (Mathf.Abs(birdPoint.x) - orangeSide));
            }
            pullPoint = pullPoint * hold;
        }

        // did she just start to stretch the edge? then show lines and play her voice
        float far = pullPoint.magnitude;
        if (far > dialSize + 0.2f && !stretching)
        {
            stretching = true;
            if (stretchLines != null)
            {
                Vector3 edge = transform.position + birdPoint.normalized * (dialSize + 0.35f);
                stretchLines.transform.position = new Vector3(edge.x, edge.y, stretchLines.transform.position.z);
                stretchLines.transform.up = birdPoint; // the lines point outwards
                stretchLines.Play();
            }
            if (stretchSound != null) stretchSound.Play();
        }
        if (far < dialSize - 0.2f) stretching = false; // she is inside again

        // place 0 is the bird. the 12 nails never move
        corners[0] = pullPoint;

        // draw the shape again
        shape.vertices = corners;
        shape.triangles = slices;
        shape.RecalculateBounds();
    }
}