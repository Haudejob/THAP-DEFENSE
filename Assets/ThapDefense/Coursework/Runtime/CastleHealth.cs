using UnityEngine;
namespace ThapDefense.Coursework {
public class CastleHealth : MonoBehaviour {
    public int HP {get;private set;}
    public int MaxHP {get;private set;}
    public void ResetHealth(int amount) {HP=MaxHP=Mathf.Max(1,amount);}
    public void Damage(int amount) {if(amount>0) HP=Mathf.Max(0,HP-amount);}
}
}

