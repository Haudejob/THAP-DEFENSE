using UnityEditor;
using UnityEngine;
using ThapDefense.Coursework;
namespace ThapDefense.Levels.Editor {
[CustomEditor(typeof(LevelScene))]
public class LevelSceneInspector:UnityEditor.Editor {
 public override void OnInspectorGUI(){DrawDefaultInspector();var scene=(LevelScene)target;if(!scene.level)return;
  EditorGUILayout.HelpBox("Chỉ hiển thị đường đã được cung cấp. Không suy ra đường từ Map hoặc Path cũ.",MessageType.Info);
  if(GUILayout.Button("Kiểm tra dữ liệu")){var e=scene.level.Validate();EditorUtility.DisplayDialog(scene.level.levelId,e.Count==0?"Dữ liệu hợp lệ.":string.Join("\n",e),"OK");}
  if(GUILayout.Button("Tạo Waypoint preview từ dữ liệu hợp lệ")){
   if(EditorApplication.isPlaying)return;
   var e=scene.level.Validate();if(e.Count>0){EditorUtility.DisplayDialog("Chưa thể tạo",string.Join("\n",e),"OK");return;}
   // New root on each explicit action: never delete or overwrite existing scene objects.
   var root=new GameObject("Waypoint Preview "+scene.level.levelId);root.tag="EditorOnly";Undo.RegisterCreatedObjectUndo(root,"Create waypoint preview");root.transform.SetParent(scene.transform,false);
   for(int i=0;i<scene.level.waypoints.Length;i++){var p=new GameObject("Waypoint_"+i.ToString("00"));p.transform.SetParent(root.transform,false);p.transform.position=scene.level.World(scene.level.waypoints[i]);}
   Selection.activeGameObject=root;
  }
 }
 void OnSceneGUI(){var scene=(LevelScene)target;var level=scene.level;if(!level||level.waypoints==null)return;Handles.color=Color.yellow;for(int i=0;i<level.waypoints.Length;i++){var p=level.World(level.waypoints[i]);Handles.Label(p,"WP "+i);if(i>0)Handles.DrawLine(level.World(level.waypoints[i-1]),p);}
  if(level.hasSpawn){Handles.color=Color.green;Handles.Label(level.World(level.spawn),"Spawn");}if(level.hasCastle){Handles.color=Color.cyan;Handles.Label(level.World(level.castle),"Castle");}
  Handles.color=Color.green;if(level.buildZones!=null)foreach(var zone in level.buildZones)if(zone?.vertices!=null&&zone.vertices.Length>1)for(int i=0;i<zone.vertices.Length;i++)Handles.DrawLine(level.World(zone.vertices[i]),level.World(zone.vertices[(i+1)%zone.vertices.Length]));
 }
}
}
