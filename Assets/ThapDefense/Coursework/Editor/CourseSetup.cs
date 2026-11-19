using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using ThapDefense.Coursework;
namespace ThapDefense.Coursework.Editor {
[InitializeOnLoad]
public static class CourseSetup {
    public const string ScenePath="Assets/Scenes/Gameplay_Coursework.unity";
    const string Root="Assets/ThapDefense/Coursework";
    static CourseSetup() {EditorApplication.delayCall+=Requested;}
    static void Requested() {
        if(!File.Exists("Logs/Coursework.request") || EditorApplication.isPlayingOrWillChangePlaymode) return;
        for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++) if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty) {Debug.LogWarning("THAP: Lưu scene đang sửa trước khi setup bản Coursework."); return;}
        File.Delete("Logs/Coursework.request"); Setup(); RefreshUIReferences(); ConfigureAndroid(); Validate();
    }
    [MenuItem("THAP DEFENSE/Coursework/1 - Setup Course Scene")]
    public static void Setup() {
        if(File.Exists(ScenePath)) {Debug.Log("Course scene exists; preserved."); return;}
        if(!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Directory.CreateDirectory(Root+"/Data"); Directory.CreateDirectory(Root+"/Prefabs");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Prototype.unity");
        var old=UnityEngine.Object.FindAnyObjectByType<DefenseGame>();
        if(!old) throw new InvalidOperationException("Prototype Systems not found; no source scene will be changed.");
        var positions=old.waypoints.Select(x=>x.position).ToArray();
        var pads=old.GetComponentsInChildren<BuildPad>().Select(x=>x.transform.position).ToArray();
        UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root=new GameObject("THAP DEFENSE - Game Systems");
        var manager=root.AddComponent<GameManager>();
        manager.waves=root.AddComponent<WaveManager>(); manager.audioManager=root.AddComponent<AudioManager>();
        string dbPath=Root+"/Data/GameDatabase.asset";
        var db=AssetDatabase.LoadAssetAtPath<GameDatabase>(dbPath);
        if(!db) {db=ScriptableObject.CreateInstance<GameDatabase>(); db.SetDefaults(); AssetDatabase.CreateAsset(db,dbPath);}
        manager.database=db;
        var route=new GameObject("Course Waypoints").transform; route.SetParent(root.transform);
        manager.waypoints=new Transform[positions.Length];
        for(int i=0;i<positions.Length;i++) {var point=new GameObject("WP_"+i.ToString("00")).transform; point.SetParent(route); point.position=positions[i]; manager.waypoints[i]=point;}
        manager.sites=new BuildSite[pads.Length];
        var sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/ThapDefense/Art/Disc.png");
        for(int i=0;i<pads.Length;i++) {
            var site=new GameObject("Build Site "+i); site.transform.SetParent(root.transform); site.transform.position=pads[i];
            var image=site.AddComponent<SpriteRenderer>(); image.sprite=sprite; image.color=new Color(.2f,.65f,.9f,.65f); image.sortingOrder=3;
            var collider=site.AddComponent<BoxCollider2D>(); collider.size=Vector2.one*.9f; collider.isTrigger=true;
            manager.sites[i]=site.AddComponent<BuildSite>();
        }
        manager.roadBounds=UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Where(x=>x.name.StartsWith("Road_")).Select(x=>{var b=x.bounds; b.Expand(new Vector3(.05f,.05f,2)); return b;}).ToArray();
        manager.enemyPrefab=MakePrefab<EnemyAgent>("EnemyAgent",sprite,go=>{go.AddComponent<CircleCollider2D>().isTrigger=true;});
        manager.towerPrefab=MakePrefab<TowerAgent>("TowerAgent",sprite,go=>{go.AddComponent<BoxCollider2D>().isTrigger=true;});
        manager.projectilePrefab=MakePrefab<Projectile>("Projectile",sprite,null);
        var castle=new GameObject("Castle"); castle.transform.SetParent(root.transform); castle.transform.position=positions[positions.Length-1]+Vector3.left*.2f; castle.AddComponent<CastleView>(); manager.castleVisual=castle.transform;
        if(Camera.main && !Camera.main.GetComponent<LandscapeCamera>()) Camera.main.gameObject.AddComponent<LandscapeCamera>();
        var input=new GameObject("Touch and Mouse EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        input.GetComponent<InputSystemUIInputModule>().AssignDefaultActions();
        manager.ui=UIFactory.Build(manager);
        manager.ui.volume.handleRect.sizeDelta=new Vector2(40,-20);
        foreach(var image in manager.ui.GetComponentsInChildren<UnityEngine.UI.Image>(true)) {
            var c=image.color; if(Mathf.Abs(c.r-.045f)<.001f && Mathf.Abs(c.g-.075f)<.001f && Mathf.Abs(c.b-.12f)<.001f) {c.a=1; image.color=c;}
        }
        PrefabUtility.SaveAsPrefabAsset(manager.ui.gameObject,Root+"/Prefabs/CourseUI.prefab");
        EditorSceneManager.SaveScene(scene,ScenePath); AssetDatabase.SaveAssets();
        Debug.Log("THAP_COURSE_SETUP_OK "+ScenePath);
    }
    static void RefreshUIReferences() {
        EditorSceneManager.OpenScene(ScenePath);
        var manager=UnityEngine.Object.FindAnyObjectByType<GameManager>();
        if(!manager) return;
        if(Camera.main && !Camera.main.GetComponent<Physics2DRaycaster>()) Camera.main.gameObject.AddComponent<Physics2DRaycaster>();
        manager.ui.title.rectTransform.sizeDelta=new Vector2(1120,42); manager.ui.title.fontSize=32;
        var bar=(RectTransform)manager.ui.safeRoot.Find("HUD/Top Bar"); bar.anchorMin=new Vector2(0,1); bar.anchorMax=new Vector2(1,1); bar.sizeDelta=new Vector2(-48,128);
        manager.ui.volume.handleRect.sizeDelta=new Vector2(40,-20);
        foreach(var image in manager.ui.GetComponentsInChildren<UnityEngine.UI.Image>(true)) {
            var c=image.color; if(Mathf.Abs(c.r-.045f)<.001f && Mathf.Abs(c.g-.075f)<.001f && Mathf.Abs(c.b-.12f)<.001f) {c.a=1; image.color=c;}
        }
        PrefabUtility.SaveAsPrefabAsset(manager.ui.gameObject,Root+"/Prefabs/CourseUI.prefab");
        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene); EditorSceneManager.SaveScene(manager.gameObject.scene,ScenePath);
    }
    static T MakePrefab<T>(string name,Sprite sprite,Action<GameObject> extra) where T:Component {
        string path=Root+"/Prefabs/"+name+".prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path); if(existing) return existing.GetComponent<T>();
        var go=new GameObject(name); go.AddComponent<SpriteRenderer>().sprite=sprite; extra?.Invoke(go); go.AddComponent<T>();
        var prefab=PrefabUtility.SaveAsPrefabAsset(go,path); UnityEngine.Object.DestroyImmediate(go); return prefab.GetComponent<T>();
    }
    [MenuItem("THAP DEFENSE/Coursework/2 - Validate Play Mode")]
    public static void Validate() {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(ScenePath); SessionState.SetBool("THAP.CourseTest",true); EditorApplication.EnterPlaymode();
    }
    [MenuItem("THAP DEFENSE/Coursework/3 - Build Windows")]
    public static void BuildWindows() {
        if(EditorApplication.isPlayingOrWillChangePlaymode) {Debug.LogWarning("Stop Play before build."); return;}
        string folder="Builds/CourseworkWindows"; Directory.CreateDirectory(folder);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=folder+"/THAP_DEFENSE.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        string result=report.summary.result+" errors="+report.summary.totalErrors+" bytes="+report.summary.totalSize;
        File.WriteAllText("Logs/CourseWindowsBuild.txt",result); Debug.Log("THAP_COURSE_BUILD "+result);
    }
    [MenuItem("THAP DEFENSE/Coursework/4 - Configure Android")]
    public static void ConfigureAndroid() {
        PlayerSettings.productName="THAP DEFENSE";
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToPortrait=PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=true; PlayerSettings.allowedAutorotateToLandscapeRight=false;
        PlayerSettings.defaultScreenWidth=1280; PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.thapdefense.coursework");
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        bool supported=BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android);
        File.WriteAllText("Logs/AndroidReadiness.txt","LandscapeLeft; ARM64; IL2CPP; min API 26; target API auto; Input System touch UI; scene="+ScenePath+"; Android module="+supported+". APK/device tests not performed.");
        AssetDatabase.SaveAssets(); Debug.Log("THAP_ANDROID_CONFIG module="+supported);
    }
    [MenuItem("THAP DEFENSE/Coursework/5 - Build Android APK")]
    public static void BuildAndroid() {
        ConfigureAndroid();
        if(!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android,BuildTarget.Android)) {Debug.LogWarning("Install Android Build Support + SDK/NDK/OpenJDK for Unity 6000.6.7f1 using Unity Hub first. No APK was built."); return;}
        Directory.CreateDirectory("Builds/Android");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName="Builds/Android/THAP_DEFENSE.apk",target=BuildTarget.Android,options=BuildOptions.None});
        File.WriteAllText("Logs/AndroidBuild.txt",report.summary.result+" errors="+report.summary.totalErrors);
    }
}
[InitializeOnLoad]
public static class CourseTestLifecycle {
    static bool waiting;
    static CourseTestLifecycle() {EditorApplication.playModeStateChanged+=Changed; EditorApplication.update+=Tick;}
    static void Changed(PlayModeStateChange state) {
        if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("THAP.CourseTest",false)) {
            var runner=new GameObject("Course Validation").AddComponent<CourseValidation>(); runner.outputPath="Logs/CoursePlayTests.txt";
        }
        if(state==PlayModeStateChange.EnteredEditMode && SessionState.GetBool("THAP.CourseBuild",false)) {SessionState.SetBool("THAP.CourseBuild",false); EditorApplication.delayCall+=CourseSetup.BuildWindows;}
    }
    static void Tick() {
        if(!SessionState.GetBool("THAP.CourseTest",false) || !EditorApplication.isPlaying) return;
        EditorApplication.QueuePlayerLoopUpdate();
        if(!CourseValidation.Completed) return;
        SessionState.SetBool("THAP.CourseTest",false); SessionState.SetBool("THAP.CourseBuild",CourseValidation.Passed && File.Exists("Logs/CourseBuild.request"));
        if(File.Exists("Logs/CourseBuild.request") && CourseValidation.Passed) File.Delete("Logs/CourseBuild.request");
        EditorApplication.ExitPlaymode();
    }
}
}




