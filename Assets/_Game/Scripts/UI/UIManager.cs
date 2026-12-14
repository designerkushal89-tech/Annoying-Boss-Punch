using System.Collections;
using TMPro;
using UnityEngine;

// Put on Canvas. Wire buttons in the Inspector:
// NextLevelButton -> OnNextLevel, SettingsButton -> OpenPanel(SettingsPanel), Close -> ClosePanel(SettingsPanel).
public class UIManager : MonoBehaviour
{
    public TMP_Text levelText;
    public TMP_Text koText;
    public GameObject tapToHit;
    public GameObject completePanel;
    public Transform nextLevelButton;

    void Update()
    {
        if (tapToHit.activeSelf)
        {
            float s = 1f + 0.1f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f / 0.8f);
            tapToHit.transform.localScale = Vector3.one * s;
            if (Input.GetMouseButtonDown(0)) tapToHit.SetActive(false);
        }
    }

    public void ShowLevel(int number)
    {
        levelText.text = "LEVEL " + number;
        tapToHit.SetActive(true);
        completePanel.SetActive(false);
    }

    public void SetKO(int value, bool animate)
    {
        koText.text = value.ToString();
        if (animate) StartCoroutine(Pop(koText.transform, 0.3f, 0.2f));
    }

    public void ShowComplete()
    {
        PunchController.InputLocked = true;
        completePanel.SetActive(true);
        StartCoroutine(PopIn(nextLevelButton, 0.35f));
    }

    public void OnNextLevel()
    {
        completePanel.SetActive(false);
        LevelManager.I.NextLevel();   // also keeps input locked for 0.3s
    }

    public void OpenPanel(GameObject panel)
    {
        panel.SetActive(true);
        Time.timeScale = 0f;
        PunchController.InputLocked = true;
        StartCoroutine(PopIn(panel.transform, 0.2f));
    }

    public void ClosePanel(GameObject panel)
    {
        panel.SetActive(false);
        Time.timeScale = 1f;
        PunchController.InputLocked = false;
    }

    static IEnumerator Pop(Transform t, float amount, float time)
    {
        for (float x = 0f; x < time; x += Time.unscaledDeltaTime)
        {
            t.localScale = Vector3.one * (1f + amount * Mathf.Sin(x / time * Mathf.PI));
            yield return null;
        }
        t.localScale = Vector3.one;
    }

    static IEnumerator PopIn(Transform t, float time)
    {
        for (float x = 0f; x < time; x += Time.unscaledDeltaTime)
        {
            float p = x / time;
            float back = 1f + 2.7f * Mathf.Pow(p - 1f, 3f) + 1.7f * Mathf.Pow(p - 1f, 2f); // ease-out-back
            t.localScale = Vector3.one * back;
            yield return null;
        }
        t.localScale = Vector3.one;
    }
}
