using UnityEngine;

// Put in each level scene: tells the game which level's map is loaded.
[DefaultExecutionOrder(-100)]
public class LevelInfo : MonoBehaviour
{
    public int level = 1;

    // When testing Level 2 straight from the editor (no evolve screen), J uses this skill
    public string defaultJSkill = "wide_wave";
    public string defaultKSkill = "long_beam";   // same for K when testing Level 3 directly
    public string defaultLSkill = "tractor_beam"; // same for L when testing Level 4 directly

    public static LevelInfo Instance { get; private set; }

    void Awake()
    {
        Instance = this;
        LevelMap.Current = LevelMap.ByNumber(level);
    }
}
