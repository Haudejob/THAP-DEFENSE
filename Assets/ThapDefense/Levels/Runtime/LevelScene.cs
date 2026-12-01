using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using ThapDefense.Coursework;
namespace ThapDefense.Levels {
public class LevelScene : MonoBehaviour {
 public LevelMap level;
 public SpriteRenderer editPreview;
 public EnemyAgent enemyPrefab;
 public TowerAgent towerPrefab;
 public Projectile projectilePrefab;
 public string Status {get;private set;}
 GameDatabase liveDatabase;
 void Start() {
  if(editPreview)editPreview.gameObject.SetActive(false);
  var errors=level?level.Validate():new System.Collections.Generic.List<string>{"Chưa gán dữ liệu Level."};
  if(!enemyPrefab||!towerPrefab||!projectilePrefab) errors.Add("Thiếu prefab gameplay.");
  if(errors.Count>0) {Status=string.Join("\n",errors);Waiting();return;}
  Status="Ready"; Build();
 }
 void Waiting() {
  var canvas=new GameObject("Level Preparation Status",typeof(Canvas),typeof(CanvasScaler));
  canvas.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
  var scaler=canvas.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
  var r=UIFactory.Stretch(canvas.transform,"Panel");UIFactory.Panel(r,new Color(.04f,.07f,.11f));
  UIFactory.Label(r,"Waiting",new Vector2(.5f,.5f),Vector2.zero,new Vector2(1450,850),"THAP DEFENSE — "+(level?level.levelId:"Level")+"\n\nĐang chờ Map và dữ liệu bố trí do bạn cung cấp.\n\n"+Status,30,TextAnchor.MiddleCenter);
 }
 void Build() {
  var camera=Camera.main;camera.orthographic=true;camera.orthographicSize=level.worldHeight/2;camera.transform.position=new Vector3(0,0,-10);
  if(!camera.GetComponent<Physics2DRaycaster>())camera.gameObject.AddComponent<Physics2DRaycaster>();
  if(!camera.GetComponent<LandscapeCamera>())camera.gameObject.AddComponent<LandscapeCamera>();
  if(!EventSystem.current)new GameObject("Level Input",typeof(EventSystem),typeof(InputSystemUIInputModule));
  var background=new GameObject("Level Map").AddComponent<SpriteRenderer>();background.transform.SetParent(transform,false);background.sprite=level.map;background.sortingOrder=-20;
  background.transform.localScale=new Vector3(level.worldHeight/level.map.bounds.size.y,level.worldHeight/level.map.bounds.size.y,1);
  var root=new GameObject("Independent Level Gameplay");root.SetActive(false);root.transform.SetParent(transform,false);
  var game=root.AddComponent<GameManager>();
  liveDatabase=Instantiate(level.gameplay);
  liveDatabase.Enemy(EnemyType.Boss).displayName = "VOLCANIC ORC KING";
  foreach (var tower in liveDatabase.towers) tower.projectileSpeed *= .75f;
  liveDatabase.levels=new[]{new ThapDefense.Coursework.LevelDefinition{title=level.levelId,description="Bản đồ độc lập",startingGold=level.startingGold,castleHP=level.castleHP,healthMultiplier=level.enemyHealthMultiplier}};
  game.database=liveDatabase;game.enemyPrefab=enemyPrefab;game.towerPrefab=towerPrefab;game.projectilePrefab=projectilePrefab;
  game.waves=root.AddComponent<WaveManager>();game.audioManager=root.AddComponent<AudioManager>();
  game.waypoints=new Transform[level.waypoints.Length];
  for(int i=0;i<game.waypoints.Length;i++) {var p=new GameObject("Waypoint_"+i.ToString("00")).transform;p.SetParent(root.transform,false);p.position=level.World(level.waypoints[i]);game.waypoints[i]=p;}
  var routes = level.alternateRoutes;
  if (routes != null && routes.Length > 0) {
   game.alternatePaths = new Vector3[routes.Length][];
   for (int i = 0; i < routes.Length; i++)
    game.alternatePaths[i] = Array.ConvertAll(routes[i].points, level.World);
  }
  game.sites=new BuildSite[level.towerSites.Length];
  for(int i=0;i<game.sites.Length;i++) {var p=new GameObject("BuildSite_"+i.ToString("00"));p.transform.SetParent(root.transform,false);p.transform.position=level.World(level.towerSites[i]);var sr=p.AddComponent<SpriteRenderer>();sr.sprite=ThapDefense.DemoArt.Disc;sr.color=Color.clear;sr.sortingOrder=4;p.transform.localScale=Vector3.one*level.towerRadius*2;p.AddComponent<CircleCollider2D>().radius=.5f;game.sites[i]=p.AddComponent<BuildSite>();}
  // Fixed sites were checked against exact segments, avoiding diagonal-road bounding boxes.
  game.roadBounds=Array.Empty<Bounds>();
  var castle=new GameObject("Level Castle");castle.transform.SetParent(root.transform,false);castle.transform.position=level.World(level.castle);castle.AddComponent<CastleView>().useLevelArt = true;game.castleVisual=castle.transform;
  game.UseMordrak = level.levelId == "Level_03";
  if (game.UseMordrak) {
   var boss = liveDatabase.Enemy(EnemyType.Boss);
   boss.displayName = "MORDRAK";
  }
  game.UseAshstormDragon = level.levelId == "Level_02";
  game.ui=UIFactory.Build(game, sceneLevelPicker: true, singleRowHud: game.UseMordrak);
  ((RectTransform)game.ui.inspector.transform).anchoredPosition=new Vector2(24,22);
  game.UseTowerSheets=true;
  root.AddComponent<ReinforcementSkill>().Initialize(game, Array.ConvertAll(level.extraRallyPoints ?? Array.Empty<Vector2>(), level.World));
  root.AddComponent<LevelMusic>().Initialize(game.ui);
  LevelFrameSkin.Apply(game.ui);
  root.SetActive(true);
  game.gameObject.AddComponent<LevelSiteGuard>().Initialize(game,level);
 }
 void OnDestroy(){if(liveDatabase)Destroy(liveDatabase);}
 void OnDrawGizmosSelected() {if(!level||level.waypoints==null)return;Gizmos.color=Color.yellow;for(int i=0;i<level.waypoints.Length;i++){var p=level.World(level.waypoints[i]);Gizmos.DrawWireSphere(p,.08f);if(i>0)Gizmos.DrawLine(level.World(level.waypoints[i-1]),p);}}
}
}








