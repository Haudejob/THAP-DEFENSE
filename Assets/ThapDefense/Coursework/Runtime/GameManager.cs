using System.Collections.Generic;
using UnityEngine;
namespace ThapDefense.Coursework {
[RequireComponent(typeof(GameFlow),typeof(Economy),typeof(CastleHealth))]
public class GameManager : MonoBehaviour {
    public GameDatabase database;
    public Transform[] waypoints;
    public Vector3[][] alternatePaths;
    public System.Func<EnemyAgent, bool> EnemyBlocker;
    public bool UseMordrak { get; set; }
    public bool UseAshstormDragon { get; set; }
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
        Initialized = true;
        if (!ui.ConsumeSelectedScene() || !Begin()) ReturnToMenu();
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
        int route = alternatePaths == null ? 0 : Random.Range(0, alternatePaths.Length + 1);
        if (UseMordrak && type == EnemyType.Boss && alternatePaths?.Length > 0) route = 1;
        var path = route == 0 ? null : alternatePaths[route - 1];
        enemy.Initialize(this,database.Enemy(type),hpMultiplier,laneOffset,path); Enemies.Add(enemy); Spawned++; ui.RegisterEnemy(enemy);
        if (type == EnemyType.Boss) {
            Boss = enemy;
            if (UseAshstormDragon) StartCoroutine(Ashstorm(enemy, RuntimeRoot));
            if (UseMordrak) StartCoroutine(MordrakSiege(enemy, RuntimeRoot));
        }
        return enemy;
    }
    static Sprite[] mordrakEffects;

    static Sprite[] MordrakEffects() {
        if (mordrakEffects != null) return mordrakEffects;
        var asset = Resources.Load<TextAsset>("LevelArt/MordrakShell");
        if (!asset) return null;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(asset.bytes, true) || texture.width != 2172 || texture.height != 724) {
            Destroy(texture);
            return null;
        }
        texture.wrapMode = TextureWrapMode.Clamp;
        mordrakEffects = new Sprite[7];
        for (int i = 0; i < mordrakEffects.Length; i++) {
            int left = Mathf.RoundToInt(i * texture.width / 8f);
            int right = Mathf.RoundToInt((i + 1) * texture.width / 8f);
            var rect = new Rect(left, texture.height - 500, right - left, 240);
            var pivot = i < 3 ? new Vector2(.74f, .57f) : new Vector2(.5f, .08f);
            mordrakEffects[i] = Sprite.Create(texture, rect, pivot, i < 3 ? 540 : 220);
        }
        return mordrakEffects;
    }

    bool SiegeActive(Transform match) => match && RuntimeRoot == match && !Flow.IsTerminal;

    System.Collections.IEnumerator MordrakSiege(EnemyAgent boss, Transform match) {
        float nextVolley = Time.time + 6f;
        while (boss && boss.IsAlive && SiegeActive(match)) {
            if (Time.time < nextVolley) { yield return null; continue; }
            nextVolley = Time.time + 6f;

            var candidates = new List<TowerAgent>();
            foreach (var site in sites)
                if (site && site.Tower) candidates.Add(site.Tower);
            if (candidates.Count == 0) continue;
            var tower = candidates[Random.Range(0, candidates.Count)];
            var targetSite = tower.Site;
            var destination = targetSite.transform.position;

            boss.SetSiegeFrame(1);
            yield return new WaitForSeconds(.18f);
            if (!boss || !boss.IsAlive || !SiegeActive(match)) break;
            boss.SetSiegeFrame(3);
            yield return new WaitForSeconds(.20f);
            if (!boss || !boss.IsAlive || !SiegeActive(match)) break;
            boss.SetSiegeFrame(4);
            StartCoroutine(MordrakShell(boss.transform.position, destination, tower, targetSite, match));
            yield return new WaitForSeconds(.16f);
            if (!boss || !boss.IsAlive || !SiegeActive(match)) break;
            boss.SetSiegeFrame(5);
            yield return new WaitForSeconds(1.54f);
            if (!boss || !boss.IsAlive || !SiegeActive(match)) break;
            boss.SetSiegeFrame(3);
            yield return new WaitForSeconds(.30f);
            if (!boss || !boss.IsAlive || !SiegeActive(match)) break;
            boss.SetSiegeFrame(4);
            StartCoroutine(MordrakShell(boss.transform.position, destination, tower, targetSite, match));
            yield return new WaitForSeconds(.16f);
            if (boss && boss.IsAlive) boss.SetSiegeFrame(-1);
        }
        if (boss && boss.IsAlive) boss.SetSiegeFrame(-1);
    }

    System.Collections.IEnumerator MordrakShell(Vector3 origin, Vector3 destination,
        TowerAgent tower, BuildSite site, Transform match) {
        var frames = MordrakEffects();
        var shot = new GameObject("Mordrak Shell").AddComponent<SpriteRenderer>();
        shot.transform.SetParent(match, false);
        shot.sortingOrder = 25;
        origin += new Vector3(Mathf.Sign(destination.x - origin.x) * .35f, .85f);
        var delta = destination - origin;
        shot.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
        float duration = Mathf.Clamp(delta.magnitude / 12f, .18f, .8f);
        for (float t = 0; t < duration && SiegeActive(match); t += Time.deltaTime) {
            shot.transform.position = Vector3.Lerp(origin, destination, t / duration);
            shot.sprite = frames != null ? frames[(int)(t / .065f) % 3] : DemoArt.Disc;
            yield return null;
        }
        if (SiegeActive(match)) {
            if (site && tower && site.Tower == tower && ++tower.SiegeHits >= tower.Level) {
                site.Tower = null;
                site.SetVisible(true);
                if (SelectedTower == tower) SelectedTower = null;
                tower.gameObject.SetActive(false);
                Destroy(tower.gameObject);
            }
            shot.transform.position = destination;
            shot.transform.rotation = Quaternion.identity;
            if (frames != null) {
                for (int i = 3; i < frames.Length && SiegeActive(match); i++) {
                    shot.sprite = frames[i];
                    yield return new WaitForSeconds(.1f);
                }
            } else Effect(destination, new Color(1f, .45f, .1f));
        }
        if (shot) Destroy(shot.gameObject);
    }

    static Sprite[] ashstormFrames;

    static Sprite[] AshstormFrames() {
        if (ashstormFrames != null) return ashstormFrames;
        var source = Resources.Load<TextAsset>("LevelArt/AshstormImpact");
        if (!source) return null;
        var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        if (!texture.LoadImage(source.bytes, true) || texture.width != 2172 || texture.height != 724) {
            Destroy(texture);
            return null;
        }
        texture.wrapMode = TextureWrapMode.Clamp;
        int[] edges = { 240, 500, 794, 1080, 1370, 1655, 1935 };
        int[] centers = { 367, 650, 950, 1235, 1510, 1810 };
        ashstormFrames = new Sprite[6];
        for (int i = 0; i < ashstormFrames.Length; i++) {
            int width = edges[i + 1] - edges[i];
            ashstormFrames[i] = Sprite.Create(texture, new Rect(edges[i], 0, width, 360),
                new Vector2((centers[i] - edges[i]) / (float)width, 85f / 360f),
                185, 0, SpriteMeshType.FullRect);
        }
        return ashstormFrames;
    }

    System.Collections.IEnumerator Ashstorm(EnemyAgent dragon, Transform matchRoot) {
        dragon.CastAshstorm();
        var candidates = new System.Collections.Generic.List<TowerAgent>();
        foreach (var site in sites)
            if (site && site.Tower) candidates.Add(site.Tower);
        if (candidates.Count == 0) yield break;

        var tower = candidates[Random.Range(0, candidates.Count)];
        var target = tower.Site;
        var frames = AshstormFrames();
        var effect = new GameObject("Ashstorm Mark").AddComponent<SpriteRenderer>();
        effect.transform.SetParent(matchRoot, false);
        effect.transform.position = target.transform.position;
        effect.sortingOrder = 10;

        float time = 0f;
        while (time < 1f && matchRoot && RuntimeRoot == matchRoot && !Flow.IsTerminal) {
            effect.sprite = frames != null ? frames[Mathf.Min(2, (int)(time * 3f))] : DemoArt.Disc;
            if (frames == null) effect.color = new Color(1f, .65f, .15f, .5f);
            yield return null;
            time += Time.deltaTime;
        }
        if (matchRoot && RuntimeRoot == matchRoot && !Flow.IsTerminal) {
            if (target && tower && target.Tower == tower) {
                target.Tower = null;
                target.SetVisible(true);
                if (SelectedTower == tower) SelectedTower = null;
                tower.gameObject.SetActive(false);
                Destroy(tower.gameObject);
            }
            effect.sortingOrder = 25;
            if (frames != null) {
                for (int i = 3; i < frames.Length; i++) {
                    if (!effect || Flow.IsTerminal) break;
                    effect.sprite = frames[i];
                    yield return new WaitForSeconds(.12f);
                }
            } else Effect(effect.transform.position, new Color(1f, .65f, .15f));
        }
        if (effect) Destroy(effect.gameObject);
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





