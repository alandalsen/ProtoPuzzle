using UnityEngine;
using UnityEngine.UI;

public class HeartUI : MonoBehaviour
{
    [Header("Heart Sprites")]
    [SerializeField] private Image heartImage;
    [SerializeField] private Sprite filledSprite;
    [SerializeField] private Sprite emptySprite;

    public void SetFilled(bool isFilled)
    {
        heartImage.sprite = isFilled ? filledSprite : emptySprite;
    }
}
