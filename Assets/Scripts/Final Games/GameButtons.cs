using UnityEngine;
using UnityEngine.InputSystem;     // for the mouse and the keys
using UnityEngine.SceneManagement; // to start the scene again

// This script is on Buttons. Pause (or P) and Restart (or R).
[DefaultExecutionOrder(-10)] // it looks at the click before the bird does
public class GameButtons : MonoBehaviour
{
    public Collider2D pauseButton;
    public Collider2D restartButton;
    public Sprite pausePicture;
    public Sprite playPicture;

    public static bool busy = false; // true = paused, or the mouse is on a button. Then the bird ignores the click

    bool paused = false;

    void Awake()
    {
        busy = false;
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void Update()
    {
        Vector2 mouse = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
        bool clicked = Mouse.current.leftButton.wasPressedThisFrame;
        bool onPause = pauseButton.OverlapPoint(mouse);
        bool onRestart = restartButton.OverlapPoint(mouse);

        if ((clicked && onRestart) || Keyboard.current.rKey.wasPressedThisFrame) Restart();
        else if ((clicked && onPause) || Keyboard.current.pKey.wasPressedThisFrame) Pause();

        busy = paused || onPause || onRestart;
    }

    void Pause()
    {
        if (Time.timeScale == 0f && !paused) return; // Game Over: only Restart works

        paused = !paused;                  // on becomes off, off becomes on
        Time.timeScale = paused ? 0f : 1f; // 0 = everything stops
        AudioListener.pause = paused;      // the sounds stop too
        pauseButton.GetComponent<SpriteRenderer>().sprite = paused ? playPicture : pausePicture;
    }

    void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
