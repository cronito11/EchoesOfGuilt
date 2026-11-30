using System.Collections;
using UnityEngine;
namespace RetroStyleGames.HorrorSchool {
 [DisallowMultipleComponent]
 public sealed class HorrorFlicker:MonoBehaviour {
  [Min(3)] public float minimumInterval=3;
  [Min(3)] public float maximumInterval=10;
  public Light[] lights=new Light[0];
  public Renderer[] surfaces=new Renderer[0];
  float[] intensities;Color[][] emission;MaterialPropertyBlock block;
  public int EventCount{get;private set;}
  public float LastInterval{get;private set;}
  void Awake(){block=new MaterialPropertyBlock();intensities=new float[lights.Length];for(int i=0;i<lights.Length;i++)if(lights[i])intensities[i]=lights[i].intensity;emission=new Color[surfaces.Length][];for(int i=0;i<surfaces.Length;i++){var mats=surfaces[i].sharedMaterials;emission[i]=new Color[mats.Length];for(int j=0;j<mats.Length;j++)emission[i][j]=mats[j].HasProperty("_Emmision_Tint")?mats[j].GetColor("_Emmision_Tint"):Color.black;}}
  IEnumerator Start(){while(true){LastInterval=Random.Range(Mathf.Max(3,minimumInterval),Mathf.Max(minimumInterval,maximumInterval));yield return new WaitForSeconds(LastInterval);EventCount++;Set(.04f);yield return new WaitForSeconds(Random.Range(.07f,.14f));Set(1);}}
  void Set(float factor){for(int i=0;i<lights.Length;i++)if(lights[i])lights[i].intensity=intensities[i]*factor;for(int i=0;i<surfaces.Length;i++)if(surfaces[i])for(int j=0;j<emission[i].Length;j++){surfaces[i].GetPropertyBlock(block,j);block.SetColor("_Emmision_Tint",emission[i][j]*factor);surfaces[i].SetPropertyBlock(block,j);}}
  void OnDisable(){if(intensities!=null)Set(1);}
 }
}
