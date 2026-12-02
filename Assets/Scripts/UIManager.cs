using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{
    [Header("Panels")]
    [SerializeField] private GameObject hudPanel;
    [SerializeField] private GameObject finishPanel;

    [Header("HUD Elements")]
    [SerializeField] private TextMeshProUGUI speedText;
    [SerializeField] private TextMeshProUGUI timerText;

    [Header("Finish Elements")]
    [SerializeField] private TextMeshProUGUI summaryText;
    [SerializeField] private TextMeshProUGUI leaderboardText;

    private CarThrust activeCar;

    private void Start()
    {
        hudPanel.SetActive(true);
        finishPanel.SetActive(false);
    }

    private void Update()
    {
        if (hudPanel.activeSelf && activeCar != null)
        {
            speedText.text = $"{Mathf.RoundToInt(activeCar.SpeedKmh)} KM/H";
        }
    }

    public void SetActiveCar(CarThrust car) => activeCar = car;

    public void UpdateTimer(float time)
    {
        int mins = Mathf.FloorToInt(time / 60f);
        float secs = time % 60f;
        timerText.text = $"{mins:00}:{secs:00.00}";
    }

    public void ShowFinishScreen(string carName, float finalTime, List<string> highScores)
    {
        hudPanel.SetActive(false);
        finishPanel.SetActive(true);

        int mins = Mathf.FloorToInt(finalTime / 60f);
        float secs = finalTime % 60f;
        summaryText.text = $"Car Used: {carName}\nTime Taken: {mins:00}:{secs:00.00}";

        leaderboardText.text = "HIGH SCORES\n\n";
        for (int i = 0; i < highScores.Count; i++)
        {
            leaderboardText.text += $"{i + 1}. {highScores[i]}\n";
        }
    }
}