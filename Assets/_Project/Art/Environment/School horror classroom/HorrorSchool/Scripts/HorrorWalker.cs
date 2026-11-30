using UnityEngine;
#if ENABLE_INPUT_SYSTEM && HORRORSCHOOL_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace RetroStyleGames.HorrorSchool {
 [RequireComponent(typeof(CharacterController))]
 public sealed class HorrorWalker:MonoBehaviour {
  public Camera view;public float walkSpeed=2.8f;public float sensitivity=.10f;public float interactionDistance=2.3f;
  public static HorrorWalker Active{get;private set;}
  public CharacterController Controller{get;private set;}
  float pitch,vertical;HorrorDoor lookingAt;
  void Awake(){Active=this;Controller=GetComponent<CharacterController>();}
  void Start(){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
  void OnDisable(){if(Active==this)Active=null;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
  void Update(){
   Vector2 move=Vector2.zero,look=Vector2.zero;bool use=false,escape=false,click=false,sprint=false;
#if ENABLE_INPUT_SYSTEM && HORRORSCHOOL_INPUT_SYSTEM
   var k=Keyboard.current;var m=Mouse.current;
   if(k!=null){move=new Vector2((k.dKey.isPressed?1:0)-(k.aKey.isPressed?1:0),(k.wKey.isPressed?1:0)-(k.sKey.isPressed?1:0));use=k.eKey.wasPressedThisFrame;escape=k.escapeKey.wasPressedThisFrame;sprint=k.leftShiftKey.isPressed;}
   if(m!=null){look=m.delta.ReadValue();click=m.leftButton.wasPressedThisFrame;}
#else
   move=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));look=new Vector2(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y"))*15;use=Input.GetKeyDown(KeyCode.E);escape=Input.GetKeyDown(KeyCode.Escape);click=Input.GetMouseButtonDown(0);sprint=Input.GetKey(KeyCode.LeftShift);
#endif
   if(escape){Cursor.lockState=CursorLockMode.None;Cursor.visible=true;}
   if(click){Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;}
   if(Cursor.lockState!=CursorLockMode.Locked)return;
   transform.Rotate(0,look.x*sensitivity,0);pitch=Mathf.Clamp(pitch-look.y*sensitivity,-85,85);view.transform.localRotation=Quaternion.Euler(pitch,0,0);
   Vector3 direction=transform.right*move.x+transform.forward*move.y;direction=Vector3.ClampMagnitude(direction,1)*walkSpeed*(sprint?1.5f:1);vertical=Controller.isGrounded?-2:vertical+Physics.gravity.y*Time.deltaTime;Controller.Move((direction+Vector3.up*vertical)*Time.deltaTime);
   lookingAt=null;if(Physics.Raycast(view.transform.position,view.transform.forward,out var hit,interactionDistance,~0,QueryTriggerInteraction.Ignore))lookingAt=hit.collider.GetComponentInParent<HorrorDoor>();if(use&&lookingAt)lookingAt.Toggle(view.transform.position);
  }
  void OnGUI(){var style=new GUIStyle(GUI.skin.label){fontSize=16,alignment=TextAnchor.MiddleCenter};GUI.Label(new Rect(Screen.width/2-12,Screen.height/2-14,24,28),"+",style);if(lookingAt)GUI.Label(new Rect(Screen.width/2-150,Screen.height/2+25,300,28),"E — "+(lookingAt.IsOpen?"Close ":"Open ")+lookingAt.displayName,style);GUI.Label(new Rect(12,Screen.height-30,700,24),"WASD  Move     Mouse  Look     E  Open / Close     Shift  Walk faster     Esc  Release cursor");}
 }
}
