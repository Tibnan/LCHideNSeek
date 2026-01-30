using LCHideAndSeekMod.Core.PlayerStats;
using System;
using System.Collections;
using TMPro;
using UnityEngine;
using System.Linq;
using LCHideAndSeekMod.Core;
using System.Collections.Generic;
using UnityEngine.UI;

public class EndGameStatsUI : MonoBehaviour
{
    public static EndGameStatsUI Instance;

    private List<TextMeshProUGUI> playerTexts = new List<TextMeshProUGUI>();
    private List<TextMeshProUGUI> statTexts = new List<TextMeshProUGUI>();

    private TextMeshProUGUI RoundNumber;
    private TextMeshProUGUI RoundTime;
    private TextMeshProUGUI WinnerText;

    private Image uiBase;

    public void Awake()
    {
        //this.gameObject.SetActive(false);
        Instance = this;
        this.uiBase = this.gameObject.GetComponentInChildren<Image>();

        TextMeshProUGUI[] fields = GetComponentsInChildren<TextMeshProUGUI>();

        for (int i = 0; i < 5; i++)
        {
            fields[i].maxVisibleLines = 4;
            playerTexts.Add(fields[i]);
        }

        for (int i = 9; i > 4; i--)
        {
            fields[i].maxVisibleLines = 4;
            statTexts.Add(fields[i]);
        }

        RoundNumber = fields[10];
        RoundTime = fields[11];
        WinnerText = fields[12];
        this.HideAll();
    }

    private void HideAll()
    {
        this.uiBase.enabled = false;

        foreach (TextMeshProUGUI tmpro in playerTexts)
        {
            tmpro.enabled = false;
        }

        foreach (TextMeshProUGUI tmpro in statTexts)
        {
            tmpro.enabled = false;
        }

        RoundNumber.enabled = false;
        RoundTime.enabled = false;
        WinnerText.enabled = false;
    }

    public void Display()
    {
        //ModBase.mls.LogError("DISPLAY EVENT CALLED");
        this.FillWithStats();
        this.StartCoroutine(this.DisplayStats());
    }

    private void FillWithStats()
    {
        //ModBase.mls.LogError(String.Format("FILLING UI WITH {0} STATS", PlayerStatManager.Instance.Stats.Count));
        for (int i = 0; i < PlayerStatManager.Instance.Stats.Count; i++)
        {
            StatBase stat = PlayerStatManager.Instance.Stats.ElementAt(i);

            playerTexts.ElementAt(i).text = stat.Player.playerUsername;
            statTexts.ElementAt(i).text = String.Format("Tier {0}: {1}", stat.GetTier(), stat.GetComment());
        }

        RoundNumber.text = Convert.ToString(GameManager.RoundCount - 1);
        RoundTime.text = PlayerStatManager.Instance.MatchTime;

        int num = GameManager.Instance.Result;
        WinnerText.text = num == 0 ? "Hiders Win!" : num == 1 ? "Seekers Win!" : "Draw!";
    }

    private IEnumerator DisplayStats()
    {
        this.uiBase.enabled = true;
        this.WinnerText.enabled = true;
        yield return new WaitForSeconds(0.5f);
        for (int i = 0; i < 5; i++)
        {
            playerTexts[i].enabled = true;
            yield return new WaitForSeconds(1f);
            statTexts[i].enabled = true;
        }
        yield return new WaitForSeconds(0.2f);
        this.RoundNumber.enabled = true;
        yield return new WaitForSeconds(0.2f);
        this.RoundTime.enabled = true;

        yield return new WaitForSeconds(3f);
        this.HideAll();
    }

    public void OnDisable()
    {
        try
        {
            foreach (TextMeshProUGUI tx in playerTexts)
            {
                tx.text = "";
            }

            foreach (TextMeshProUGUI tx in statTexts)
            {
                tx.text = "";
            }

            RoundNumber.text = "";
            RoundTime.text = "";
            WinnerText.text = "";
        }
        catch (Exception ex)
        {
            return;
        }
    }
}
