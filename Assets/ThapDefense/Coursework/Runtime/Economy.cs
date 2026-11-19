using UnityEngine;
namespace ThapDefense.Coursework {
public class Economy : MonoBehaviour {
    public int Gold {get;private set;}
    public void ResetGold(int amount) {Gold=Mathf.Clamp(amount,0,999999);}
    public bool TrySpend(int amount) {if(amount<0 || amount>Gold) return false; Gold-=amount; return true;}
    public void Reward(int amount) {if(amount>0) Gold=(int)System.Math.Min(999999L,(long)Gold+amount);}
}
}

