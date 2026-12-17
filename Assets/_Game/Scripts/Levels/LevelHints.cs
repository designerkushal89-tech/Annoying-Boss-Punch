using UnityEngine;

// One place for the per-level hint text. Levels with a LevelHint component use that text;
// Levels 2-15 predate the component and use the table below.
public static class LevelHints
{
    public static string For(int levelNumber, GameObject level)
    {
        if (level != null)
        {
            LevelHint levelHint = level.GetComponent<LevelHint>();
            if (levelHint != null && !string.IsNullOrEmpty(levelHint.hint)) return levelHint.hint;
        }
        switch (levelNumber)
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
            default: return "KNOCK OUT EVERY BOSS";
        }
    }
}
