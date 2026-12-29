using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

// Drives the HUD canvas (built by AgentScripts/BuildUI.cs). All visuals live in the scene hierarchy.
public class GameUI : MonoBehaviour
{
    [Serializable]
    public class Card
    {
        public GameObject root;
        public UnityEngine.UI.Button button;
        public TMP_Text number, title, desc, level;
    }

    [Header("HUD")]
    public UnityEngine.UI.Image healthFill;
    public TMP_Text healthText;
    public UnityEngine.UI.Image xpFill;
    public TMP_Text levelText, gearsText, killsText, timeText;

    [Header("Level up")]
    public GameObject levelUpRoot;
    public Card[] cards;

    [Header("Game over")]
    public GameObject gameOverRoot;
    public TMP_Text overTitle, overStats;
    public UnityEngine.UI.Button restartButton;

    float shownHealth = -1f, shownXp = -1f;

    public void SetHealth(float cur, float max)
    {
        float f = Mathf.Clamp01(cur / Mathf.Max(1f, max));
        shownHealth = shownHealth < 0 ? f : Mathf.MoveTowards(shownHealth, f, 2.5f * Time.unscaledDeltaTime);
        healthFill.fillAmount = shownHealth;
        // green when healthy, amber then red as it drains
        healthFill.color = f > 0.5f ? new Color(0.55f, 1f, 0.45f) : f > 0.25f ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 0.3f, 0.2f);
        healthText.text = $"{Mathf.CeilToInt(Mathf.Max(0f, cur))} / {Mathf.CeilToInt(max)}";
    }

    public void SetXp(int gears, int needed, int level)
    {
        float f = Mathf.Clamp01(gears / (float)Mathf.Max(1, needed));
        shownXp = shownXp < 0 ? f : (f < shownXp ? f : Mathf.MoveTowards(shownXp, f, 3f * Time.unscaledDeltaTime));
        xpFill.fillAmount = shownXp;
        levelText.text = $"LV {level}";
        gearsText.text = $"{gears} / {needed}";
    }

    public void SetStats(int kills, float time)
    {
        killsText.text = kills.ToString();
        timeText.text = $"{(int)time / 60}:{(int)time % 60:00}";
    }

    public void ShowChoices(List<Upgrade> choices, Action<int> onPick)
    {
        levelUpRoot.SetActive(true);
        for (int i = 0; i < cards.Length; i++)
        {
            var c = cards[i];
            bool has = i < choices.Count;
            c.root.SetActive(has);
            if (!has) continue;
            var u = choices[i];
            c.number.text = (i + 1).ToString();
            c.title.text = u.name.ToUpper();
            c.desc.text = u.desc;
            c.level.text = $"LEVEL {u.taken + 1} / {u.max}";
            int idx = i;
            c.button.onClick.RemoveAllListeners();
            c.button.onClick.AddListener(() => onPick(idx));
        }
    }

    public void HideChoices() { levelUpRoot.SetActive(false); }

    public void ShowGameOver(int level, int kills, float time, Action onRestart)
    {
        gameOverRoot.SetActive(true);
        overStats.text = $"LEVEL {level}     KILLS {kills}     TIME {(int)time / 60}:{(int)time % 60:00}";
        restartButton.onClick.RemoveAllListeners();
        restartButton.onClick.AddListener(() => onRestart());
    }
}
