using UnityEngine;
namespace ThapDefense.Coursework {
[RequireComponent(typeof(Camera))]
public class LandscapeCamera : MonoBehaviour {
    int width,height;
    void Update() {
        if(width==Screen.width && height==Screen.height) return; width=Screen.width; height=Screen.height;
        float aspect=(float)width/Mathf.Max(1,height),target=16f/9;
        var camera=GetComponent<Camera>();
        camera.rect=aspect>target?new Rect((1-target/aspect)/2,0,target/aspect,1):new Rect(0,(1-aspect/target)/2,1,aspect/target);
    }
}
}
