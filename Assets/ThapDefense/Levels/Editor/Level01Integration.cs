using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using ThapDefense.Coursework;
namespace ThapDefense.Levels.Editor {
[InitializeOnLoad]
public static class Level01Integration {
 const string Data="Assets/ThapDefense/Levels/Data/Level_01.asset",Scene="Assets/Scenes/Level_01.unity";
 static Level01Integration(){EditorApplication.delayCall+=Requested;EditorApplication.playModeStateChanged+=Changed;EditorApplication.update+=Tick;}
 static void Requested(){if(File.Exists("Logs/Level01Build.request")&&!EditorApplication.isPlayingOrWillChangePlaymode){File.Delete("Logs/Level01Build.request");BuildWindows();return;}if(!File.Exists("Logs/Level01Integrate.request")||EditorApplication.isPlayingOrWillChangePlaymode)return;for(int i=0;i<UnityEngine.SceneManagement.SceneManager.sceneCount;i++)if(UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty){Debug.LogWarning("Save dirty scenes before Level integration.");return;}File.Delete("Logs/Level01Integrate.request");try{Integrate();}catch(Exception e){File.WriteAllText("Logs/Level01Setup.txt","FAIL "+e);Debug.LogException(e);}}
 [MenuItem("THAP DEFENSE/Levels/Integrate supplied Level_01 Map")]
 public static void Integrate(){
  if(EditorApplication.isPlayingOrWillChangePlaymode)return;
  var data=AssetDatabase.LoadAssetAtPath<LevelMap>(Data);if(!data)throw new Exception("Prepared Level_01 data not found.");
  const string map="Assets/ThapDefense/Levels/Maps/map_level_01.png";const string reference="Assets/ThapDefense/Levels/Maps/map_level_01_waypoints.png";
  if(!File.Exists(map)||!File.Exists(reference))throw new Exception("Map/reference missing.");
  var importer=(TextureImporter)AssetImporter.GetAtPath(map);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.FullRect;importer.SetTextureSettings(settings);importer.spritePixelsPerUnit=94.1f;importer.mipmapEnabled=false;importer.alphaIsTransparency=true;importer.npotScale=TextureImporterNPOTScale.None;importer.maxTextureSize=2048;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.SaveAndReimport();
  var coordinates=JsonUtility.FromJson<LevelCoordinates>(File.ReadAllText("Docs/Level01Integration/Level_01.coordinates.json"));
  var staged=UnityEngine.Object.Instantiate(data);try{
   staged.map=AssetDatabase.LoadAssetAtPath<Sprite>(map);staged.worldHeight=10;staged.roadHalfWidth=.6f;staged.towerRadius=.55f;
   if(coordinates.coordinateSpace!="normalized-top-left"||coordinates.imageWidth!=(int)staged.map.rect.width||coordinates.imageHeight!=(int)staged.map.rect.height)throw new Exception("Coordinate/image mismatch.");
   staged.hasSpawn=staged.hasCastle=true;staged.spawn=UV(coordinates.spawn);staged.castle=UV(coordinates.castle);
   staged.waypoints=Array.ConvertAll(coordinates.waypoints,UV);staged.towerSites=Array.ConvertAll(coordinates.towerSites,UV);staged.buildZones=Array.ConvertAll(coordinates.buildZones,z=>new BuildZone{vertices=Array.ConvertAll(z.vertices,UV)});
   var errors=staged.Validate();if(errors.Count>0)throw new Exception(string.Join("\n",errors));
   Undo.RecordObject(data,"Integrate Level_01 supplied map");EditorUtility.CopySerialized(staged,data);EditorUtility.SetDirty(data);AssetDatabase.SaveAssets();
  }finally{UnityEngine.Object.DestroyImmediate(staged);}
  EditorSceneManager.OpenScene(Scene);
  var controller=UnityEngine.Object.FindAnyObjectByType<LevelScene>();if(!controller||controller.level!=data)throw new Exception("Level scene/controller mismatch.");
  var camera=Camera.main;camera.orthographic=true;camera.orthographicSize=5;camera.transform.position=new Vector3(0,0,-10);
  // Keep the supplied map visible in Edit Mode. Runtime uses its own renderer; no reference image included.
  var preview=GameObject.Find("Level Map Editor Preview");if(!preview){preview=new GameObject("Level Map Editor Preview");preview.tag="EditorOnly";}
  var sr=preview.GetComponent<SpriteRenderer>();if(!sr)sr=preview.AddComponent<SpriteRenderer>();sr.sprite=data.map;sr.sortingOrder=-30;preview.transform.localScale=Vector3.one*(data.worldHeight/data.map.bounds.size.y);
  controller.editPreview=sr;EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),Scene);
  File.WriteAllText("Logs/Level01Setup.txt",$"PASS map={data.map.rect.width}x{data.map.rect.height}; PPU=94.1; ortho=5; uniform scale; waypoints={data.waypoints.Length}; build sites={data.towerSites.Length}; reference texture not in scene.\n");
  SessionState.SetString("THAP.Level01Stage","level");EditorApplication.EnterPlaymode();
 }
 static Vector2 UV(CoordinatePoint p)=>new Vector2(p.x,p.y);
 static void Changed(PlayModeStateChange s){var stage=SessionState.GetString("THAP.Level01Stage","");
  if(s==PlayModeStateChange.EnteredPlayMode){if(stage=="level")new GameObject("Level01 Validation").AddComponent<Level01Validation>();if(stage=="course"){var test=new GameObject("Coursework Regression").AddComponent<CourseValidation>();test.outputPath="Logs/Level01CourseRegression.txt";}}
  if(s==PlayModeStateChange.EnteredEditMode&&stage=="nextCourse"){SessionState.SetString("THAP.Level01Stage","course");EditorSceneManager.OpenScene("Assets/Scenes/Gameplay_Coursework.unity");EditorApplication.delayCall+=EditorApplication.EnterPlaymode;}
  if(s==PlayModeStateChange.EnteredEditMode&&stage=="build"){SessionState.SetString("THAP.Level01Stage","");EditorApplication.delayCall+=BuildWindows;}
  if(s==PlayModeStateChange.EnteredEditMode&&stage=="done"){SessionState.SetString("THAP.Level01Stage","");EditorSceneManager.OpenScene(Scene);}
 }
 static void Tick(){if(!EditorApplication.isPlaying)return;var stage=SessionState.GetString("THAP.Level01Stage","");if(stage.Length==0)return;EditorApplication.QueuePlayerLoopUpdate();
  if(stage=="level"&&Level01Validation.Completed){SessionState.SetString("THAP.Level01Stage",Level01Validation.Passed?"nextCourse":"done");EditorApplication.ExitPlaymode();}
  if(stage=="course"&&CourseValidation.Completed){SessionState.SetString("THAP.Level01Stage",CourseValidation.Passed?"build":"done");EditorApplication.ExitPlaymode();}
 }
 [MenuItem("THAP DEFENSE/Levels/Build Level_01 Windows (separate output)")]
 public static void BuildWindows(){if(EditorApplication.isPlayingOrWillChangePlaymode)return;Directory.CreateDirectory("Builds/Level01Windows");var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Scene},target=BuildTarget.StandaloneWindows64,locationPathName="Builds/Level01Windows/THAP_DEFENSE_Level01.exe",options=BuildOptions.None});File.WriteAllText("Logs/Level01WindowsBuild.txt",report.summary.result+" errors="+report.summary.totalErrors+" warnings="+report.summary.totalWarnings+" bytes="+report.summary.totalSize);EditorSceneManager.OpenScene(Scene);}
}
}


