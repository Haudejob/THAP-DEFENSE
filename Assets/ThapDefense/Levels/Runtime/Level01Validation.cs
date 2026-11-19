using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using ThapDefense.Coursework;
namespace ThapDefense.Levels {
// Runs against the real authored Level_01 in both Editor and the separate Windows build.
public class Level01Validation:MonoBehaviour {
 public static bool Completed {get;private set;}
 public static bool Passed {get;private set;}
 GameManager game;LevelMap level;float started;bool player;int checks;
 readonly List<string> failures=new List<string>();readonly List<string> evidence=new List<string>();
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Install(){if(Array.IndexOf(Environment.GetCommandLineArgs(),"--level01-smoke")<0)return;var runner=new GameObject("Level01 Player Validation").AddComponent<Level01Validation>();runner.player=true;}
 void Awake(){Completed=Passed=false;started=Time.realtimeSinceStartup;Application.runInBackground=true;Application.logMessageReceived+=OnLog;}
 void OnLog(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert)failures.Add("Console: "+message);}
 void Check(bool ok,string name){checks++;if(!ok)failures.Add(name);}
 IEnumerator Start(){
  while(Time.realtimeSinceStartup-started<30){game=FindAnyObjectByType<GameManager>();if(game&&game.Initialized)break;yield return null;}
  if(!game||!game.Initialized){failures.Add("Level initialization timeout");Finish();yield break;}
  level=FindAnyObjectByType<LevelScene>().level;game.TestMode=true;
  Check(level.Validate().Count==0,"Level validation");Check(level.map.name=="map_level_01","Original map selected");Check(game.waypoints.Length==level.waypoints.Length&&game.waypoints.Length>11,"Independent refined route");
  Check(game.database.towers.Length==4&&game.database.enemies.Length==4&&game.database.waves.Length==5,"Four towers/four enemies/five waves retained");
  Check(game.database!=level.gameplay&&game.database.levels.Length==1,"Gameplay database cloned");
  var background=GameObject.Find("Level Map").GetComponent<SpriteRenderer>();Check(background.sprite==level.map&&Mathf.Abs(background.transform.localScale.x-background.transform.localScale.y)<.00001f,"Map uniform scale preserves exact aspect");
  bool reference=false;foreach(var sr in FindObjectsByType<SpriteRenderer>())if(sr.sprite&&sr.sprite.name.Contains("waypoints"))reference=true;Check(!reference,"Reference diagram never displayed");
  var camera=Camera.main;Check(camera.orthographic&&Mathf.Approximately(camera.orthographicSize,5),"Orthographic camera configured");
  var left=camera.WorldToViewportPoint(level.World(Vector2.zero));var right=camera.WorldToViewportPoint(level.World(Vector2.one));Check(left.x>=-.0001f&&right.x<=1.0001f&&left.y<=1.0001f&&right.y>=-.0001f,"Whole map fits viewport");
  Check(game.waypoints[0].position==level.World(level.spawn)&&game.waypoints[game.waypoints.Length-1].position==level.World(level.castle),"Spawn and End converted from top-left UV correctly");
  Check(game.castleVisual.position==level.World(level.castle),"Castle at End");
  game.ui.play.onClick.Invoke();Check(game.Flow.State==GameState.Ready&&game.Economy.Gold==level.startingGold&&game.Castle.HP==level.castleHP,"Play button starts authored economy/HP");
  var walker=game.Spawn(EnemyType.Goblin,100);int steps=0;bool follows=true;
  while(walker.IsAlive&&steps++<20000){walker.Advance(.025f);if(!walker.IsAlive)break;float distance=float.PositiveInfinity;for(int i=1;i<game.waypoints.Length;i++)distance=Mathf.Min(distance,LevelMap.SegmentDistance(walker.transform.position,game.waypoints[i-1].position,game.waypoints[i].position));if(distance>.001f)follows=false;}
  Check(follows&&game.Escaped==1&&steps<20000,"Enemy traverses complete new polyline without corner cutting");evidence.Add("Route traversal steps="+steps+"; waypoints="+level.waypoints.Length);
  game.Begin();
  for(int i=0;i<game.sites.Length;i++){bool inside=false;foreach(var zone in level.buildZones)if(LevelMap.Contains(zone.vertices,level.towerSites[i]))inside=true;Check(inside&&game.IsLegalSite(game.sites[i]),"Authored build site "+i);}
  var fake=new GameObject("Unauthored road/obstacle site").AddComponent<BuildSite>();fake.transform.position=game.waypoints[15].position;Check(!game.Build(fake),"Cannot place arbitrary tower on road");fake.transform.position=level.World(new Vector2(.08f,.85f));Check(!game.Build(fake),"Cannot build on obstacle/non-whitelisted terrain");Destroy(fake.gameObject);
  var first=game.sites[0];var original=first.transform.position;first.transform.position=game.waypoints[10].position;yield return null;Check(first.transform.position==original,"Authored sites cannot be moved onto road during play");
  foreach(TowerType type in Enum.GetValues(typeof(TowerType))){game.Economy.ResetGold(9999);game.ChooseTower(type);Check(game.Build(first),"Build "+type);var tower=first.Tower;Check(!game.Build(first),"No overlapping tower "+type);game.Economy.ResetGold(0);Check(!game.Upgrade(tower),"Insufficient upgrade gold "+type);game.Economy.ResetGold(9999);Check(game.Upgrade(tower)&&game.Upgrade(tower)&&!game.Upgrade(tower)&&tower.Level==3,"Three upgrade levels "+type);
   var target=game.Spawn(EnemyType.Goblin,100);target.transform.position=tower.transform.position+Vector3.right*.7f;float hp=target.HP;var shot=tower.FireAt(target);Check(shot&&shot.Flying,"Projectile created "+type);if(shot)shot.Impact();Check(target.HP<hp,"Tower damage "+type);if(type==TowerType.Ice)Check(target.SpeedFactor<1,"Ice slow retained");target.ReceiveDamage(999999,DamageType.Magic,1);
   yield return null;Physics2D.SyncTransforms();Canvas.ForceUpdateCanvases();var hits=new List<RaycastResult>();EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=camera.WorldToScreenPoint(tower.transform.position)},hits);Check(hits.Count>0&&hits[0].gameObject.GetComponentInParent<TowerAgent>()==tower,"Mouse/touch selection hits tower "+type);Check(game.Sell(tower),"Sell tower "+type);
  }
  game.Begin();int gold=game.Economy.Gold;var enemy=game.Spawn(EnemyType.Goblin);enemy.ReceiveDamage(99999,DamageType.Magic,1);Check(game.Economy.Gold==gold+enemy.Definition.reward,"Kill gold");gold=game.Economy.Gold;int health=game.Castle.HP;enemy=game.Spawn(EnemyType.Orc);enemy.Advance(1000);Check(game.Economy.Gold==gold&&game.Castle.HP==health-2,"Escape hurts castle without gold");
  var boss=game.Spawn(EnemyType.Boss);yield return new WaitForSeconds(.2f);Check(game.Boss==boss&&game.ui.bossPanel.activeSelf,"Boss health HUD");
  game.ui.ShowSettings();Check(game.Flow.State==GameState.Paused&&Time.timeScale==0,"Settings pause");game.ui.CloseModal();Check(game.Flow.State==GameState.Ready,"Resume after settings");bool muted=game.audioManager.Muted;game.audioManager.ToggleMute();Check(game.audioManager.Muted!=muted,"Audio mute");game.audioManager.ToggleMute();
  game.Begin();float deadline=Time.realtimeSinceStartup+100;bool[] seen=new bool[4];int damageEvents=0;Time.timeScale=12;
  while(!game.Flow.IsTerminal&&Time.realtimeSinceStartup<deadline){foreach(var e in game.Enemies){seen[(int)e.Definition.type]=true;if(e.HealthFraction<.99f)damageEvents++;}CourseValidation.AutoStrategy(game);if(game.Flow.State==GameState.Ready)game.waves.StartNext();Time.timeScale=12;yield return null;}
  string victory=$"state={game.Flow.State}; waves={game.waves.Current}; spawned={game.Spawned}; kills={game.Kills}; escaped={game.Escaped}; HP={game.Castle.HP}; gold={game.Economy.Gold}";evidence.Add("Fair match: "+victory);
  Check(game.Flow.State==GameState.Victory&&game.waves.Current==5,"Five-wave victory with earned gold only: "+victory);Check(game.Kills+game.Escaped==game.database.EnemyCount&&game.Enemies.Count==0,"All waves fully resolved");Check(damageEvents>0&&game.Kills>0,"Automatic tower combat damages and kills enemies");for(int i=0;i<4;i++)Check(seen[i],"Authored enemy type appears "+(EnemyType)i);
  yield return null;Check(game.ui.modal.gameObject.activeSelf&&game.ui.modalTitle.text.Contains("CHIẾN THẮNG"),"Victory UI");
  game.Restart();Check(game.Economy.Gold==level.startingGold&&game.Castle.HP==level.castleHP&&game.waves.Current==0,"Restart resets level");Time.timeScale=12;deadline=Time.realtimeSinceStartup+100;
  while(!game.Flow.IsTerminal&&Time.realtimeSinceStartup<deadline){if(game.Flow.State==GameState.Ready)game.waves.StartNext();Time.timeScale=12;yield return null;}
  yield return null;Check(game.Flow.State==GameState.Defeat&&game.Castle.HP==0&&game.Kills==0,"Real undefended Game Over");Check(game.ui.modal.gameObject.activeSelf&&game.ui.modalTitle.text.Contains("THẤT THỦ"),"Game Over UI");Check(!game.Build(game.sites[0]),"Terminal state blocks building");
  game.ReturnToMenu();Check(game.Flow.State==GameState.Menu&&game.Enemies.Count==0,"Return to menu cleans actors");
  // Leave a clean gameplay view for visual inspection without saving runtime changes.
  game.Begin();game.ChooseTower(TowerType.Archer);game.Build(game.sites[0]);game.ChooseTower(TowerType.Magic);game.Build(game.sites[1]);game.ChooseTower(TowerType.Archer);Time.timeScale=1;yield return null;
  if(player&&Array.IndexOf(Environment.GetCommandLineArgs(),"--level01-capture")>=0){ScreenCapture.CaptureScreenshot(Path.Combine(Path.GetDirectoryName(Application.dataPath),"Level01Gameplay.png"));yield return new WaitForSecondsRealtime(.5f);}
  Finish();
 }
 void Update(){if(!Completed&&Time.realtimeSinceStartup-started>240){failures.Add("Global test timeout");Finish();}}
 void Finish(){if(Completed)return;Completed=true;Passed=failures.Count==0;Time.timeScale=1;Application.logMessageReceived-=OnLog;string report=(Passed?"PASS ":"FAIL ")+checks+" checks\n"+string.Join("\n",evidence)+"\n"+string.Join("\n",failures);string output=player?Path.Combine(Path.GetDirectoryName(Application.dataPath),"Level01PlayerTests.txt"):"Logs/Level01PlayTests.txt";File.WriteAllText(output,report);Debug.Log("THAP_LEVEL01_TEST "+report);if(player)Application.Quit(Passed?0:1);}
 void OnDestroy(){Application.logMessageReceived-=OnLog;}
}
}


