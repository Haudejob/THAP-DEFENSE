using System;
using System.Collections.Generic;
using UnityEngine;
namespace ThapDefense.Levels {
[Serializable] public class BuildZone { public Vector2[] vertices=Array.Empty<Vector2>(); }
[Serializable] public class EnemyRoute { public Vector2[] points = Array.Empty<Vector2>(); }
[CreateAssetMenu(menuName="THAP DEFENSE/Level Map")]
public class LevelMap : ScriptableObject {
 public string levelId="Level_01";
 public Sprite map;
 public float worldHeight=10, roadHalfWidth=.35f, towerRadius=.35f;
 public bool hasSpawn,hasCastle;
 public Vector2 spawn,castle;
 public Vector2[] waypoints=Array.Empty<Vector2>();
 public Vector2[] extraRallyPoints = Array.Empty<Vector2>();
 public EnemyRoute[] alternateRoutes = Array.Empty<EnemyRoute>();
 public BuildZone[] buildZones=Array.Empty<BuildZone>();
 public Vector2[] towerSites=Array.Empty<Vector2>();
 public ThapDefense.Coursework.GameDatabase gameplay;
 public int startingGold=180,castleHP=20;
 public float enemyHealthMultiplier=1;
 public float MapAspect => map ? map.rect.width/map.rect.height : 16f/9;
 public Vector3 World(Vector2 uv) => new Vector3((uv.x-.5f)*worldHeight*MapAspect,(.5f-uv.y)*worldHeight,0);
 public static Vector2 PixelToUV(Vector2 pixel,Vector2 dimensions) => new Vector2(pixel.x/dimensions.x,pixel.y/dimensions.y);
 public List<string> Validate(bool requireMap=true) {
  var e=new List<string>();
  if(string.IsNullOrWhiteSpace(levelId)) e.Add("Thiếu mã Level.");
  if(requireMap && !map) e.Add("Chưa có Map PNG.");
  if(map && Mathf.Abs(map.rect.width/map.rect.height-16f/9)>.02f) e.Add("Map phải có tỷ lệ 16:9.");
  if(!float.IsFinite(worldHeight)||worldHeight<=0||!float.IsFinite(roadHalfWidth)||roadHalfWidth<=0||!float.IsFinite(towerRadius)||towerRadius<=0) e.Add("Kích thước bản đồ/đường/tháp không hợp lệ.");
  if(!hasSpawn || !hasCastle) e.Add("Chưa cấu hình Spawn/Castle.");
  if(!ValidPoint(spawn)||!ValidPoint(castle)) e.Add("Spawn/Castle ngoài ảnh.");
  if(waypoints==null || waypoints.Length<2) e.Add("Cần ít nhất 2 Waypoint.");
  else {
   if(Vector2.Distance(spawn,waypoints[0])>.0001f || Vector2.Distance(castle,waypoints[waypoints.Length-1])>.0001f) e.Add("Spawn/Castle phải khớp hai đầu đường.");
   for(int i=0;i<waypoints.Length;i++) {
    if(!ValidPoint(waypoints[i])) e.Add("Waypoint ngoài ảnh hoặc không hợp lệ: "+i);
    if(i>0 && Vector2.Distance(waypoints[i-1],waypoints[i])<.0001f) e.Add("Waypoint trùng nhau: "+i);
    if(i>1) {var a=waypoints[i-1]-waypoints[i-2];var b=waypoints[i]-waypoints[i-1];if(Mathf.Abs(Cross(a,b))<.000001f&&Vector2.Dot(a,b)<0)e.Add("Đường quay ngược chồng đoạn trước.");}
   }
   if(SelfIntersects(waypoints,false)) e.Add("Đường đi tự giao nhau.");
  }
  if (alternateRoutes != null) foreach (var route in alternateRoutes) {
   var points = route?.points;
   if (points == null || points.Length < 2 || Array.Exists(points, p => !ValidPoint(p))
       || Vector2.Distance(points[0], spawn) > .0001f
       || Vector2.Distance(points[points.Length - 1], castle) > .0001f
       || SelfIntersects(points, false)) e.Add("Tuyến phụ không hợp lệ.");
  }
  if(buildZones==null||buildZones.Length==0) e.Add("Chưa có vùng xây tháp.");
  else foreach(var z in buildZones) {
   if(z==null || z.vertices==null || z.vertices.Length<3) {e.Add("Vùng xây cần ít nhất 3 đỉnh.");continue;}
   float area=0; for(int i=0;i<z.vertices.Length;i++) {var a=z.vertices[i];var b=z.vertices[(i+1)%z.vertices.Length]; if(!ValidPoint(a)) e.Add("Đỉnh vùng xây ngoài ảnh."); area+=a.x*b.y-b.x*a.y;}
   if(Mathf.Abs(area)<.00001f || SelfIntersects(z.vertices,true)) e.Add("Vùng xây suy biến/tự giao.");
  }
  if(towerSites==null||towerSites.Length==0) e.Add("Chưa có vị trí đặt tháp.");
  else for(int i=0;i<towerSites.Length;i++) {
   var s=towerSites[i]; bool inside=false;
   if(buildZones!=null) foreach(var z in buildZones) if(z!=null && z.vertices!=null && Contains(z.vertices,s)) inside=true;
   if(!ValidPoint(s)||!inside) e.Add("Vị trí tháp ngoài vùng cho phép: "+i);
   if(waypoints!=null) for(int j=1;j<waypoints.Length;j++) if(SegmentDistance(World(s),World(waypoints[j-1]),World(waypoints[j]))<=roadHalfWidth+towerRadius) {e.Add("Tháp chạm đường: "+i);break;}
   for(int j=0;j<i;j++) if(Vector3.Distance(World(s),World(towerSites[j]))<towerRadius*2) e.Add("Các tháp chồng nhau.");
  }
  if(!gameplay || gameplay.ValidateData()!=null) e.Add("Thiếu cấu hình gameplay hợp lệ.");
  if(startingGold<0||castleHP<=0||!float.IsFinite(enemyHealthMultiplier)||enemyHealthMultiplier<=0) e.Add("Gold/HP/độ khó không hợp lệ.");
  return e;
 }
 public static bool ValidPoint(Vector2 p)=>float.IsFinite(p.x)&&float.IsFinite(p.y)&&p.x>=0&&p.x<=1&&p.y>=0&&p.y<=1;
 public static float SegmentDistance(Vector2 p,Vector2 a,Vector2 b) {var d=b-a;return Vector2.Distance(p,a+d*(d.sqrMagnitude==0?0:Mathf.Clamp01(Vector2.Dot(p-a,d)/d.sqrMagnitude)));}
 static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
 static bool Intersects(Vector2 a,Vector2 b,Vector2 c,Vector2 d) {
  float x=Cross(b-a,c-a),y=Cross(b-a,d-a),u=Cross(d-c,a-c),v=Cross(d-c,b-c);
  if(x*y<0&&u*v<0)return true;
  return Mathf.Abs(x)<.000001f&&SegmentDistance(c,a,b)<.000001f || Mathf.Abs(y)<.000001f&&SegmentDistance(d,a,b)<.000001f || Mathf.Abs(u)<.000001f&&SegmentDistance(a,c,d)<.000001f || Mathf.Abs(v)<.000001f&&SegmentDistance(b,c,d)<.000001f;
 }
 public static bool SelfIntersects(Vector2[] p,bool closed) {int n=closed?p.Length:p.Length-1;for(int i=0;i<n;i++)for(int j=i+2;j<n;j++){if(closed&&i==0&&j==n-1)continue;if(Intersects(p[i],p[(i+1)%p.Length],p[j],p[(j+1)%p.Length]))return true;}return false;}
 public static bool Contains(Vector2[] polygon,Vector2 p) {bool yes=false;for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++){var a=polygon[i];var b=polygon[j];if((a.y>p.y)!=(b.y>p.y)&&p.x<(b.x-a.x)*(p.y-a.y)/(b.y-a.y)+a.x)yes=!yes;}return yes;}
}

}



