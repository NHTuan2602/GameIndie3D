using UnityEngine;

public enum ObstacleType { InstantDeath, Pothole, Ramp, ItemPickup }

public class Obstacle : MonoBehaviour
{
    public ObstacleType type;
    public float speedChange = 10;
    bool spent;

    void OnTriggerEnter(Collider other)
    {
        if(spent)return;
        var bike=other.GetComponentInParent<EscapeBikeController>();
        var chase=PursuitManager.instance;
        if(!bike || !chase || chase.Finished)return;
        if(type==ObstacleType.Pothole && bike.Airborne)return;
        spent=true;
        switch(type)
        {
            case ObstacleType.InstantDeath:
                chase.GameOver(GameLanguage.V("VA CHẠM","COLLISION","COLISIÓN"));
                return;
            case ObstacleType.Pothole:
                BikeAudioManager.instance?.PlayPothole();
                bike.Slow(speedChange);
                chase.Pothole();
                break;
            case ObstacleType.Ramp:
                bike.Launch();
                return;
            case ObstacleType.ItemPickup:
                chase.UseItemImmediately();
                break;
        }
        Destroy(gameObject);
    }
}
