using UnityEngine;

// This script is on SpringLine. It draws one line from the hole to the bird.
public class SpringLine : MonoBehaviour
{
    public Transform bird;          // drag the Bird here
    public LineRenderer line;       // Unity's own tool that draws a line
    public float thickness = 0.16f; // how thick the line is when she is near the hole

    void LateUpdate()
    {
        // the line starts at the hole and ends at the bird
        Vector3 hole = transform.position;
        Vector3 end = new Vector3(bird.position.x, bird.position.y, hole.z);
        line.SetPosition(0, hole);
        line.SetPosition(1, end);

        // the longer it is, the thinner it gets (like a rubber band)
        line.widthMultiplier = thickness / (1f + Vector3.Distance(hole, end) * 0.2f);
    }
}
