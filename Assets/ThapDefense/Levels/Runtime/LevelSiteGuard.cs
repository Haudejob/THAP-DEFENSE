using UnityEngine;
using ThapDefense.Coursework;
namespace ThapDefense.Levels {
// Build buttons refer only to authored sites. Keep their world positions immutable during play.
[DefaultExecutionOrder(-200)]
public class LevelSiteGuard:MonoBehaviour {
 GameManager game;Vector3[] positions;
 public void Initialize(GameManager owner,LevelMap level){game=owner;positions=new Vector3[level.towerSites.Length];for(int i=0;i<positions.Length;i++)positions[i]=level.World(level.towerSites[i]);}
 void Update(){if(!game||positions==null)return;for(int i=0;i<positions.Length;i++)if(game.sites[i])game.sites[i].transform.position=positions[i];}
}
}
