using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public int kills; public float time;
    public int level = 1, gears, gearsForNext = 5;
    bool over, choosing;
    int pendingLevels;
    List<Upgrade> choices;
    GameUI ui;

    void Awake()
    {
        Instance = this; Time.timeScale = 1f; Upgrades.Reset();
        level = 1; gears = 0; gearsForNext = 5;      // (don't trust values serialized in the scene)
        ui = FindFirstObjectByType<GameUI>(FindObjectsInactive.Include);
    }

    void Start()
    {
        PlayerTank.Instance.Health.Died += _ => OnPlayerDied();
        if (ui) { ui.levelUpRoot.SetActive(false); ui.gameOverRoot.SetActive(false); }
    }

    void OnPlayerDied()
    {
        over = true;
        if (choosing) { choosing = false; Time.timeScale = 1f; if (ui) ui.HideChoices(); }
        if (ui) ui.ShowGameOver(level, kills, time, Restart);
    }

    public void Restart() { Time.timeScale = 1f; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

    public void AddKill()
    {
        kills++;
        var p = PlayerTank.Instance;
        if (p && !p.Health.IsDead) p.Health.Heal(1.5f);
    }

    public void AddGears(int n)
    {
        if (over) return;
        gears += n;
        while (gears >= gearsForNext)
        {
            gears -= gearsForNext;
            level++;
            gearsForNext = 5 + (level - 1) * 3;
            pendingLevels++;
        }
        if (!choosing && pendingLevels > 0) BeginChoice();
    }

    void BeginChoice()
    {
        choices = Upgrades.Roll(3);
        if (choices.Count == 0) { pendingLevels = 0; return; }
        choosing = true;
        Time.timeScale = 0f;
        if (ui) ui.ShowChoices(choices, Pick);
    }

    void Pick(int i)
    {
        if (!choosing || i < 0 || i >= choices.Count) return;
        var u = choices[i];
        u.taken++; u.apply(PlayerTank.Instance);
        pendingLevels--;
        choosing = false; Time.timeScale = 1f;
        if (ui) ui.HideChoices();
        if (pendingLevels > 0) BeginChoice();
    }

    void Update()
    {
        if (!over && !choosing) time += Time.deltaTime;
        var k = Keyboard.current;
        if (over && k != null && k.rKey.wasPressedThisFrame) Restart();
        if (choosing && k != null)
        {
            if (k.digit1Key.wasPressedThisFrame) Pick(0);
            else if (k.digit2Key.wasPressedThisFrame) Pick(1);
            else if (k.digit3Key.wasPressedThisFrame) Pick(2);
        }

        var p = PlayerTank.Instance;
        if (ui && p)
        {
            ui.SetHealth(p.Health.current, p.Health.max);
            ui.SetXp(gears, gearsForNext, level);
            ui.SetStats(kills, time);
        }
    }
}
