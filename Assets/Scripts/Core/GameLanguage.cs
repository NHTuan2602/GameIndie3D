using UnityEngine;

public static class GameLanguage
{
    public static int Index => Mathf.Clamp(PlayerPrefs.GetInt("TGV.Language",0),0,2);
    public static string V(string vi, string en, string es)
        => Index switch { 1 => en, 2 => es, _ => vi };
    public static bool Subtitles => PlayerPrefs.GetInt("TGV.Subtitles",1)!=0;
    public static bool ReduceMotion => PlayerPrefs.GetInt("TGV.ReduceMotion",0)!=0;
}
