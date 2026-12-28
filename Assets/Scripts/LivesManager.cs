
using UnityEngine;
using System;

public class LivesManager : MonoBehaviour
{
    [Header("Lives Settings")]
    [SerializeField] private HeartUI[] hearts;
    [SerializeField] private int startingLives = 3;

    private int currentLives;

    public event Action OnGameOver;

    private void Start()
    {
        currentLives = Mathf.Clamp(startingLives, 0, hearts.Length);
        UpdateHearts();

        if (currentLives == 0)
        {
            TriggerGameOver();
        }
    }

    public void LoseLife()
    {
        if (currentLives <= 0)
            return;

        currentLives--;
        UpdateHearts();

        Debug.Log("Lives remaining: " + currentLives);

        if (currentLives == 0)
        {
            TriggerGameOver();
        }
    }

    private void UpdateHearts()
    {
        if (hearts == null)
            return;

        for (int i = 0; i < hearts.Length; i++)
        {
            if (hearts[i] != null)
            {
                hearts[i].SetFilled(i < currentLives);
            }
        }
    }

    private void TriggerGameOver()
    {
        Debug.Log("GAME OVER!");
        OnGameOver?.Invoke();
    }

    public void ResetLives()
    {
        if (hearts == null)
            return;

        currentLives = Mathf.Clamp(startingLives, 0, hearts.Length);

        UpdateHearts();
    }
}
