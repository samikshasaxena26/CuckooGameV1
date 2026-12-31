using UnityEngine;
using TMPro;

public class SimpleTimer : MonoBehaviour
{
    public float timeLeft = 60f;   //seconds on the timer
    public TMP_Text timerText;     //the number on screen
    public GameObject endScreen;   //the end screen

    float fullTime; //remembers how much time we started with

    void Start()
    {
        endScreen.SetActive(false); //hide the end screen
        fullTime = timeLeft;
    }

    public void Restart() //give the full time again and start counting
    {
        timeLeft = fullTime;
        enabled = true;
    }

    void Update()
    {
        if (timeLeft <= 0f) return; //already finished

        timeLeft -= Time.deltaTime; //count down
        timerText.text = Mathf.CeilToInt(timeLeft).ToString();

        if (timeLeft <= 0f)
        {
            timerText.text = "0";
            endScreen.SetActive(true); //show the end screen
            Time.timeScale = 0f;       //freeze the game
        }
    }
}