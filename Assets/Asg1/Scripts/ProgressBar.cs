using UnityEngine;
using UnityEngine.UI;

public class ProgressBars : MonoBehaviour
{
    [Header("Game Controller")]
    public GameController gameController;

    [Header("Progress Bars")]
    public RectTransform scoreFill;
    public RectTransform healthFill;

    [Header("Health Colours")]
    public Color healthyColor = new Color32(103, 183, 124, 255);
    public Color warningColor = new Color32(230, 179, 76, 255);
    public Color criticalColor = new Color32(224, 91, 91, 255);

    private Image healthImage;

    void Awake()
    {
        if (gameController == null)
        {
            gameController = FindFirstObjectByType<GameController>();
        }

        if (healthFill != null)
        {
            healthImage = healthFill.GetComponent<Image>();
        }
    }

    void LateUpdate()
    {
        if (gameController == null)
            return;

        UpdateScoreBar();
        UpdateHealthBar();
    }

    void UpdateScoreBar()
    {
        if (scoreFill == null)
            return;

        float progress = Mathf.Clamp01(
            (float)gameController.currentScore /
            Mathf.Max(1, gameController.targetScore)
        );

        SetBarProgress(scoreFill, progress);
    }

    void UpdateHealthBar()
    {
        if (healthFill == null)
            return;

        float progress = Mathf.Clamp01(
            gameController.currentHealth /
            Mathf.Max(1, gameController.maxHealth)
        );

        SetBarProgress(healthFill, progress);

        if (healthImage != null)
        {
            if (progress > 0.5f)
            {
                healthImage.color = healthyColor;
            }
            else if (progress > 0.25f)
            {
                healthImage.color = warningColor;
            }
            else
            {
                healthImage.color = criticalColor;
            }
        }
    }

    void SetBarProgress(RectTransform fill, float progress)
    {
        fill.anchorMin = Vector2.zero;
        fill.anchorMax = new Vector2(progress, 1f);

        fill.offsetMin = Vector2.zero;
        fill.offsetMax = Vector2.zero;
    }
}