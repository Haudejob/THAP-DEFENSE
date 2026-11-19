using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ThapDefense.Coursework;
namespace ThapDefense.Levels.Editor {
[InitializeOnLoad] public static class LevelPreparationTests {
 static double started;
 static readonly List<string> checks=new List<string>();
 static LevelPreparationTests(){EditorApplication.delayCall+=Requested;EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=Changed;}
 static void Requested(){if(!File.Exists("Logs/LevelPreparation.request")||EditorApplication.isPlayingOrWillChangePlaymode)return;
  foreach(var s in System.Linq.Enumerable.Range(0,UnityEngine.SceneManagement.SceneManager.sceneCount))if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(s).isDirty){Debug.LogWarning("Level preparation waits for clean scenes.");return;}
  File.Delete("Logs/LevelPreparation.request");try{Run();}catch(Exception e){File.WriteAllText("Logs/LevelPreparationTests.txt","FAIL "+e);Debug.LogException(e);}}
 static void Check(bool ok,string label){checks.Add((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
 [MenuItem("THAP DEFENSE/Levels/Run preparation checks")]
 public static void Run(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty){Debug.LogWarning("Save your scene before running Level tests.");return;}checks.Clear();LevelAuthoring.Prepare();EditorSceneManager.OpenScene("Assets/Scenes/Level_01.unity");
  var level=AssetDatabase.LoadAssetAtPath<LevelMap>("Assets/ThapDefense/Levels/Data/Level_01.asset");
  var catalog=AssetDatabase.LoadAssetAtPath<LevelCatalog>("Assets/ThapDefense/Levels/Data/LevelCatalog.asset");if(!catalog){catalog=ScriptableObject.CreateInstance<LevelCatalog>();catalog.levels=new[]{level};AssetDatabase.CreateAsset(catalog,"Assets/ThapDefense/Levels/Data/LevelCatalog.asset");AssetDatabase.SaveAssets();}
  if(level.map){Check(level.Validate().Count==0,"Integrated level validates; use Level01 integration tests for Play Mode.");File.WriteAllLines("Logs/LevelPreparationTests.txt",checks);return;}
  Check(!level.map&&!level.hasSpawn&&!level.hasCastle&&level.waypoints.Length==0&&level.towerSites.Length==0&&level.buildZones.Length==0,"Level_01 contains no invented content");
  Check(level.Validate().Count>0,"Draft refused by readiness validator");
  Check(level.World(Vector2.zero)==new Vector3(-level.worldHeight*8/9,level.worldHeight/2,0),"Top-left UV conversion");
  Check(LevelMap.PixelToUV(new Vector2(1920,1080),new Vector2(1920,1080))==Vector2.one,"Pixel conversion");
  Check(!LevelMap.ValidPoint(new Vector2(float.NaN,0))&&!LevelMap.ValidPoint(new Vector2(1.1f,0)),"Invalid/outside coordinates rejected");
  Check(LevelMap.SelfIntersects(new[]{new Vector2(0,0),new Vector2(1,1),new Vector2(0,1),new Vector2(1,0)},false),"Crossing route rejected");
  Check(!LevelMap.SelfIntersects(new[]{new Vector2(0,0),new Vector2(.5f,.5f),new Vector2(1,0)},false),"Simple route accepted");
  Check(Mathf.Abs(LevelMap.SegmentDistance(new Vector2(.5f,1),Vector2.zero,Vector2.right)-1)<.00001f,"Exact road distance");
  Check(LevelMap.Contains(new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up},new Vector2(.5f,.5f)),"Polygon build zone membership");
  var fixture=UnityEngine.Object.Instantiate(level);
  try{fixture.hasSpawn=fixture.hasCastle=true;fixture.spawn=new Vector2(0,.5f);fixture.castle=new Vector2(1,.5f);fixture.waypoints=new[]{fixture.spawn,fixture.castle};fixture.buildZones=new[]{new BuildZone{vertices=new[]{Vector2.zero,Vector2.right,new Vector2(1,.3f),new Vector2(0,.3f)}}};fixture.towerSites=new[]{new Vector2(.5f,.15f)};
   Check(fixture.Validate(false).Count==0,"In-memory complete geometry accepted (not saved)");
   fixture.towerSites=new[]{new Vector2(.5f,.5f)};Check(fixture.Validate(false).Count>=2,"Road and zone violations rejected");
   fixture.towerSites=new[]{new Vector2(.5f,.15f),new Vector2(.5f,.15f)};Check(fixture.Validate(false).Contains("Các tháp chồng nhau."),"Overlapping sites rejected");
   fixture.castle=Vector2.one;Check(fixture.Validate(false).Contains("Spawn/Castle phải khớp hai đầu đường."),"Endpoint mismatch rejected");
  }finally{UnityEngine.Object.DestroyImmediate(fixture);}
  Check(UnityEngine.Object.FindObjectsByType<GameManager>().Length==0,"Independent shell contains no old gameplay rig");
  File.WriteAllLines("Logs/LevelPreparationTests.txt",checks);
  SessionState.SetString("THAP.LevelPrepTest","shell");EditorApplication.EnterPlaymode();
 }
 static void Changed(PlayModeStateChange s){var stage=SessionState.GetString("THAP.LevelPrepTest","");
  if(s==PlayModeStateChange.EnteredPlayMode){started=EditorApplication.timeSinceStartup;if(stage=="bridge")new GameObject("Level Bridge Test").AddComponent<LevelBridgeTest>();if(stage=="course"){var runner=new GameObject("Level Preparation Regression").AddComponent<CourseValidation>();runner.outputPath="Logs/LevelPreparationCourseRegression.txt";}}
  if(s==PlayModeStateChange.EnteredEditMode&&stage=="nextBridge"){SessionState.SetString("THAP.LevelPrepTest","bridge");EditorApplication.delayCall+=EditorApplication.EnterPlaymode;}
  if(s==PlayModeStateChange.EnteredEditMode&&stage=="nextCourse"){SessionState.SetString("THAP.LevelPrepTest","course");EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Coursework.unity");EditorApplication.delayCall+=EditorApplication.EnterPlaymode;}
  if(s==PlayModeStateChange.EnteredEditMode&&stage=="done"){SessionState.SetString("THAP.LevelPrepTest","");EditorSceneManager.OpenScene("Assets/Scenes/Level_01.unity");}
 }
 static void Tick(){if(!EditorApplication.isPlaying)return;var stage=SessionState.GetString("THAP.LevelPrepTest","");if(stage.Length==0)return;EditorApplication.QueuePlayerLoopUpdate();
  if(stage=="shell"&&EditorApplication.timeSinceStartup-started>2){var shell=UnityEngine.Object.FindAnyObjectByType<LevelScene>();bool ok=shell&&shell.Status!="Ready"&&!string.IsNullOrEmpty(shell.Status)&&!UnityEngine.Object.FindAnyObjectByType<GameManager>()&&GameObject.Find("Level Preparation Status");File.AppendAllText("Logs/LevelPreparationTests.txt","\n"+(ok?"PASS":"FAIL")+" Play Mode: waiting screen; no incomplete gameplay spawned\n");SessionState.SetString("THAP.LevelPrepTest",ok?"nextBridge":"done");EditorApplication.ExitPlaymode();}
  if(stage=="bridge"&&LevelBridgeTest.Completed){SessionState.SetString("THAP.LevelPrepTest",LevelBridgeTest.Passed?"nextCourse":"done");EditorApplication.ExitPlaymode();}
  if(stage=="course"&&CourseValidation.Completed){SessionState.SetString("THAP.LevelPrepTest","done");EditorApplication.ExitPlaymode();}
 }
}
}




