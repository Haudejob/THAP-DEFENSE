using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
namespace ThapDefense.Coursework {
public class CourseValidation : MonoBehaviour {
    public static bool Completed {get;private set;}
    public static bool Passed {get;private set;}
    public string outputPath;
    readonly List<string> failures=new List<string>();
    GameManager game;
    float started;
    int checks;
    string matchSummary;
    bool player;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Install() {
        if(Array.IndexOf(Environment.GetCommandLineArgs(),"--course-smoke")<0) return;
        var runner=new GameObject("Course Player Validation").AddComponent<CourseValidation>();
        runner.player=true; runner.outputPath=Path.Combine(Path.GetDirectoryName(Application.dataPath),"CoursePlayerTests.txt");
    }
    void Awake() {Completed=Passed=false; started=Time.realtimeSinceStartup; Application.runInBackground=true; Application.logMessageReceived+=OnLog;}
    void OnLog(string message,string trace,LogType type) {if(type==LogType.Exception || type==LogType.Error || type==LogType.Assert) failures.Add("Runtime: "+message);}
    void Check(bool condition,string name) {checks++; if(!condition) failures.Add(name);}
    IEnumerator Start() {
        while(Time.realtimeSinceStartup-started<30) {game=FindAnyObjectByType<GameManager>(); if(game && game.Initialized) break; yield return null;}
        if(!game || !game.Initialized) {failures.Add("Scene initialization timeout"); Finish(); yield break;}
        game.TestMode=true;
        Check(game.database.ValidateData()==null,"Database validation");
        Check(game.database.towers.Length==4 && game.database.enemies.Length==4,"Four towers/four enemies");
        Check(game.database.EnemyCount>=1 && game.database.waves.Length>=5,"Configurable waves");
        Check(EventSystem.current && EventSystem.current.GetComponent<InputSystemUIInputModule>(),"Mouse/touch input module");
        Check(game.ui.safeRoot.GetComponent<SafeAreaPanel>() && Camera.main.GetComponent<LandscapeCamera>() && Camera.main.GetComponent<Physics2DRaycaster>(),"Safe area, 16:9 camera and world tower selection");
        Check(game.ui.GetComponent<UnityEngine.Canvas>()!=null && game.ui.towerButtons.Length==4,"Canvas and four tower buttons");
        Check(game.Flow.State==GameState.Menu,"Initial menu state");
        var topBar=(RectTransform)game.ui.safeRoot.Find("HUD/Top Bar");
        Check(topBar.anchorMin.x==0 && topBar.anchorMax.x==1 && topBar.sizeDelta.x<0,"HUD stretches inside safe area");
        Check(game.Begin(0),"Begin level");
        int initialGold=game.database.levels[0].startingGold;
        Check(game.Economy.Gold==initialGold,"Starting gold");
        Check(!game.Economy.TrySpend(-1) && game.Economy.Gold==initialGold,"Negative spending rejected");
        Check(!game.Economy.TrySpend(initialGold+1),"Insufficient spending rejected");
        foreach(var site in game.sites) Check(game.IsLegalSite(site),"Build site outside road");
        var first=game.sites[0]; var saved=first.transform.position;
        first.transform.position=game.roadBounds[0].center; Check(!game.Build(first),"Cannot build on road"); first.transform.position=saved;
        var fake=new GameObject("Invalid site").AddComponent<BuildSite>(); Check(!game.Build(fake),"Cannot build outside designated sites"); Destroy(fake.gameObject);
        foreach(TowerType type in Enum.GetValues(typeof(TowerType))) {
            game.Economy.ResetGold(9999); game.ChooseTower(type); Check(game.Build(first),"Build "+type);
            Check(!first.GetComponent<Collider2D>().enabled,"Occupied site cannot block tower pointer "+type);
            var tower=first.Tower; int balance=game.Economy.Gold;
            yield return null; Physics2D.SyncTransforms(); Canvas.ForceUpdateCanvases();
            var pointer=new PointerEventData(EventSystem.current){position=Camera.main.WorldToScreenPoint(tower.transform.position)};
            var hits=new List<RaycastResult>(); EventSystem.current.RaycastAll(pointer,hits);
            Check(hits.Count>0 && hits[0].gameObject.GetComponentInParent<TowerAgent>()==tower,"EventSystem hits tower body "+type);
            Check(!game.Build(first) && game.Economy.Gold==balance,"No overlap/double spend "+type);
            game.Economy.ResetGold(0); Check(!game.Upgrade(tower) && tower.Level==1,"No funds upgrade "+type);
            game.Economy.ResetGold(9999); float power=tower.Stats.damage,range=tower.Stats.range; int cost=tower.UpgradeCost;
            Check(game.Upgrade(tower) && tower.Level==2 && tower.Stats.damage>power && tower.Stats.range>range && game.Economy.Gold==9999-cost,"Level 2 "+type);
            Check(game.Upgrade(tower) && tower.Level==3 && !game.Upgrade(tower),"Level 3 cap "+type);
            var victim=game.Spawn(EnemyType.Goblin,100); victim.transform.position=tower.transform.position+Vector3.right*.5f;
            float before=victim.HP; var shot=tower.FireAt(victim);
            Check(shot && shot.Flying && victim.HP==before,"Projectile flies before damage "+type);
            if(shot) shot.Impact(); Check(victim.HP<before,"Projectile applies damage "+type);
            if(type==TowerType.Ice) Check(victim.SpeedFactor<1,"Ice applies slow");
            victim.ReceiveDamage(999999,DamageType.Magic,1);
            int refund=tower.SellValue; balance=game.Economy.Gold;
            Check(game.Sell(tower) && game.Economy.Gold==balance+refund && !first.Occupied,"Sell once "+type);
            Check(!game.Sell(tower),"No double sale "+type);
        }
        game.ChooseTower(TowerType.Cannon); game.Economy.ResetGold(9999); game.Build(first);
        var cannon=first.Tower; var splash=new EnemyAgent[3];
        for(int i=0;i<3;i++) {splash[i]=game.Spawn(EnemyType.Skeleton,10); splash[i].transform.position=first.transform.position+Vector3.right*(i==2?2.2f:.4f+i*.4f);}
        cannon.FireAt(splash[0]).Impact();
        Check(splash[0].HealthFraction<1 && splash[1].HealthFraction<1 && splash[2].HealthFraction==1,"AOE respects radius");
        game.Sell(cannon);
        var orc=game.Spawn(EnemyType.Orc,100);
        float physical=orc.ReceiveDamage(100,DamageType.Physical),magic=orc.ReceiveDamage(100,DamageType.Magic),piercing=orc.ReceiveDamage(100,DamageType.Magic,.6f);
        Check(Mathf.Abs(physical-60)<.01f && magic>physical && piercing>magic,"Armor, magic resistance and penetration");
        var slow=game.Spawn(EnemyType.Goblin,100); slow.ApplySlow(.4f,.03f); slow.ApplySlow(.8f,.2f);
        var origin=slow.transform.position; slow.Advance(.1f);
        Check(Mathf.Abs(Vector3.Distance(origin,slow.transform.position)-slow.Definition.speed*.04f)<.002f,"Slow movement distance");
        yield return new WaitForSeconds(.06f); Check(Mathf.Approximately(slow.SpeedFactor,.8f),"Strong slow expires independently");
        yield return new WaitForSeconds(.2f); Check(Mathf.Approximately(slow.SpeedFactor,1),"Slow expires");
        game.Begin(0); game.Economy.ResetGold(9999); game.ChooseTower(TowerType.Archer); game.Build(first);
        var targetingTower=first.Tower;
        var advanced=game.Spawn(EnemyType.Goblin,100); advanced.Advance(.5f); advanced.transform.position=first.transform.position+Vector3.right;
        var strong=game.Spawn(EnemyType.Orc,100); strong.transform.position=first.transform.position+Vector3.right*.2f;
        Check(targetingTower.AcquireTarget()==advanced,"First targeting follows travelled distance");
        targetingTower.CycleTarget(); Check(targetingTower.AcquireTarget()==strong,"Nearest targeting");
        targetingTower.CycleTarget(); Check(targetingTower.AcquireTarget()==strong,"Strongest targeting");
        game.Begin(0); int gold=game.Economy.Gold;
        var reward=game.Spawn(EnemyType.Goblin); reward.ReceiveDamage(9999,DamageType.Physical);
        Check(game.Economy.Gold==gold+game.database.Enemy(EnemyType.Goblin).reward,"Kill reward per type");
        int once=game.Economy.Gold; reward.ReceiveDamage(9999,DamageType.Physical); Check(game.Economy.Gold==once,"No duplicate kill reward");
        var leak=game.Spawn(EnemyType.Orc); int hp=game.Castle.HP; gold=game.Economy.Gold; leak.Advance(1000);
        Check(game.Castle.HP==hp-2 && game.Economy.Gold==gold,"Escape damages castle without reward");
        var boss=game.Spawn(EnemyType.Boss); yield return new WaitForSeconds(.15f);
        Check(game.Boss==boss && game.ui.bossPanel.activeSelf,"Dedicated boss health bar"); hp=game.Castle.HP; boss.Advance(1000);
        Check(game.Castle.HP==hp-6,"Boss has stronger castle damage");
        Check(game.ui.modalCard.GetComponent<UnityEngine.UI.Image>().color.a>=.999f,"Modal card is opaque");
        game.ui.ShowSettings(); Canvas.ForceUpdateCanvases();
        Check(game.ui.volume.handleRect.rect.height>0 && game.ui.volume.handleRect.rect.height<=((RectTransform)game.ui.volume.transform).rect.height,"Volume handle fits track");
        Check(game.Flow.State==GameState.Paused && Time.timeScale==0,"Settings pause gameplay"); game.ui.CloseModal(); Check(game.Flow.State==GameState.Ready,"Settings resumes prior state");
        game.Flow.Pause(); game.ui.ShowSettings(); game.ui.CloseModal(); Check(game.Flow.State==GameState.Paused,"Settings preserves manual pause"); game.Flow.Resume();
        game.Flow.ToggleSpeed(); Check(Time.timeScale==2,"2x speed"); game.Flow.ResetTo(GameState.Ready);
        bool mute=game.audioManager.Muted; game.audioManager.ToggleMute(); Check(game.audioManager.Muted!=mute,"Mute control"); game.audioManager.ToggleMute();
        float volume=game.audioManager.Volume; game.audioManager.SetVolume(.25f); Check(Mathf.Approximately(game.audioManager.Volume,.25f),"Volume control"); game.audioManager.SetVolume(volume);
        // A fair match: restart restores authored starting gold and HP. Strategy spends only earned gold.
        game.Begin(0); Time.timeScale=20;
        float deadline=Time.realtimeSinceStartup+100;
        bool[] seen=new bool[4];
        while(!game.Flow.IsTerminal && Time.realtimeSinceStartup<deadline) {
            foreach(var enemy in game.Enemies) seen[(int)enemy.Definition.type]=true;
            AutoStrategy(game);
            if(game.Flow.State==GameState.Ready) game.waves.StartNext();
            Time.timeScale=20; yield return null;
        }
        string winning=$"state={game.Flow.State} wave={game.waves.Current} kills={game.Kills} escaped={game.Escaped} spawned={game.Spawned} hp={game.Castle.HP} gold={game.Economy.Gold}";
        Check(game.Flow.State==GameState.Victory && game.waves.Current==game.database.waves.Length,"Fair five-wave victory: "+winning);
        Check(game.Kills+game.Escaped==game.database.EnemyCount && game.Enemies.Count==0,"All spawned enemies resolved before victory");
        for(int i=0;i<4;i++) Check(seen[i],"Enemy type in authored waves: "+(EnemyType)i);
        Check(!game.Build(game.sites[0]),"Terminal state blocks building");
        matchSummary=winning; Debug.Log("THAP_COURSE_FAIR_MATCH "+winning);
        game.Restart(); Check(game.Economy.Gold==initialGold && game.Castle.HP==game.Castle.MaxHP && game.waves.Current==0 && game.Enemies.Count==0,"Replay resets match");
        Time.timeScale=20; deadline=Time.realtimeSinceStartup+100;
        while(!game.Flow.IsTerminal && Time.realtimeSinceStartup<deadline) {if(game.Flow.State==GameState.Ready) game.waves.StartNext(); Time.timeScale=20; yield return null;}
        Check(game.Flow.State==GameState.Defeat && game.Castle.HP==0 && game.Kills==0,"Undefended defeat");
        Check(!game.Build(game.sites[0]),"Defeat blocks transactions");
        game.ReturnToMenu(); Check(game.Flow.State==GameState.Menu && game.Enemies.Count==0,"Return to menu clears gameplay");
        Finish();
    }
    public static void AutoStrategy(GameManager game) {
        if(!game.Flow.CanBuild) return;
        TowerType[] loadout={TowerType.Archer,TowerType.Magic,TowerType.Cannon,TowerType.Ice,TowerType.Magic,TowerType.Archer};
        bool full=true;
        for(int i=0;i<game.sites.Length;i++) if(!game.sites[i].Occupied) {
            full=false; var type=loadout[i%loadout.Length]; if(game.Economy.Gold<game.database.Tower(type).price) break;
            game.ChooseTower(type); game.Build(game.sites[i]);
        }
        if(!full) return;
        int[] order={1,4,2,0,5,3};
        for(int level=2;level<=3;level++) foreach(int index in order) if(index<game.sites.Length) {var tower=game.sites[index].Tower; if(tower && tower.Level<level) game.Upgrade(tower);}
    }
    void Update() {if(!Completed && Time.realtimeSinceStartup-started>240) {failures.Add("Global test timeout"); Finish();}}
    void Finish() {
        if(Completed) return; Completed=true; Passed=failures.Count==0; Time.timeScale=1;
        string report=(Passed?"PASS":"FAIL")+ $" {checks} checks\nFair match: {matchSummary}\n"+string.Join("\n",failures);
        if(!string.IsNullOrEmpty(outputPath)) {Directory.CreateDirectory(Path.GetDirectoryName(outputPath)); File.WriteAllText(outputPath,report);}
        Application.logMessageReceived-=OnLog; Debug.Log("THAP_COURSE_TEST "+report);
        if(player) Application.Quit(Passed?0:1);
    }
    void OnDestroy() {Application.logMessageReceived-=OnLog;}
}
}






