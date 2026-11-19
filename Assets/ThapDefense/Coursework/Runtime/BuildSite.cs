using UnityEngine;
namespace ThapDefense.Coursework {
public class BuildSite : MonoBehaviour {
    public TowerAgent Tower {get;internal set;}
    public bool Occupied=>Tower;
    public void SetVisible(bool visible) {var renderer=GetComponent<SpriteRenderer>(); if(renderer) renderer.enabled=visible; var collider=GetComponent<Collider2D>(); if(collider) collider.enabled=visible;}
}
}

