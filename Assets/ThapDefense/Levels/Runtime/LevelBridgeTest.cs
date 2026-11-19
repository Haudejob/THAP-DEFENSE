#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using ThapDefense.Coursework;
namespace ThapDefense.Levels.Editor {
// Synthetic test fixtures live only in memory; nothing is saved into Level_01.
public class LevelBridgeTest:MonoBehaviour {
 public static bool Completed,Passed;
 readonly List<string> results=new List<string>();
 LevelMap fixture;Texture2D texture;Sprite sprite;
 void Awake(){Completed=Passed=false;Application.logMessageReceived+=OnLog;var shell=FindAnyObjectByType<LevelScene>();fixture=Instantiate(shell.level);texture=new Texture2D(16,9);sprite=Sprite.Create(texture,new Rect(0,0,16,9),new Vector2(.5f,.5f),16);fixture.map=sprite;fixture.hasSpawn=fixture.hasCastle=true;fixture.spawn=new Vector2(0,.5f);fixture.castle=new Vector2(1,.5f);fixture.waypoints=new[]{fixture.spawn,fixture.castle};fixture.buildZones=new[]{new BuildZone{vertices=new[]{Vector2.zero,Vector2.right,new Vector2(1,.3f),new Vector2(0,.3f)}}};fixture.towerSites=new[]{new Vector2(.5f,.15f)};fixture.startingGold=5000;shell.enabled=false;var root=new GameObject("In-memory Level Bridge Fixture");root.SetActive(false);var controller=root.AddComponent<LevelScene>();controller.level=fixture;controller.enemyPrefab=shell.enemyPrefab;controller.towerPrefab=shell.towerPrefab;controller.projectilePrefab=shell.projectilePrefab;root.SetActive(true);}
 void OnLog(string s,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)results.Add("FAIL Runtime "+s);}
 void Check(bool ok,string s){results.Add((ok?"PASS ":"FAIL ")+s);}
 IEnumerator Start(){yield return null;yield return null;yield return null;try{
  var game=FindAnyObjectByType<GameManager>();Check(game&&game.Initialized,"Adapter initialized existing gameplay components");if(!game||!game.Initialized)throw new Exception("Initialization failed");game.TestMode=true;
  Check(game.database!=fixture.gameplay&&game.database.levels.Length==1,"Database cloned without mutating Coursework");
  Check(game.waypoints.Length==2&&game.waypoints[0].position==fixture.World(fixture.spawn),"Supplied route used exactly");
  Check(game.castleVisual.position==fixture.World(fixture.castle),"Independent Castle position");
  Check(game.Begin()&&game.Economy.Gold==5000,"Per-level economy and HUD start");
  Check(game.Build(game.sites[0]),"Existing tower build on validated level site");
  Check(game.Upgrade(game.sites[0].Tower)&&game.Upgrade(game.sites[0].Tower)&&!game.Upgrade(game.sites[0].Tower),"Existing upgrades and level cap");
  int gold=game.Economy.Gold;var enemy=game.Spawn(EnemyType.Goblin);enemy.ReceiveDamage(100000,DamageType.Magic,1);Check(game.Kills==1&&game.Economy.Gold>gold,"Enemy kill grants gold on new route");
  gold=game.Economy.Gold;int hp=game.Castle.HP;enemy=game.Spawn(EnemyType.Goblin);enemy.Advance(1000);Check(game.Escaped==1&&game.Economy.Gold==gold&&game.Castle.HP<hp,"Escape damages Castle without gold reward");
  Check(game.waves.StartNext(),"Existing wave system starts");game.waves.StopWaves();
  Check(game.ui&&game.audioManager,"Existing HUD and audio attached");
 }catch(Exception e){results.Add("FAIL "+e.Message);}Finish();}
 void Finish(){Passed=!results.Exists(x=>x.StartsWith("FAIL"));Completed=true;File.WriteAllLines("Logs/LevelBridgeTests.txt",results);}
 void OnDestroy(){Application.logMessageReceived-=OnLog;if(fixture)Destroy(fixture);if(sprite)Destroy(sprite);if(texture)Destroy(texture);}
}
}

#endif

