using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using ThapDefense;

[InitializeOnLoad]
public static class DefenseSetup {
    const string ScenePath="Assets/Scenes/Gameplay_Prototype.unity";
    const string Root="Assets/ThapDefense";
    static double started;
    static bool sawPlay;
    static int phase;
    static bool rulesPassed;
    static string victoryDetail;
    static DefenseSetup() { EditorApplication.update += Tick; EditorApplication.delayCall += TryRequested; }
    static void TryRequested() {
        const string request="Logs/Prototype.request";
        if (!File.Exists(request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorSceneManager.GetActiveScene().isDirty) { Debug.LogWarning("THAP_DEFENSE: Save current scene, then use THAP DEFENSE/Create Prototype Scene."); return; }
        File.Delete(request); RunSmoke();
    }
    [MenuItem("THAP DEFENSE/Create Prototype Scene")]
    public static void Create() {
        if (File.Exists(ScenePath)) { Debug.Log("Prototype already exists; keeping existing scene."); return; }
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Root+"/Prefabs"); Directory.CreateDirectory(Root+"/Art");
        EditorSceneManager.OpenScene("Assets/Scenes/Gameplay.unity");
        var root=new GameObject("Prototype Systems");
        var game=root.AddComponent<DefenseGame>();
        var texture=new Texture2D(32,32);
        for (int y=0;y<32;y++) for (int x=0;x<32;x++) texture.SetPixel(x,y,Vector2.Distance(new Vector2(x,y),new Vector2(15.5f,15.5f))<15 ? Color.white : Color.clear);
        texture.Apply();
        string art=Root+"/Art/Disc.png"; File.WriteAllBytes(art,texture.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(art);
        var importer=(TextureImporter)AssetImporter.GetAtPath(art); importer.textureType=TextureImporterType.Sprite; importer.spritePixelsPerUnit=32; importer.alphaIsTransparency=true; importer.SaveAndReimport();
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>(art);
        var enemy=Visual("Enemy",sprite,new Color(.85f,.2f,.22f),.48f); enemy.AddComponent<Enemy>();
        game.enemyPrefab=PrefabUtility.SaveAsPrefabAsset(enemy,Root+"/Prefabs/Enemy.prefab").GetComponent<Enemy>(); UnityEngine.Object.DestroyImmediate(enemy);
        var tower=Visual("Tower",sprite,new Color(.15f,.23f,.4f),.85f); tower.AddComponent<Tower>();
        game.towerPrefab=PrefabUtility.SaveAsPrefabAsset(tower,Root+"/Prefabs/Tower.prefab").GetComponent<Tower>(); UnityEngine.Object.DestroyImmediate(tower);
        var route=new GameObject("Prototype Waypoints"); route.transform.SetParent(root.transform);
        // Explicit corners follow the centres of the seven existing road pieces.
        Vector2[] points={new Vector2(-8.8f,2.5f),new Vector2(-4,2.5f),new Vector2(-4,-2.5f),new Vector2(2,-2.5f),new Vector2(2,2.5f),new Vector2(7.5f,2.5f),new Vector2(7.5f,-1),new Vector2(8.8f,-1)};
        game.waypoints=new Transform[points.Length];
        for(int i=0;i<points.Length;i++) { var wp=new GameObject("WP_"+i.ToString("00")); wp.transform.SetParent(route.transform); wp.transform.position=points[i]; game.waypoints[i]=wp.transform; }
        Vector2[] positions={new Vector2(-5.1f,1.1f),new Vector2(-2.6f,-1.1f),new Vector2(.6f,-1.1f),new Vector2(3.4f,1.1f),new Vector2(6.1f,1.1f),new Vector2(6.1f,-1.2f)};
        foreach(var p in positions) { var pad=Visual("Build Pad",sprite,new Color(.2f,.65f,.9f),.9f); pad.transform.SetParent(root.transform); pad.transform.position=p; pad.AddComponent<BuildPad>(); }
        EditorSceneManager.SaveScene(gameObjectScene(root),ScenePath);
        AssetDatabase.SaveAssets(); Debug.Log("THAP_DEFENSE_SETUP_OK "+ScenePath);
    }
    static UnityEngine.SceneManagement.Scene gameObjectScene(GameObject obj) { return obj.scene; }
    static GameObject Visual(string name,Sprite sprite,Color color,float size) { var go=new GameObject(name); var r=go.AddComponent<SpriteRenderer>(); r.sprite=sprite; r.color=color; r.sortingOrder=10; go.transform.localScale=Vector3.one*size; return go; }
    [MenuItem("THAP DEFENSE/Validate Prototype Play Mode")]
    public static void RunSmoke() {
        if(EditorSceneManager.GetActiveScene().isDirty) { Debug.LogWarning("Save current scene before validation."); return; }
        sawPlay=false; phase=0; rulesPassed=true; Application.logMessageReceived-=OnLog;
        Create(); EditorSceneManager.OpenScene(ScenePath);
        SessionState.SetBool("TD_Smoke",true); SessionState.SetBool("TD_Error",false);
        EditorApplication.EnterPlaymode();
    }
    static void Tick() {
        if(!SessionState.GetBool("TD_Smoke",false) || !EditorApplication.isPlaying) return;
        EditorApplication.QueuePlayerLoopUpdate();
        if(!sawPlay) {
            Application.runInBackground=true; sawPlay=true; started=EditorApplication.timeSinceStartup;
            Application.logMessageReceived+=OnLog;
            var game=UnityEngine.Object.FindAnyObjectByType<DefenseGame>();
            if(!game) {Finish(false,"Missing game"); return;}
            game.AutoTest=true;
            var pads=game.GetComponentsInChildren<BuildPad>();
            var first=pads[0]; game.Build(first);
            int balance=game.gold; game.Build(first);
            rulesPassed &= game.gold==balance;
            game.gold=0; rulesPassed &= !game.Upgrade(first.tower);
            game.gold=80; rulesPassed &= game.Upgrade(first.tower) && first.tower.level==2 && game.gold==0;
            rulesPassed &= game.Sell(first.tower) && game.gold==105 && !first.built;
            game.gold=75; game.ChooseTower(TowerKind.Frost); game.Build(first);
            rulesPassed &= game.gold==0 && first.tower.kind==TowerKind.Frost && first.tower.damage==9;
            game.Sell(first.tower);
            game.gold=100; game.ChooseTower(TowerKind.Mortar); game.Build(first);
            rulesPassed &= game.gold==0 && first.tower.kind==TowerKind.Mortar && first.tower.damage==35;
            var splash=new Enemy[3];
            for(int i=0;i<3;i++) {
                splash[i]=UnityEngine.Object.Instantiate(game.enemyPrefab,game.waypoints[0].position+Vector3.right*(i==2?1.5f:i*.5f),Quaternion.identity,game.transform);
                splash[i].Init(game,100,1); game.enemies.Add(splash[i]);
            }
            first.tower.FireAt(splash[0]);
            rulesPassed &= splash[0].HealthFraction<1 && splash[1].HealthFraction<1 && splash[2].HealthFraction==1;
            foreach(var enemy in splash) enemy.Hit(1000);
            game.Sell(first.tower); game.ChooseTower(TowerKind.Cannon);
            var probe=UnityEngine.Object.Instantiate(game.enemyPrefab,game.waypoints[0].position,Quaternion.identity,game.transform);
            probe.Init(game,100,1); game.enemies.Add(probe);
            probe.Advance(.25f); var before=probe.transform.position; probe.Slow(.5f,2); probe.Advance(.25f);
            rulesPassed &= Mathf.Abs(Vector3.Distance(before,probe.transform.position)-.125f)<.001f;
            probe.Hit(200); game.kills=0;
            game.gold=180;
            foreach(var pad in pads) game.Build(pad);
            game.TogglePause(); rulesPassed &= game.paused && Time.timeScale==0;
            game.TogglePause(); game.ToggleSpeed(); rulesPassed &= !game.paused && Time.timeScale==2;
            game.ToggleSpeed(); Time.timeScale=20;
        }
        var active=UnityEngine.Object.FindAnyObjectByType<DefenseGame>();
        if(active && active.finished) {
            if(phase==0) {
                rulesPassed &= active.wave==5 && active.lives>0 && active.kills>0 && active.kills+active.escaped==55;
                victoryDetail=$"Victory: wave={active.wave}, lives={active.lives}, kills={active.kills}, escaped={active.escaped}";
                active.AutoTest=false; active.Restart();
                rulesPassed &= active.gold==180 && active.lives==15 && active.wave==0 && !active.finished && active.enemies.Count==0 && active.waiting;
                active.RequestWave(); active.AutoTest=true;
                phase=1; started=EditorApplication.timeSinceStartup; Time.timeScale=20;
            } else {
                rulesPassed &= active.lives==0 && active.escaped==15 && active.kills==0;
                Finish(rulesPassed && !SessionState.GetBool("TD_Error",false),victoryDetail+"; economy, three tower types, splash and slow effects, upgrade, sale, pause, speed, replay and defeat checked");
            }
        } else if(EditorApplication.timeSinceStartup-started>100) Finish(false,$"Timeout phase={phase}, wave={active?.wave}, enemies={active?.enemies.Count}");
    }
    static void OnLog(string message,string stack,LogType type) {
        if(type==LogType.Error || type==LogType.Exception || type==LogType.Assert) SessionState.SetBool("TD_Error",true);
    }
    static void Finish(bool ok,string detail) {
        SessionState.SetBool("TD_Smoke",false); Time.timeScale=1; Application.logMessageReceived-=OnLog;
        Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/PrototypeSmoke.txt",(ok?"PASS ":"FAIL ")+detail);
        Debug.Log("THAP_DEFENSE_SMOKE "+(ok?"PASS ":"FAIL ")+detail);
        if(Application.isBatchMode) EditorApplication.Exit(ok?0:1);
        else {EditorApplication.ExitPlaymode(); if(ok) EditorApplication.delayCall+=BuildWhenReady;}
    }
    static void BuildWhenReady() {
        if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) {EditorApplication.delayCall+=BuildWhenReady; return;}
        if(File.Exists("Logs/BuildDemo.request")) {File.Delete("Logs/BuildDemo.request"); BuildDemo();}
    }
    [MenuItem("THAP DEFENSE/Build Windows Demo")]
    public static void BuildDemo() {
        if(EditorApplication.isPlayingOrWillChangePlaymode) {Debug.LogWarning("Stop Play before building."); return;}
        Directory.CreateDirectory("Builds/WindowsDemo");
        var options=new BuildPlayerOptions {
            scenes=new[]{ScenePath}, locationPathName="Builds/WindowsDemo/THAP_DEFENSE.exe",
            target=BuildTarget.StandaloneWindows64, options=BuildOptions.None
        };
        var report=BuildPipeline.BuildPlayer(options);
        string result=report.summary.result+" errors="+report.summary.totalErrors+" bytes="+report.summary.totalSize;
        File.WriteAllText("Logs/WindowsBuild.txt",result); Debug.Log("THAP_DEFENSE_BUILD "+result);
    }
}




