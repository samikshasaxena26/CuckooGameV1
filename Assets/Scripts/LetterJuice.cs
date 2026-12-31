using System.Collections.Generic;
using UnityEngine;

// This script is on RomanNumbers.
// It makes the letters feel alive: they squash when they bounce, and change colour when they fall or get picked.
public class LetterJuice : MonoBehaviour
{
    public Color fallColor = new Color(0.83f, 0.26f, 0.07f);  // colour of a falling letter
    public Color pickColor = new Color(0.07f, 0.55f, 0.55f);  // colour of the letter in her beak
    public float squash = 0.35f;      // how much a letter squashes when it bounces
    public AudioSource bounceSound;   // soft tok when a letter bounces

    [HideInInspector] public Rigidbody2D picked;  // the letter in her beak

    Rigidbody2D[] letters;
    Dictionary<Rigidbody2D, float> wobble = new Dictionary<Rigidbody2D, float>();          // 1 = big squash, 0 = calm
    Dictionary<Rigidbody2D, Vector2> speedBefore = new Dictionary<Rigidbody2D, Vector2>(); // to feel a bounce
    Color normalColor;
    float normalSize;
    float normalRadius;

    void Start()
    {
        letters = GetComponentsInChildren<Rigidbody2D>();
        normalColor = letters[0].GetComponent<SpriteRenderer>().color;
        normalSize = letters[0].transform.localScale.x;
        normalRadius = letters[0].GetComponent<CircleCollider2D>().radius;
        foreach (Rigidbody2D letter in letters)
        {
            wobble[letter] = 0f;
            speedBefore[letter] = Vector2.zero;
        }
    }

    // other scripts call this to make a letter jump like jelly
    public void Pop(Rigidbody2D letter) { wobble[letter] = 1f; }

    void FixedUpdate()
    {
        foreach (Rigidbody2D letter in letters)
        {
            bool loose = letter.bodyType == RigidbodyType2D.Dynamic;
            if (!loose && wobble[letter] <= 0f) continue; // it is calm in its place

            // the speed changed a lot, so it hit something
            if (loose && letter != picked)
            {
                if ((letter.linearVelocity - speedBefore[letter]).magnitude > 2.5f)
                {
                    Pop(letter);
                    if (bounceSound != null) bounceSound.Play();
                }
                speedBefore[letter] = letter.linearVelocity;
            }

            // squash and stretch: wide and short, then thin and tall, then calm
            wobble[letter] = Mathf.Max(0f, wobble[letter] - Time.fixedDeltaTime * 2.5f);
            float amount = wobble[letter] * squash * Mathf.Cos((1f - wobble[letter]) * 14f);

            float wide = normalSize * (1f + amount);
            float tall = normalSize * (1f - amount);
            letter.transform.localScale = new Vector3(wide, tall, 1f);

            // keep the round collider the same size, so the bounce stays fair
            letter.GetComponent<CircleCollider2D>().radius = normalRadius * normalSize / Mathf.Max(wide, tall);

            // colour
            Color color = loose ? fallColor : normalColor;
            if (letter == picked) color = pickColor;
            letter.GetComponent<SpriteRenderer>().color = color;
        }
    }
}
