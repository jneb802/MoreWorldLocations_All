using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.Rendering;
using System;using System.IO;using System.Linq;using System.Collections.Generic;using U=UnityEngine.Object;
// MWL_RustPit1 (#254). Design coordinates: x right, z away from the camera of the concept picture, y=0 rim, y=-6 pit floor. The root is moved by OX.
// Every stone wall is 2 m thick: the game shifts the 1 m terrain grid by up to 0.5 m against the pieces, and the slope of a terrain step must stay inside the wall.
public static partial class Rust254{
const float OX=2,FLOOR=-6;const string Id="MWL_RustPit1",Dir="Assets/WarpProjects/More World Locations/Mistlands";
static string D;static StreamWriter log;static Dictionary<string,string> reg;static Transform root,bp;
static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
static Vector3 W(float x,float y,float z)=>new Vector3(x+OX,y,z);
static GameObject Asset(string n){string p;if(!reg.TryGetValue(n,out p))throw new Exception("not in the game list: "+n);GameObject g=AssetDatabase.LoadAssetAtPath<GameObject>(p);if(!g)throw new Exception("not in this project: "+p);return g;}
static bool Sync(GameObject a){Component z=a.GetComponent("ZNetView");return z&&new SerializedObject(z).FindProperty("m_syncInitialScale").boolValue;}
static Bounds B(GameObject g){HashSet<Renderer> skip=new HashSet<Renderer>();foreach(LODGroup l in g.GetComponentsInChildren<LODGroup>()){LOD[] s=l.GetLODs();for(int i=1;i<s.Length;i++)foreach(Renderer r in s[i].renderers)if(r&&!s[0].renderers.Contains(r))skip.Add(r);}
Renderer[] q=g.GetComponentsInChildren<Renderer>().Where(r=>r.enabled&&!(r is ParticleSystemRenderer)&&!skip.Contains(r)).ToArray();if(q.Length==0)return new Bounds(g.transform.position,Vector3.zero);Bounds b=q[0].bounds;foreach(Renderer r in q)b.Encapsulate(r.bounds);return b;}
// piece with its pivot at x y z. Only natural objects that save their size may have k!=1
static GameObject P(string n,float x,float y,float z,float yaw=0,float pitch=0,float roll=0,float k=1,Transform parent=null){GameObject a=Asset(n);if(k!=1&&!Sync(a))throw new Exception("the game does not save a changed size: "+n);
GameObject g=(GameObject)PrefabUtility.InstantiatePrefab(a,parent?parent:bp);g.name="JVLmock_"+n;g.transform.localPosition=W(x,y,z);g.transform.localRotation=Quaternion.Euler(pitch,yaw,roll);g.transform.localScale=a.transform.localScale*k;return g;}
// piece with its lowest visible point at height y
static GameObject S(string n,float x,float y,float z,float yaw=0,float k=1,float pitch=0,float roll=0){GameObject g=P(n,x,0,z,yaw,pitch,roll,k);g.transform.position+=Vector3.up*(y-B(g).min.y);return g;}
// stair with its low end at height y; the surface rises towards dir (0 +z, 90 +x, 180 -z, 270 -x)
static readonly Dictionary<string,float> up=new Dictionary<string,float>();
static GameObject Stair(string n,float x,float y,float z,float dir){float own;if(!up.TryGetValue(n,out own)){GameObject t=U.Instantiate(Asset(n),V(500,0,500),Quaternion.identity);Physics.SyncTransforms();float best=-9;own=0;for(int i=0;i<4;i++){Vector3 o=Quaternion.Euler(0,90*i,0)*V(0,0,.75f)+V(500,9,500);RaycastHit h;if(Physics.Raycast(o,Vector3.down,out h,20)&&h.point.y>best){best=h.point.y;own=90*i;}}up[n]=own;U.DestroyImmediate(t);log.WriteLine(n+" rises towards "+own);}
return P(n,x,y,z,dir-own);}
static void Block(float x,float y,float z)=>P("blackmarble_2x2x2",x,y,z,90*(Mathf.Abs(Mathf.RoundToInt(x*7+y*3+z*5))%4));
// ---------- terrain
static int nt;static TerrainModifier T(float x,float y,float z,int order){GameObject g=new GameObject(Id+"_Terrain"+(++nt));g.transform.SetParent(root,false);g.transform.localPosition=W(x,y,z);TerrainModifier m=g.AddComponent<TerrainModifier>();m.m_sortOrder=order;m.m_level=m.m_smooth=m.m_paintCleared=false;m.m_square=true;return m;}
// low ground between wall faces x0..x1, z0..z1: goes 0.5 m into each wall, made of overlapping squares
static void Low(float x0,float x1,float z0,float z1,float y,int order){x0-=.5f;x1+=.5f;z0-=.5f;z1+=.5f;float R=Mathf.Floor(Mathf.Min(x1-x0,z1-z0)/2);int nx=Mathf.CeilToInt((x1-x0)/(2*R)-.001f),nz=Mathf.CeilToInt((z1-z0)/(2*R)-.001f);
for(int i=0;i<nx;i++)for(int j=0;j<nz;j++){TerrainModifier m=T(nx==1?(x0+x1)/2:Mathf.Lerp(x0+R,x1-R,i/(nx-1f)),y,nz==1?(z0+z1)/2:Mathf.Lerp(z0+R,z1-R,j/(nz-1f)),order);m.m_level=true;m.m_levelRadius=R;}}
static void Paint(float x,float z,float r,TerrainModifier.PaintType t,int order){TerrainModifier m=T(x,FLOOR,z,order);m.m_paintCleared=true;m.m_paintType=t;m.m_paintRadius=r;}
static void Ground0(){TerrainModifier m=T(-OX,.1f,0,-1);m.m_level=true;m.m_levelRadius=17;m.m_smooth=true;m.m_smoothRadius=30;m.m_smoothPower=3;
foreach(var h in new[]{(-17.5f,5.5f,.8f),(13.6f,-5.5f,.7f),(8f,-15.8f,.8f),(-6.5f,11.8f,.7f),(6.5f,15.8f,.8f),(-7f,-15.8f,.6f)}){m=T(h.Item1,h.Item3,h.Item2,0);m.m_level=true;m.m_levelRadius=2;m.m_smooth=true;m.m_smoothRadius=5;m.m_smoothPower=3;}
Low(-14,10,-12,8,-1.9f,1);Low(-11,10,-12,8,-3.9f,2);Low(-8,10,-12,8,FLOOR,3);Low(-2,10,0,12,FLOOR,3);
Paint(-3.4f,.9f,4.5f,TerrainModifier.PaintType.Dirt,4);Paint(3.4f,-9,2.8f,TerrainModifier.PaintType.Dirt,4);Paint(5.5f,4.5f,2.5f,TerrainModifier.PaintType.Dirt,4);Paint(.5f,10.4f,3.2f,TerrainModifier.PaintType.ClearVegetation,5);Paint(7.5f,10.4f,3.2f,TerrainModifier.PaintType.ClearVegetation,5);}
// ---------- layout
// broken rim: 1 = the top block is replaced by a low slab, 2 = the top block is missing; the ground behind slopes through the gap
static readonly Dictionary<Vector2Int,int> gap=new Dictionary<Vector2Int,int>{{new Vector2Int(-15,1),2},{new Vector2Int(-15,3),1},{new Vector2Int(-15,9),1},{new Vector2Int(11,-9),1},{new Vector2Int(11,-3),1},{new Vector2Int(11,-1),2},{new Vector2Int(11,5),1},{new Vector2Int(11,13),1},{new Vector2Int(-3,-13),1},{new Vector2Int(3,-13),1},{new Vector2Int(5,-13),2},{new Vector2Int(-11,9),1},{new Vector2Int(-9,9),2},{new Vector2Int(-5,9),1}};
static void Top(float x,float z){int g;gap.TryGetValue(new Vector2Int((int)x,(int)z),out g);if(g==0)Block(x,-1,z);else if(g==1)P("blackmarble_floor",x,-1.5f,z);}
static void Walls(){int i;
for(i=0;i<14;i++){float z=-13+2*i;Top(-15,z);Top(11,z);for(int c=1;c<3;c++)Block(11,-1-2*c,z);}
for(i=0;i<7;i++){Block(-9,-5,-5+2*i);Block(-12,-3,-5+2*i);}
for(float x=-13;x<=9;x+=2){Top(x,-13);if(x>=-11)Block(x,-3,-13);if(x>=-7)Block(x,-5,-13);}
for(float x=-13;x<=-3;x+=2){Top(x,9);if(x>=-11)Block(x,-3,9);if(x>=-9)Block(x,-5,9);}}
// six flights, each 1 m high and 2 m long, with a flat step of 1 m after each flight
static void MainStairs(){for(int r=0;r<3;r++){float z=-11+2*r;for(int s=0;s<6;s++){float x=-13+3*s;Stair("blackmarble_stair",x,-s-1,z,270);if(s<5)P("blackmarble_2x1x1",x+1.5f,-s-1.5f,z,90);}
P("blackmarble_floor",-13,-1.5f,z);Block(-10,-3,z);P("blackmarble_2x1x1",-8.5f,-3.5f,z,90);P("blackmarble_2x2x1",-8.5f,-5,z,90);P("blackmarble_floor",-7,-3.5f,z);Block(-7,-5,z);P("blackmarble_2x2x1",-5.5f,-5,z,90);Block(-4,-5,z);P("blackmarble_2x1x1",-2.5f,-5.5f,z,90);P("blackmarble_floor",-1,-5.5f,z);}}
static void Ledge(){foreach(float x in new[]{7f,9f})foreach(float z in new[]{-11f,-9f}){Block(x,-5,z);P("blackmarble_floor",x,-3.5f,z);}
Stair("blackmarble_stair",7,-4,-7,180);Block(7,-5,-7);Stair("blackmarble_stair",7,-5,-5,180);P("blackmarble_floor",7,-5.5f,-5);Stair("blackmarble_stair",7,-6,-3,180);}
static void Rooms(){
foreach(float x in new[]{-1.5f,3.5f,4.5f,9.5f})for(int c=0;c<3;c++)P("blackmarble_1x1",x,-5.5f+c,8.5f);
foreach(float x in new[]{-1f,5f}){P("blackmarble_arch",x,-2,8.5f);P("blackmarble_2x1x1",x+2,-1.5f,8.5f);P("blackmarble_arch",x+4,-2,8.5f,180);}
for(float x=-1;x<=9;x+=2){foreach(float z in new[]{9f,11f,13f})if(z<13||x<2)P("blackmarble_floor",x,-.5f,z,90*((int)(x+z)&3));Block(x,-5,13);Block(x,-3,13);P("blackmarble_floor",x,-1.5f,13);}
for(int c=0;c<3;c++){Block(-3,-1-2*c,11);Block(-3,-1-2*c,13);}
Block(4,-5,10);Block(4,-3,10);P("blackmarble_floor",4,-1.5f,10);P("blackmarble_2x2x1",4,-5,11.5f);P("blackmarble_2x2x1",4,-3,11.5f);P("blackmarble_2x1x1",4,-1.5f,11.5f);
foreach(float x in new[]{0f,2f,6f,8f})P("blackmarble_2x1x1",x,-6,8.5f);
foreach(float x in new[]{-1f,1f,6f,8f}){P("blackmarble_floor",x,-6,10);P("blackmarble_floor",x,-6,12);}
foreach(float x in new[]{2.5f,9.5f}){P("blackmarble_2x1x1",x,-6,10,90);P("blackmarble_2x1x1",x,-6,12,90);}
Stair("blackmarble_stair",1,-6.5f,7,0);Stair("blackmarble_stair",7,-6.5f,7,0);}
static void Walkway(){P("dvergrprops_wood_floor",9,-.13f,7);foreach(float z in new[]{1f,3f,5f})Stair("dvergrprops_wood_stair",9,-3+(z-1)/2,z,0);
for(float z=-7;z<=-1;z+=2){P("dvergrprops_wood_floor",9,-3.13f,z);P("wood_beam",8.15f,-3.42f,z,90);}
foreach(float z in new[]{-7.6f,-4f,-.3f}){P("piece_dvergr_pole",8.15f,-3.2f,z);P("piece_dvergr_pole",8.15f,-5.2f,z);}
for(int c=0;c<3;c++)P("piece_dvergr_pole",8.15f,-.25f-2*c,6.1f);P("wood_beam",8.15f,-.42f,7,90);
S("piece_groundtorch_mist",8.3f,-.02f,6.5f);S("piece_groundtorch_mist",8.35f,-3.02f,-3.4f);S("piece_groundtorch_mist",-14.5f,-.02f,-5.4f);}
static void Dress(){
P("giant_sword1",-4.5f,FLOOR+3.2f*.7f,1.2f,14,0,8,.7f);
S("TreasureChest_dvergrtown",.4f,-5.5f,11.2f,180);S("dvergrprops_barrel",2.2f,-5.5f,11.1f,180);S("dvergrprops_crate",-1.4f,-5.5f,11.3f,8);S("dvergrprops_crate",-1.45f,-4.48f,11.32f,-14);
P("dvergrprops_lantern",.8f,-2.35f,12,270);
S("dvergrprops_barrel",9.1f,-5.5f,11.1f,170);P("dvergrprops_crate_long",6.4f,-5.5f,11.4f,4);S("dvergrprops_lantern_standing",-1.4f,-3.46f,11.2f,20);S("dvergrprops_lantern_standing",2.6f,-5.5f,9.6f,-15);S("dvergrprops_crate",5.7f,-5.5f,9.7f,20);
foreach(var t in new[]{(-17.2f,5.2f,2f,20f,.8f),(-17.4f,9f,1.5f,250f,.55f),(-17.8f,-1f,1.3f,140f,.1f),(12.6f,11.5f,1.2f,70f,.1f),(13.4f,4f,1.7f,200f,.1f),(13.2f,-6.5f,1.4f,310f,.7f),(1.5f,15.4f,1f,50f,.15f),(6.2f,14.8f,1.25f,260f,.8f),(-7f,15.2f,1.1f,100f,.45f)})P("YggaShoot_small1",t.Item1,t.Item5,t.Item2,t.Item4,0,0,t.Item3);
P("YggaShoot_small1",-13.4f,-1.9f,6.4f,30);
foreach(var t in new[]{(-18.8f,12f,1.3f,30f),(15.4f,8.5f,1.3f,75f)})S("rock_mistlands1",t.Item1,-1.6f*t.Item3,t.Item2,t.Item4,t.Item3);
foreach(var t in new[]{(-19f,2f,1.5f,30f,8f),(-18.6f,-13f,1.2f,100f,-6f),(15.4f,.5f,1.8f,75f,7f),(16.4f,-2.2f,1.2f,10f,-8f),(14.6f,-10f,1.4f,200f,5f),(-3f,16.8f,1.3f,95f,6f),(10f,16.4f,1.6f,300f,-5f)})S("rock_mistlands2",t.Item1,-.9f*t.Item3,t.Item2,t.Item4,t.Item3,t.Item5);
foreach(var t in new[]{(-6.4f,-3.9f),(5.9f,-1.6f),(5.4f,-.9f)})P("Pickable_Mushroom_Magecap",t.Item1,FLOOR,t.Item2,60*t.Item1);
foreach(var t in new[]{(-15.8f,3.4f,-2.7f,40f,10f),(11.9f,-3.6f,-2.9f,120f,-8f),(4.2f,-14.1f,-2.8f,200f,9f),(-10.4f,10.2f,-2.6f,300f,-9f),(3.2f,14f,-1.9f,20f,14f)})S("rock_mistlands2",t.Item1,t.Item3,t.Item2,t.Item4,1,t.Item5);
S("rock_mistlands2",-1.6f,-.8f,12.8f,70,1,86);S("rock_mistlands2",7.4f,-.75f,11.2f,200,1,84);S("blackmarble_pile",5.3f,-.05f,11.3f,140);S("blackmarble_pile",1.4f,-.05f,12.9f,75);S("blackmarble_pile",8.6f,-1.05f,12.7f,10);S("blackmarble_pile",-6.9f,-6.05f,6.6f,40);S("blackmarble_pile",-7.1f,-6.05f,-1.2f,160);P("blackmarble_1x1",-6.3f,-5.7f,5.1f,35,12,8);
foreach(var t in new[]{("Seeker",-4f,4.5f),("Seeker",4.5f,-3f),("Seeker",-3.5f,-3f),("SeekerBrute",3.5f,5f),("Tick",7.5f,9.8f),("Tick",9f,-2f)})P("Spawner_"+t.Item1,t.Item2,t.Item1=="Tick"&&t.Item3>8?-5.4f:-5.9f,t.Item3,180,0,0,1,root);}
static void Build(){root=new GameObject(Id).transform;bp=new GameObject("Blueprint").transform;bp.SetParent(root,false);
Component src=AssetDatabase.LoadAssetAtPath<GameObject>(Dir+"/MWL_MistHut1.prefab").GetComponent("Location");Location l=root.gameObject.AddComponent<Location>();EditorUtility.CopySerialized(src,l);l.m_exteriorRadius=22;l.m_clearArea=true;l.m_hasInterior=false;l.m_noBuild=false;l.m_discoverLabel="";l.m_enemyMinLevelOverride=-1;l.m_enemyMaxLevelOverride=-1;
nt=0;Ground0();Walls();MainStairs();Ledge();Rooms();Walkway();Dress();}
static void Load(){D=Environment.GetEnvironmentVariable("RUST_OUT");reg=new Dictionary<string,string>();foreach(string a in File.ReadAllText("Assets/StreamingAssets/SoftRef/manifest_extended").Split('\n').Select(q=>q.Trim()).Where(q=>q.StartsWith("path in bundle: Assets/")&&q.EndsWith(".prefab")).Select(q=>q.Substring(16))){string n=Path.GetFileNameWithoutExtension(a);if(!reg.ContainsKey(n))reg[n]=a;}}
public static void Run(){Load();EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
using(log=new StreamWriter(D+"check.txt")){log.AutoFlush=true;Build();string path=Dir+"/"+Id+".prefab";PrefabUtility.SaveAsPrefabAsset(root.gameObject,path);U.DestroyImmediate(root.gameObject);
root=((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path))).transform;bp=root.Find("Blueprint");AssetDatabase.ExportPackage(path,D+Id+".unitypackage",ExportPackageOptions.Default);
Checks();Pictures();log.WriteLine("ALL DONE");}}}
