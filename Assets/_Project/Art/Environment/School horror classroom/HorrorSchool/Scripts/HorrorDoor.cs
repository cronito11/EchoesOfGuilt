using UnityEngine;
namespace RetroStyleGames.HorrorSchool {
 [DisallowMultipleComponent]
 public sealed class HorrorDoor : MonoBehaviour {
  [Range(-170,170)] public float openAngle=95;
  public bool opensBothWays;
  [Min(.1f)] public float degreesPerSecond=110;
  public string displayName="Door";
  public Transform[] handles=new Transform[0];
  Quaternion closed;Quaternion[] handleRest;float angle,target,handleTimer;
  public bool IsOpen=>Mathf.Abs(target)>1;
  public float CurrentAngle=>angle;
  void Awake(){closed=transform.localRotation;handleRest=new Quaternion[handles.Length];for(int i=0;i<handles.Length;i++)if(handles[i])handleRest[i]=handles[i].localRotation;}
  public void Toggle(Vector3 viewer){
   if(IsOpen){target=0;return;}
   target=openAngle;
   if(opensBothWays){var bounds=GetComponentInChildren<Renderer>().bounds;var velocity=Vector3.Cross(transform.up,bounds.center-transform.position)*Mathf.Sign(target);if(Vector3.Dot(velocity,viewer-transform.position)>0)target=-target;}
   handleTimer=.38f;
  }
  void Update(){
   float previous=angle;angle=Mathf.MoveTowards(angle,target,degreesPerSecond*Time.deltaTime);transform.localRotation=closed*Quaternion.AngleAxis(angle,Vector3.up);
   // A closing leaf pauses while the player occupies its swept volume.
   if(Mathf.Abs(target)<1&&Mathf.Abs(angle-previous)>.001f){var player=HorrorWalker.Active;var box=GetComponent<BoxCollider>();if(player&&box&&Physics.ComputePenetration(box,transform.position,transform.rotation,player.Controller,player.transform.position,player.transform.rotation,out _,out _)){angle=previous;transform.localRotation=closed*Quaternion.AngleAxis(angle,Vector3.up);}}
   if(handleTimer>0){handleTimer=Mathf.Max(0,handleTimer-Time.deltaTime);float press=Mathf.Sin((1-handleTimer/.38f)*Mathf.PI)*22;for(int i=0;i<handles.Length;i++)if(handles[i])handles[i].localRotation=handleRest[i]*Quaternion.AngleAxis(press,Vector3.forward);}
  }
 }
}
