using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ThapDefense.Coursework;
namespace ThapDefense.Levels.Editor {
[Serializable] public class CoordinatePoint {public float x,y;public Vector2 UV(string space,int width,int height)=>space=="pixels-top-left"?LevelMap.PixelToUV(new Vector2(x,y),new Vector2(width,height)):new Vector2(x,y);}
[Serializable] public class CoordinateZone {public CoordinatePoint[] vertices;}
[Serializable] public class LevelCoordinates {public string coordinateSpace="normalized-top-left";public int imageWidth,imageHeight;public CoordinatePoint spawn,castle;public CoordinatePoint[] waypoints=Array.Empty<CoordinatePoint>();public CoordinateZone[] buildZones=Array.Empty<CoordinateZone>();public CoordinatePoint[] towerSites=Array.Empty<CoordinatePoint>();}
public class LevelAuthoring : EditorWindow {
 const string Root="Assets/ThapDefense/Levels/";
 public LevelMap selected;
 Vector2 scroll;
 string report="Chưa kiểm tra.";
 [MenuItem("THAP DEFENSE/Levels/Authoring")]
 public static void Open(){GetWindow<LevelAuthoring>("THAP Levels");}
 void OnGUI(){scroll=EditorGUILayout.BeginScrollView(scroll);EditorGUILayout.HelpBox("Không tạo Map hay tọa độ tự động. UV: gốc trên trái (0,0), dưới phải (1,1). Scene gốc/CourseWork/V2 được giữ nguyên.",MessageType.Info);selected=(LevelMap)EditorGUILayout.ObjectField("Dữ liệu Level",selected,typeof(LevelMap),false);
  if(GUILayout.Button("Chuẩn bị Level_01 trống"))Prepare();
  if(selected){if(GUILayout.Button("Chọn dữ liệu trong Inspector"))Selection.activeObject=selected;
   if(GUILayout.Button("Import Map PNG 16:9…"))ImportMap();
   if(GUILayout.Button("Xuất mẫu JSON trống…")){var p=EditorUtility.SaveFilePanel("Mẫu tọa độ","","LevelCoordinates.json","json");if(p.Length>0)File.WriteAllText(p,JsonUtility.ToJson(new LevelCoordinates(),true));}
   if(GUILayout.Button("Import JSON tọa độ…"))ImportCoordinates();
   if(GUILayout.Button("Kiểm tra Map / đường / vùng xây")){var errors=selected.Validate();report=errors.Count==0?"Sẵn sàng chạy Level.":string.Join("\n",errors);SceneView.RepaintAll();}
   if(GUILayout.Button("Tạo scene riêng từ dữ liệu đã chọn…"))CreateScene(selected);
  }EditorGUILayout.HelpBox(report,MessageType.None);EditorGUILayout.EndScrollView();}
 [MenuItem("THAP DEFENSE/Levels/Prepare empty Level_01")]
 public static void Prepare(){
  Directory.CreateDirectory(Root+"Data");Directory.CreateDirectory(Root+"Maps");
  var data=AssetDatabase.LoadAssetAtPath<LevelMap>(Root+"Data/Level_01.asset");
  if(!data){data=CreateInstance<LevelMap>();data.gameplay=AssetDatabase.LoadAssetAtPath<GameDatabase>("Assets/ThapDefense/Coursework/Data/GameDatabase.asset");AssetDatabase.CreateAsset(data,Root+"Data/Level_01.asset");}
  AssetDatabase.SaveAssets();
  if(!File.Exists("Assets/Scenes/Level_01.unity"))CreateSceneAt(data,"Assets/Scenes/Level_01.unity");
  Selection.activeObject=data;
 }
 static void CreateScene(LevelMap data){var p=EditorUtility.SaveFilePanelInProject("Tạo scene Level riêng",data.levelId,"unity","Chọn tên file scene mới.","Assets/Scenes");if(p.Length==0)return;if(File.Exists(p)){EditorUtility.DisplayDialog("Không ghi đè","Hãy chọn tên scene mới.","OK");return;}CreateSceneAt(data,p);}
 static void CreateSceneAt(LevelMap data,string path){
  if(EditorApplication.isPlaying)throw new InvalidOperationException("Dừng Play trước khi tạo scene.");
  if(!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())return;
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  var cam=new GameObject("Level Camera",typeof(Camera),typeof(AudioListener));cam.tag="MainCamera";cam.transform.position=new Vector3(0,0,-10);var camera=cam.GetComponent<Camera>();camera.orthographic=true;camera.orthographicSize=5;camera.backgroundColor=new Color(.04f,.07f,.11f);camera.clearFlags=CameraClearFlags.SolidColor;
  var controller=new GameObject("Independent Level").AddComponent<LevelScene>();controller.level=data;
  const string prefabs="Assets/ThapDefense/Coursework/Prefabs/";
  controller.enemyPrefab=AssetDatabase.LoadAssetAtPath<EnemyAgent>(prefabs+"EnemyAgent.prefab");controller.towerPrefab=AssetDatabase.LoadAssetAtPath<TowerAgent>(prefabs+"TowerAgent.prefab");controller.projectilePrefab=AssetDatabase.LoadAssetAtPath<Projectile>(prefabs+"Projectile.prefab");
  EditorSceneManager.SaveScene(scene,path);AssetDatabase.SaveAssets();
 }
 void ImportMap(){var source=EditorUtility.OpenFilePanel("Map PNG 16:9","","png");if(source.Length==0)return;var tex=new Texture2D(2,2);try{
  if(!ImageConversion.LoadImage(tex,File.ReadAllBytes(source))||Mathf.Abs((float)tex.width/tex.height-16f/9)>.02f)throw new Exception("PNG phải có tỷ lệ 16:9.");
  var path=AssetDatabase.GenerateUniqueAssetPath(Root+"Maps/"+Path.GetFileName(source));File.Copy(source,path,false);AssetDatabase.ImportAsset(path);
  var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.spritePixelsPerUnit=100;importer.alphaIsTransparency=true;importer.maxTextureSize=4096;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
  Undo.RecordObject(selected,"Import Level map");selected.map=AssetDatabase.LoadAssetAtPath<Sprite>(path);EditorUtility.SetDirty(selected);AssetDatabase.SaveAssets();report="Đã import Map riêng. Chưa tự tạo tọa độ.";
 }catch(Exception e){report=e.Message;}finally{DestroyImmediate(tex);}}
 void ImportCoordinates(){var p=EditorUtility.OpenFilePanel("Tọa độ Level","","json");if(p.Length==0)return;LevelMap staged=null;try{
  var d=JsonUtility.FromJson<LevelCoordinates>(File.ReadAllText(p));
  if(d==null || (d.coordinateSpace!="normalized-top-left"&&d.coordinateSpace!="pixels-top-left"))throw new Exception("coordinateSpace không hợp lệ.");
  if(d.coordinateSpace=="pixels-top-left"&&(d.imageWidth<=0||d.imageHeight<=0||!selected.map||d.imageWidth!=(int)selected.map.rect.width||d.imageHeight!=(int)selected.map.rect.height))throw new Exception("Kích thước pixel phải trùng Map đã import.");
  if(d.spawn==null||d.castle==null)throw new Exception("JSON cần Spawn và Castle do bạn cung cấp.");
  staged=Instantiate(selected);Func<CoordinatePoint,Vector2> uv=a=>a!=null?a.UV(d.coordinateSpace,d.imageWidth,d.imageHeight):new Vector2(float.NaN,float.NaN);
  staged.hasSpawn=staged.hasCastle=true;staged.spawn=uv(d.spawn);staged.castle=uv(d.castle);staged.waypoints=(d.waypoints??Array.Empty<CoordinatePoint>()).Select(uv).ToArray();staged.towerSites=(d.towerSites??Array.Empty<CoordinatePoint>()).Select(uv).ToArray();staged.buildZones=(d.buildZones??Array.Empty<CoordinateZone>()).Select(z=>new BuildZone{vertices=(z?.vertices??Array.Empty<CoordinatePoint>()).Select(uv).ToArray()}).ToArray();
  var errors=staged.Validate(false);if(errors.Count>0)throw new Exception(string.Join("\n",errors));
  Undo.RecordObject(selected,"Import Level coordinates");EditorUtility.CopySerialized(staged,selected);EditorUtility.SetDirty(selected);AssetDatabase.SaveAssets();report="Đã áp dụng tọa độ hợp lệ; không thay scene cũ.";
 }catch(Exception e){report="Không áp dụng dữ liệu: "+e.Message;}finally{if(staged)DestroyImmediate(staged);}}
}
}

