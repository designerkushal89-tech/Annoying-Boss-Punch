using UnityEngine;
using UnityEngine.SceneManagement;

// Temporary IMGUI HUD for the early playable loop. A Canvas/TMP HUD will replace it later.
public class PrototypeHUD : MonoBehaviour
{
    GUIStyle style;
    GUIStyle buttonStyle;
    int ragdollTargetCount;
    int ragdollKOs;
    int currentLevel = 1;
    bool managerStartedLevel;

    public static bool HandleLockedTap(Vector2 screenPosition)
    {
        PrototypeHUD hud = FindFirstObjectByType<PrototypeHUD>();
        if (hud == null || !hud.IsLevelComplete()) return false;
        Vector2 guiPosition = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
        if (LevelManager.I != null)
        {
            if (hud.RetryButtonRect().Contains(guiPosition)) LevelManager.I.RetryLevel();
            else if (hud.NextButtonRect().Contains(guiPosition) && LevelManager.I.HasNextLevel) LevelManager.I.NextLevel();
            else return false;
        }
        else if (hud.FallbackButtonRect().Contains(guiPosition))
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        else return false;
        return true;
    }

    void OnEnable()
    {
        GameEvents.EnemyKnockedOut += OnRagdollKO;
        GameEvents.EnemySpawned += OnRagdollSpawned;
        GameEvents.LevelStarted += OnLevelStarted;
    }

    void OnDisable()
    {
        GameEvents.EnemyKnockedOut -= OnRagdollKO;
        GameEvents.EnemySpawned -= OnRagdollSpawned;
        GameEvents.LevelStarted -= OnLevelStarted;
    }

    void Start()
    {
        if (managerStartedLevel) return;
        ragdollTargetCount = FindObjectsByType<RagdollEnemy>(FindObjectsSortMode.None).Length;
    }

    void OnLevelStarted(int levelNumber, int targetCount)
    {
        managerStartedLevel = true;
        currentLevel = levelNumber;
        ragdollTargetCount = targetCount;
        ragdollKOs = 0;
        PunchController.InputLocked = false;
    }

    void OnRagdollKO(RagdollEnemy enemy)
    {
        if (enemy == null || enemy.gameObject.scene != gameObject.scene) return;
        ragdollKOs++;
    }

    void OnRagdollSpawned(RagdollEnemy enemy)
    {
        if (enemy == null || enemy.gameObject.scene != gameObject.scene) return;
        ragdollTargetCount++;
    }

    void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.fontSize = Mathf.Max(20, Screen.height / 28);
            style.fontStyle = FontStyle.Bold;
            style.normal.textColor = Color.white;
        }

        bool usingRagdolls = ragdollTargetCount > 0;
        int targetCount = usingRagdolls ? ragdollTargetCount : PrototypeBossTarget.TargetCount;
        int totalKOs = usingRagdolls ? ragdollKOs : PrototypeBossTarget.TotalKOs;
        bool levelComplete = targetCount > 0 && totalKOs >= targetCount && WaveSpawner.PendingTotal <= 0;

        GUI.Label(new Rect(24, 20, 260, 50), "LEVEL " + currentLevel, style);
        GUI.Label(new Rect(Screen.width - 210, 20, 190, 50), "KO  " + totalKOs + " / " + targetCount, style);
        GUI.Label(new Rect(Screen.width - 210, 58, 190, 40), "BEST " + SaveService.GetBestKOs(currentLevel), style);

        if (levelComplete)
        {
            PunchController.InputLocked = true;
            GUI.Box(new Rect(Screen.width * .16f, Screen.height * .34f, Screen.width * .68f, Screen.height * .34f), "");
            GUI.Label(new Rect(0, Screen.height * .37f, Screen.width, 64), "LEVEL COMPLETE!", CenteredStyle());
            if (LevelManager.I != null)
            {
                GUI.Button(RetryButtonRect(), "RETRY", ButtonStyle());
                GUI.Button(NextButtonRect(), LevelManager.I.HasNextLevel ? "NEXT LEVEL" : "ALL CLEAR", ButtonStyle());
            }
            else GUI.Button(FallbackButtonRect(), "PLAY AGAIN", ButtonStyle());
        }
        else
            GUI.Label(new Rect(0, Screen.height - 92, Screen.width, 60), CurrentHintText(), CenteredStyle());
    }

    string CurrentHintText()
    {
        if (LevelManager.I != null && LevelManager.I.CurrentLevel != null)
        {
            LevelHint levelHint = LevelManager.I.CurrentLevel.GetComponent<LevelHint>();
            if (levelHint != null && !string.IsNullOrEmpty(levelHint.hint)) return levelHint.hint;
        }
        switch (currentLevel)
        {
            case 2: return "BREAK THE SHELLS, THEN FIGHT";
            case 3: return "PUNCH THE BUTTON TO OPEN THE DOOR";
            case 4: return "HIT THE BOUNCING BOSSES";
            case 5: return "THE ARMORED BOSS TAKES TWO HITS";
            case 6: return "PUNCH THE BOSSES WHEN THEY POP UP";
            case 7: return "HIT THEM MID-JUMP";
            case 8: return "HIT THE KART DRIVERS";
            case 9: return "SMASH THE ICE, THEN THE BOSS";
            case 10: return "FINAL: 3-HIT BOSS + SKY BACKUP";
            case 11: return "HIT EACH BUTTON TO OPEN ITS DOOR";
            case 12: return "THEY KEEP COMING: KO ALL SIX";
            case 13: return "KNOCK THE PILOTS OFF THEIR PLANES";
            case 14: return "SMACK THE CUP OR PHONE, THEN KO";
            case 15: return "SAVE THEM FROM THE UFOS";
            default: return "TAP A BOSS TO PUNCH";
        }
    }

    GUIStyle CenteredStyle()
    {
        GUIStyle s = new GUIStyle(style ?? GUI.skin.label);
        s.alignment = TextAnchor.MiddleCenter;
        s.fontSize = Mathf.Max(22, Screen.height / 24);
        s.normal.textColor = Color.white;
        return s;
    }

    GUIStyle ButtonStyle()
    {
        if (buttonStyle == null)
        {
            buttonStyle = new GUIStyle(GUI.skin.button);
            buttonStyle.fontSize = Mathf.Max(18, Screen.height / 34);
            buttonStyle.fontStyle = FontStyle.Bold;
        }
        return buttonStyle;
    }

    bool IsLevelComplete()
    {
        bool usingRagdolls = ragdollTargetCount > 0;
        int targetCount = usingRagdolls ? ragdollTargetCount : PrototypeBossTarget.TargetCount;
        int totalKOs = usingRagdolls ? ragdollKOs : PrototypeBossTarget.TotalKOs;
        return targetCount > 0 && totalKOs >= targetCount && WaveSpawner.PendingTotal <= 0;
    }

    Rect RetryButtonRect() => new Rect(Screen.width * .20f, Screen.height * .52f, Screen.width * .28f, 56);
    Rect NextButtonRect() => new Rect(Screen.width * .52f, Screen.height * .52f, Screen.width * .28f, 56);
    Rect FallbackButtonRect() => new Rect(Screen.width * .34f, Screen.height * .52f, Screen.width * .32f, 56);
}
