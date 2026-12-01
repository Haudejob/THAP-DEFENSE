using System.Collections.Generic;
using UnityEngine;
namespace ThapDefense.Coursework {
[RequireComponent(typeof(GameFlow),typeof(Economy),typeof(CastleHealth))]
public class GameManager : MonoBehaviour {
    public GameDatabase database;
    public Transform[] waypoints;
    public System.Func<EnemyAgent, bool> EnemyBlocker;
    public bool UseTowerSheets { get; set; }
    public BuildSite[] sites;
    public Bounds[] roadBounds;
    public EnemyAgent enemyPrefab;
    public TowerAgent towerPrefab;
    public Projectile projectilePrefab;
    public WaveManager waves;
    public GameUI ui;
    public AudioManager audioManager;
    public Transform castleVisual;
    public GameFlow Flow {get;private set;}
    public Economy Economy {get;private set;}
    public CastleHealth Castle {get;private set;}
    public readonly List<EnemyAgent> Enemies=new List<EnemyAgent>();
    public TowerType ChosenTower {get;private set;}
    public TowerAgent SelectedTower {get;private set;}
    public int LevelIndex {get;private set;}
    public int Kills {get;private set;}
    public int Escaped {get;private set;}
    public int Spawned {get;private set;}
    public bool TestMode;
    public bool Initialized {get;private set;}
    public Transform RuntimeRoot {get;private set;}
    public EnemyAgent Boss {get;private set;}
    public bool ChallengeUnlocked=>PlayerPrefs.GetInt("THAP.CompletedNormal",0)==1;
    void Awake() {
        Flow=GetComponent<GameFlow>(); Economy=GetComponent<Economy>(); Castle=GetComponent<CastleHealth>();
        Application.targetFrameRate=60; QualitySettings.vSyncCount=0;
        if(Application.isMobilePlatform) Screen.orientation=ScreenOrientation.LandscapeLeft;
    }
    void Start() {
        SpriteLibrary.ClearCache();
        if(!database) {database=ScriptableObject.CreateInstance<GameDatabase>(); database.SetDefaults();}
        string error=database.ValidateData();
        if(error!=null || waypoints==null || waypoints.Length<2 || sites==null || sites.Length==0 || !enemyPrefab || !towerPrefab || !projectilePrefab || !waves || !ui || !audioManager) {
            Debug.LogError("THAP CONFIG: "+(error??"Thiếu tham chiếu scene")); enabled=false; return;
        }
        if(castleVisual) castleVisual.GetComponent<CastleView>()?.Initialize();
        waves.Initialize(this); audioManager.Initialize(this); ui.Initialize(this);
        Initialized=true; ReturnToMenu();
    }
    public bool Begin(int level=0) {
        if(!Initialized || level<0 || level>=database.levels.Length || (level>0 && !ChallengeUnlocked && !TestMode)) return false;
        Cleanup(); LevelIndex=level; ChosenTower=TowerType.Archer;
        var definition=database.levels[level]; Economy.ResetGold(definition.startingGold); Castle.ResetHealth(definition.castleHP);
        Kills=Escaped=Spawned=0; Boss=null; RuntimeRoot=new GameObject("Live Gameplay").transform; RuntimeRoot.SetParent(transform,false);
        Flow.ResetTo(GameState.Ready); waves.ResetWaves(); ui.ShowGameplay(); return true;
    }
    public void ReturnToMenu() {Cleanup(); Flow.ResetTo(GameState.Menu); ui.ShowMenu();}
    public void Restart() {Begin(LevelIndex);}
    public void ChooseTower(TowerType type) {ChosenTower=type; SelectedTower=null;}
    public void Select(TowerAgent tower) {if(Flow.CanBuild && tower && tower.Owner==this) SelectedTower=tower;}
    public bool IsLegalSite(BuildSite site) {
        if(!site || System.Array.IndexOf(sites,site)<0) return false;
        if(roadBounds!=null) foreach(var road in roadBounds) if(road.Contains(site.transform.position)) return false;
        return true;
    }
    public bool Build(BuildSite site) {
        if(!Flow.CanBuild || !IsLegalSite(site) || site.Occupied) return false;
        var definition=database.Tower(ChosenTower);
        if(!Economy.TrySpend(definition.price)) return false;
        var tower=Instantiate(towerPrefab,site.transform.position,Quaternion.identity,RuntimeRoot);
        tower.Initialize(this,site,definition); site.Tower=tower; site.SetVisible(false); SelectedTower=tower;
        Sound(Cue.Build); Effect(site.transform.position,definition.color); return true;
    }
    public bool Upgrade(TowerAgent tower) {
        if(!Flow.CanBuild || !tower || tower.Owner!=this || !tower.Site || tower.Site.Tower!=tower || tower.Level>=3) return false;
        if(!Economy.TrySpend(tower.UpgradeCost)) return false;
        tower.LevelUp(); Sound(Cue.Upgrade); return true;
    }
    public bool Sell(TowerAgent tower) {
        if(!Flow.CanBuild || !tower || tower.Owner!=this || !tower.Site || tower.Site.Tower!=tower) return false;
        Economy.Reward(tower.SellValue); tower.Site.Tower=null; tower.Site.SetVisible(true);
        if(SelectedTower==tower) SelectedTower=null;
        tower.gameObject.SetActive(false); Destroy(tower.gameObject); Sound(Cue.Sell); return true;
    }
    public EnemyAgent Spawn(EnemyType type,float hpMultiplier=1, float laneOffset=0) {
        if(!RuntimeRoot || Flow.IsTerminal || Flow.State==GameState.Menu) return null;
        var enemy=Instantiate(enemyPrefab,LanePoint(0,laneOffset),Quaternion.identity,RuntimeRoot);
        enemy.Initialize(this,database.Enemy(type),hpMultiplier,laneOffset); Enemies.Add(enemy); Spawned++; ui.RegisterEnemy(enemy);
        if(type==EnemyType.Boss) Boss=enemy; return enemy;
    }
    public Vector3 LanePoint(int index, float offset) {
        var point = waypoints[index].position;
        if (offset == 0) return point;
        var direction = (waypoints[Mathf.Min(index + 1, waypoints.Length - 1)].position
            - waypoints[Mathf.Max(0, index - 1)].position).normalized;
        return point + new Vector3(-direction.y, direction.x) * offset;
    }
    public void Resolve(EnemyAgent enemy,bool killed) {
        if(!enemy || !Enemies.Remove(enemy)) return;
        if(killed) {Kills++; Economy.Reward(enemy.Definition.reward); Effect(enemy.transform.position,new Color(1,.8f,.2f));}
        else {Escaped++; Castle.Damage(enemy.Definition.castleDamage); Sound(Cue.HitBase);}
        if(Boss==enemy) Boss=null;
        enemy.gameObject.SetActive(false); Destroy(enemy.gameObject);
        if(Castle.HP<=0) End(false);
    }
    public void End(bool victory) {
        if(Flow.IsTerminal) return;
        waves.StopWaves(); Flow.Set(victory?GameState.Victory:GameState.Defeat);
        if(victory && !TestMode && LevelIndex==0) {PlayerPrefs.SetInt("THAP.CompletedNormal",1); PlayerPrefs.Save();}
        Sound(victory?Cue.Win:Cue.Lose);
        Debug.Log($"THAP_COURSE_RESULT victory={victory} wave={waves.Current} kills={Kills} escaped={Escaped} spawned={Spawned} hp={Castle.HP}");
    }
    public void Sound(Cue cue) {if(audioManager && !TestMode) audioManager.Play(cue);}
    public void Effect(Vector3 point,Color color) {if(!TestMode) DemoArt.Burst(point,color,4);}
    void Cleanup() {
        if(waves) waves.StopWaves();
        foreach(var enemy in Enemies) if(enemy) enemy.gameObject.SetActive(false);
        Enemies.Clear(); SelectedTower=null; Boss=null;
        if(sites!=null) foreach(var site in sites) if(site) {if(site.Tower) site.Tower.gameObject.SetActive(false); site.Tower=null; site.SetVisible(true);}
        if(RuntimeRoot) {RuntimeRoot.gameObject.SetActive(false); Destroy(RuntimeRoot.gameObject);} RuntimeRoot=null;
    }
    void OnApplicationPause(bool paused) {if(paused && Initialized) Flow.Pause();}
    void OnDestroy() {Time.timeScale=1;}
}
}





