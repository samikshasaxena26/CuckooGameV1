using UnityEngine;

// This script is on HourTimer.
// A number falls when the hands meet. The player has one full rotation, until they meet again, to put it back.
public class HourTimer : MonoBehaviour
{
    public DropNumber clock;       // drag MinuteHand here
    public DoorAlarm doorAlarm;    // drag HutDetails here, it takes a ball away
    public GameObject timerBar;    // the bar and its text
    public Transform fill;         // the coloured part of the bar
    public Color goodColor = new Color(0.07f, 0.55f, 0.55f);
    public Color hurryColor = new Color(0.83f, 0.16f, 0.1f);

    float fullSize;           // how long the full bar is
    float leftEnd;            // where its left end is
    float shown = 1f;         // follows the time smoothly
    bool checkedNow = false;  // did I check this rotation already?

    void Start()
    {
        fullSize = fill.localScale.x;
        leftEnd = fill.localPosition.x - fullSize / 2f;
    }

    void FixedUpdate()
    {
        // how far the minute hand went since the hands met: 0 = just met, 360 = they meet again
        float turned = Mathf.Repeat(clock.hourHand.eulerAngles.z - clock.transform.eulerAngles.z, 360f);
        bool mustPutBack = clock.LooseLetters() > 0 && !clock.itIsTwelve; // is a letter still loose? (no time limit at 12)

        // one rotation is over: if a letter is still loose, she loses a ball
        if (turned > 356f && !checkedNow)
        {
            checkedNow = true;
            if (mustPutBack) doorAlarm.LoseBall();
        }
        if (turned < 350f) checkedNow = false; // ready for the next rotation

        // show the bar only when something must go back
        timerBar.SetActive(mustPutBack);
        float timeLeft = 1f - turned / 360f; // 1 = full, 0 = no time
        shown = mustPutBack ? Mathf.MoveTowards(shown, timeLeft, 3f * Time.fixedDeltaTime) : 1f;

        // the left end stays, the right end gets shorter
        fill.localScale = new Vector3(fullSize * shown, fill.localScale.y, 1f);
        fill.localPosition = new Vector3(leftEnd + fullSize * shown / 2f, fill.localPosition.y, fill.localPosition.z);
        fill.GetComponent<SpriteRenderer>().color = shown < 0.3f ? hurryColor : goodColor;
    }
}
