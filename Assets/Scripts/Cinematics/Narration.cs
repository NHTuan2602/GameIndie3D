using UnityEngine;

// Local Vietnamese system voice, rendered offline. No speech service at runtime.
public static class Narration
{
    public const string Key="TGV.Narration";
    public static bool Enabled=>PlayerPrefs.GetInt(Key,1)==1;
    public static AudioSource Create(GameObject host)
    {
        var source=host.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.spatialBlend=0;
        source.volume=.81f;
        return source;
    }
    public static void Say(AudioSource source,string clip,float slot=0)
    {
        source.Stop();
        if(GameLanguage.Index!=0 || !Enabled)return;
        source.clip=Resources.Load<AudioClip>("TGV/Voice07/"+clip);
        if(!source.clip)return;
        source.pitch=slot<=0?1:Mathf.Max(1,source.clip.length/slot);
        source.Play();
        if(CityTour.Active)Debug.Log($"[Voice] {clip} {source.clip.length:F2}s");
    }
}
