using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Serializable]
    public struct CarPreset
    {
        public string carName;
        public CarThrust carPrefab;
        public float engineForce;
        public float turnTorque;
        public float tireGrip;
        public float maxSteerAngle;
        public CarThrust.DriveType driveType;
    }

    [Header("Car & Spawn Settings")]
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private CarPreset[] carPresets = new CarPreset[3];

    [Header("References")]
    [SerializeField] private UIManager uiManager;
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private CarThrust spawnedCar;
    private Rigidbody carRb;
    private CarPreset activePreset;
    private float elapsedTime;
    private bool isRacing;
    private bool passedCheckpoint;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        SpawnSelectedCar();
        elapsedTime = 0f;
        passedCheckpoint = false;
        isRacing = true;
    }

    private void Update()
    {
        if (!isRacing) return;

        elapsedTime += Time.deltaTime;
        uiManager.UpdateTimer(elapsedTime);
    }

    private void SpawnSelectedCar()
    {
        int index = Mathf.Clamp(GameData.SelectedCarIndex, 0, carPresets.Length - 1);
        activePreset = carPresets[index];

        spawnedCar = Instantiate(activePreset.carPrefab, spawnPoint.position, spawnPoint.rotation);
        carRb = spawnedCar.GetComponent<Rigidbody>();

        spawnedCar.ApplyCarSettings(
            activePreset.engineForce,
            activePreset.turnTorque,
            activePreset.tireGrip,
            activePreset.maxSteerAngle,
            activePreset.driveType
        );

        uiManager.SetActiveCar(spawnedCar);
    }

    public void ReachCheckpoint()
    {
        if (!isRacing) return;
        passedCheckpoint = true;
    }

    public void RespawnAtStart()
    {
        if (!isRacing || spawnedCar == null) return;

        passedCheckpoint = false;
        carRb.linearVelocity = Vector3.zero;
        carRb.angularVelocity = Vector3.zero;
        spawnedCar.transform.SetPositionAndRotation(spawnPoint.position, spawnPoint.rotation);
    }

    public void CompleteRace()
    {
        if (!isRacing || !passedCheckpoint) return;
        isRacing = false;

        carRb.linearDamping = 2f;

        List<string> leaderboard = SaveAndGetHighScores(activePreset.carName, elapsedTime);
        uiManager.ShowFinishScreen(activePreset.carName, elapsedTime, leaderboard);
    }

    private List<string> SaveAndGetHighScores(string carName, float time)
    {
        List<(float time, string entry)> scores = new List<(float, string)>();

        for (int i = 0; i < 5; i++)
        {
            if (PlayerPrefs.HasKey($"HighScore_Time_{i}"))
            {
                float t = PlayerPrefs.GetFloat($"HighScore_Time_{i}");
                string c = PlayerPrefs.GetString($"HighScore_Car_{i}");
                scores.Add((t, c));
            }
        }

        scores.Add((time, carName));
        scores = scores.OrderBy(s => s.time).Take(5).ToList();

        List<string> formatted = new List<string>();
        for (int i = 0; i < scores.Count; i++)
        {
            PlayerPrefs.SetFloat($"HighScore_Time_{i}", scores[i].time);
            PlayerPrefs.SetString($"HighScore_Car_{i}", scores[i].entry);

            int mins = Mathf.FloorToInt(scores[i].time / 60f);
            float secs = scores[i].time % 60f;
            formatted.Add($"{mins:00}:{secs:00.00} - {scores[i].entry}");
        }
        PlayerPrefs.Save();

        return formatted;
    }

    public void RestartTrack() => SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    public void ReturnToMainMenu() => SceneManager.LoadScene(mainMenuSceneName);
}