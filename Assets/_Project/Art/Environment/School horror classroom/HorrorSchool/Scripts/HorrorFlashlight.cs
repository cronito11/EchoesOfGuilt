using UnityEngine;
#if ENABLE_INPUT_SYSTEM && HORRORSCHOOL_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
namespace RetroStyleGames.HorrorSchool {
 // Hand-held flashlight of the demo walker: F toggles the spot light (a child of the view camera). Works with the
 // Input System package or the legacy Input Manager.
 [DisallowMultipleComponent]
 public sealed class HorrorFlashlight : MonoBehaviour {
  public Light flashlight;
  public bool startOn;
  public bool IsOn => flashlight && flashlight.enabled;
  void Start(){if(flashlight)flashlight.enabled=startOn;}
  void Update(){
   bool pressed;
#if ENABLE_INPUT_SYSTEM && HORRORSCHOOL_INPUT_SYSTEM
   var k=Keyboard.current;pressed=k!=null&&k.fKey.wasPressedThisFrame;
#else
   pressed=Input.GetKeyDown(KeyCode.F);
#endif
   if(pressed)Toggle();
  }
  public void Toggle(){if(flashlight)flashlight.enabled=!flashlight.enabled;}
 }
}
