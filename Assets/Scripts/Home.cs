
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class Home : MonoBehaviour
{
    [Header("Start Game Text")]
    [SerializeField] private TMP_Text startGameText;
    [SerializeField] private float blinkSpeed = 2.5f;
    [SerializeField] private float minimumAlpha = 0.2f;

    private Color originalColor;

    private void Start()
    {
        if (startGameText != null)
            originalColor = startGameText.color;
    }

    private void Update()
    {
        if (startGameText == null)
            return;

        float alpha = Mathf.Lerp(
            minimumAlpha,
            1f,
            (Mathf.Sin(Time.time * blinkSpeed) + 1f) / 2f
        );

        Color newColor = originalColor;
        newColor.a = alpha;

        startGameText.color = newColor;
    }

    public void PlayGame()
    {
        PlayerPrefs.SetInt("CurrentLevel", 1);
        PlayerPrefs.Save();

        SceneManager.LoadScene("Game");
    }
}
