using UnityEngine;
namespace ThapDefense.Coursework {
[RequireComponent(typeof(RectTransform))]
public class SafeAreaPanel : MonoBehaviour {
    Rect last;
    void Update() {
        Rect safe=Screen.safeArea; if(safe==last || Screen.width<=0 || Screen.height<=0) return; last=safe;
        var rect=(RectTransform)transform; rect.anchorMin=new Vector2(safe.xMin/Screen.width,safe.yMin/Screen.height); rect.anchorMax=new Vector2(safe.xMax/Screen.width,safe.yMax/Screen.height); rect.offsetMin=rect.offsetMax=Vector2.zero;
    }
}
}
