using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using System.IO;
using static UnityEngine.Mathf;

public static class MoonBake
{
 const string D="Assets/MoonCourt/";
 static Texture2D Read(string file)
 {
    var t=new Texture2D(2,2);
    t.LoadImage(File.ReadAllBytes(file));
    return t;
 }
 static Sprite Save(Texture2D t,string name,float ppu,Vector2 pivot)
 {
    t.name=name;
    t.Apply();
    AssetDatabase.CreateAsset(t,D+name+".asset");
    var s=Sprite.Create(t,new Rect(0,0,t.width,t.height),pivot,ppu,0,SpriteMeshType.FullRect);
    s.name=name;
    AssetDatabase.AddObjectToAsset(s,t);
    return s;
 }
 static Texture2D atlas,original;
 const int AttackFrames=42;
 public static string UpdateAttacks()
 {
    var fighter=GameObject.Find("Boss/Visual").GetComponent<MoonFighter>();
    atlas=Read(D+"Fighters.png");
    var attacks=Bake(true,new[]{"Idle","Move","Attack_01","Attack_02"},true);
    var combined=new Sprite[48+attacks.Length];
    System.Array.Copy(fighter.frames,combined,48);
    attacks.CopyTo(combined,48);
    fighter.frames=combined;
    EditorUtility.SetDirty(fighter);
    foreach(string id in new[]{"01","02"})
    {
        var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(D+"BossAttack_"+id+".anim");
        clip.frameRate=30;
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(MoonFighter),"frame"),
            AnimationCurve.Linear(0,0,1.4f,AttackFrames));
        EditorUtility.SetDirty(clip);
    }
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(fighter.gameObject.scene);
    return EditorSceneManager.SaveScene(fighter.gameObject.scene).ToString();
 }

 const int Steps=24;
 public static bool UpdateRun()
 {
    atlas=Read(D+"Fighters.png");
    var player=GameObject.Find("Player/Visual").GetComponent<MoonFighter>();
    var sheet=Bake(false,new[]{"Idle","Walk","Cut"},false,true);
    player.runFrames=new Sprite[72];
    player.stepAttacks=new Sprite[180];
    System.Array.Copy(sheet,player.runFrames,72);
    System.Array.Copy(sheet,72,player.stepAttacks,0,180);
    var attack=AssetDatabase.LoadAssetAtPath<AnimationClip>(D+"PlayerAttack.anim");
    attack.frameRate=30;
    AnimationUtility.SetEditorCurve(attack,EditorCurveBinding.FloatCurve("",typeof(MoonFighter),"frame"),
        AnimationCurve.Linear(0,0,.4f,12));
    EditorUtility.SetDirty(attack);
    var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(D+"PlayerRun.anim");
    clip.frameRate=30;
    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(MoonFighter),"frame"),
        AnimationCurve.Linear(0,0,.8f,Steps));
    var settings=AnimationUtility.GetAnimationClipSettings(clip);
    settings.loopTime=true;
    AnimationUtility.SetAnimationClipSettings(clip,settings);
    EditorUtility.SetDirty(player);
    EditorUtility.SetDirty(clip);
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
    return EditorSceneManager.SaveScene(player.gameObject.scene);
 }

 static Sprite[] Bake(bool boss,string[] names,bool attacks=false,bool running=false)
 {
    int count=running?3*Steps+180:attacks?6*AttackFrames:names.Length*24;
    int columns=running?14:attacks?14:8;
    var sprites=new Sprite[count];
    const int N=192;
    var sheet=new Texture2D(N*columns,N*count/columns,TextureFormat.RGBA32,false);
    sheet.filterMode=FilterMode.Bilinear;
    string label=running?"ScoutFootwork":attacks?"SentinelSwings":boss?"Sentinel":"Scout";
    sheet.name=label;
    AssetDatabase.CreateAsset(sheet,D+label+".asset");
    for(int i=0;i<count;i++)
    {
        int d=i/8%3,a=i/24,f=i%8;
        if(attacks){ d=i/AttackFrames%3; a=2+i/(3*AttackFrames); f=i%AttackFrames; }
        int entry=0;
        if(running)
        {
            if(i<72){ d=i/Steps; a=1; f=i%Steps; }
            else { entry=(i-72)/36; d=(i-72)/12%3; a=2; f=(i-72)%12; }
        }
        bool old=!boss && d==0 && a==0;
        int id=d+(boss?3:0);
        float cx=new[]{266,772,1273,287,744,1230}[id];
        float foot=boss?954:403,h=boss?463:335;
        float gx=new[]{194,757,1342,160,746,1346}[id];
        float gy=new[]{272,278,272,774,771,774}[id];
        float sign=d==0?-1:1;
        float phase=f*PI/4, stride=a==1?Sin(phase):0;
        float wind=running||attacks?0:a<2?0:boss?new[]{0,.18f,.36f,.54f,.72f,1,-.5f,0}[f]:
            new[]{.45f,1,.55f,-.26f,-.48f,-.3f,-.1f,0}[f];
        float rise=a==0?.026f*Sin(phase):a==1?.055f*Abs(stride):wind*(a==2?.09f:-.08f);
        float lean=d==1?(a==1?.09f:a>=2?-.14f*wind:0):wind*sign*.07f;
        float angle=-sign*(wind*(a==3?.75f:1.55f)+stride*.18f);
        if(attacks)
        {
            // Fast draw, continuous loading, contact at frame 36, then recoil.
            bool slam=a==2;
            float draw=slam?8:5;
            float load=Clamp01((f-draw)/(33-draw));
            float tension=Sin(load*PI);
            float pull=.56f*(1-Pow(1-Clamp01(f/draw),2))+.44f*load;
            if(f>=34) pull=new[]{.89f,.34f,-.44f,-.51f,-.34f,-.19f,-.08f,-.02f}[f-34];
            rise=pull*(slam?.09f:-.08f)+tension*(slam?-.045f:.04f);
            lean=d==1?-.14f*pull+.05f*tension:sign*(.07f*pull-.044f*tension);
            angle=-sign*pull*(slam?1.55f:.95f);
        }
        float swing=0,hand=0,walkWeight=1;
        if(running)
        {
            // Start and end at a passing pose. Plant the leading foot through the cut.
            if(a==2)
                walkWeight=entry==4?0:1-SmoothStep(0,1,Clamp01(f/4f));
            phase=2*PI*(a==1?f:entry*6)/Steps+PI*.5f;
            stride=Cos(phase)*walkWeight;
            swing=Sin(phase)*walkWeight;
            rise=.012f*Cos(2*phase)*walkWeight;
            lean=(d==1?.016f:.018f*stride)*walkWeight;
            angle=-sign*.14f*stride;
            hand=d==1?-.048f*stride:0;
            if(a==2)
            {
                float cut=new[]{0f,.48f,1f,.67f,-.17f,-.52f,-.44f,-.31f,-.19f,-.09f,-.025f,0f}[f];
                angle-=sign*cut*1.55f;
                lean+=cut*(d==1?-.093f:sign*.054f);
                rise+=cut*.048f;
            }
        }
        var pixels=new Color32[N*N];
        
        for(int y=0;y<N;y++)
        for(int x=0;x<N;x++)
        {
            float v=(y-32)/112f,u=(x-96)/112f;
            float weight=Clamp01(v/.43f);
            float sx=cx+h*(u-lean*weight),sy=foot-h*(v-rise*weight);
            float arm=0;
            if(running)
            {
                float forearm=SmoothStep(0,1,Clamp01((.62f-v)/.21f))*Clamp01((v-.32f)/.07f);
                arm=hand*forearm;
                if(d==1) sx-=arm*h;
                else sy-=stride*Sign(u)*forearm*Clamp01((Abs(u)-.09f)/.06f)*h*.045f;
                if(v>.56f && v<.75f && Abs(u)>.13f)
                    sy+=h*.009f*walkWeight*Sin(phase*2+u*9)*Clamp01((Abs(u)-.13f)*10);
            }
            if(old)
            {
                int px=RoundToInt(64+u*90),py=RoundToInt(111-(v-rise*weight)*90);
                if(px>=0&&px<128&&py>=0&&py<128)
                    pixels[y*N+x]=original.GetPixel(px+128*f,127-py);
                continue;
            }
            Color col=Color.clear;
            for(int layer=d==1 && (running || a==1)?-1:0;layer<=1;layer++)
            {
                float tx=sx,ty=sy;
                if(layer<1)
                {
                    float leg=Clamp01((.37f-v)/.32f);
                    float side=d==1?(layer<0?-1:1):Sign(sx-cx);
                    if(layer<0 && (v>.36f||Abs(u)>.38f)) continue;
                    if(running)
                    {
                        float lift=Max(0,-side*swing);
                        float knee=Sin(PI*leg);
                        if(d==1)
                            tx-=h*(side*.128f*stride*leg+.022f*lift*knee);
                        else
                            tx+=h*leg*side*(.015f*walkWeight+.009f*side*stride);
                        ty+=h*leg*(.058f*lift*lift+(d==1?0:.033f*side*stride));
                    }
                    else
                    {                    tx-=leg*stride*h*side*(d==1?.16f:.035f);
                    ty+=leg*Max(0,stride*side)*h*.105f;
                    }
                }
                else
                {
                    float dx=cx+u*h-gx-lean*h,dy=foot-v*h-gy+rise*h;
                    if(running)
                    {
                        if(d==1) dx-=hand*h;
                        else dy-=stride*sign*h*.045f;
                    }
                    tx=gx+dx*Cos(angle)+dy*Sin(angle);
                    ty=gy-dx*Sin(angle)+dy*Cos(angle);
                }
                if(tx<512*d+1||tx>=512*d+511||ty<(boss?484:8)||ty>foot) continue;
                float along=(tx-gx)*sign,down=ty-gy;
                bool blade=down>0 && along>Max(-.04f*h,down*(d==1?.76f:.47f)-.065f*h);
                if(blade!=(layer==1)) continue;
                var c=atlas.GetPixel(RoundToInt(tx),1023-RoundToInt(ty));
                if(c.a<.55f) continue;
                c.a=1;
                if(layer<0) c*=new Color(.55f,.55f,.65f,1);
                col=c;
            }
            if(running ? a==2 && f>=3 && f<=5 : attacks ? f>=35 && f<=38 : a>=2 && (boss?f==6:f>=2&&f<=4))
            {
                float r=Sqrt(u*u+(v-.45f)*(v-.45f));
                float arc=d==1?u:(v-.45f)*(d==0?-1:1);
                float radius=running?.54f+.065f*(f-3):attacks?.52f+(f-35)*.06f:.66f;
                if(arc>0 && Abs(r-radius)<(attacks?.038f-.008f*Abs(f-36):.032f)*arc*2)
                    col=boss?new Color(1,.16f,.38f):new Color(.7f,1,1);
            }
            pixels[y*N+x]=col;
        }
        int left=N*(i%columns),bottom=N*(count/columns-1-i/columns);
        sheet.SetPixels32(left,bottom,N,N,pixels);
        var sprite=Sprite.Create(sheet,new Rect(left,bottom,N,N),new Vector2(.5f,32f/N),112/(boss?2.45f:1.52f),0,SpriteMeshType.FullRect);
        sprite.name=names[a]+"_"+d+"_"+f;
        AssetDatabase.AddObjectToAsset(sprite,sheet);
        sprites[i]=sprite;
    }
    sheet.Apply();
    File.WriteAllBytes("Temp/"+label+".png",sheet.EncodeToPNG());
    return sprites;
 }
 static Sprite Mask(int type)
 {
    var t=new Texture2D(256,256,TextureFormat.RGBA32,false);
    for(int y=0;y<256;y++) for(int x=0;x<256;x++)
    {
        float u=Abs(x-127.5f)/128,v=Abs(y-127.5f)/128;
        float r=type==2?Max(u,v):Sqrt(u*u+v*v);
        t.SetPixel(x,y,type==0?new Color(.02f,.01f,.09f,.75f*Clamp01((1-r)*2)):
          r>1?Color.clear:r>.957f?new Color(1,.85f,.46f):r>.9f?Color.red:new Color(1,.015f,.08f,.46f));
    }
    return Save(t,new[]{"Shade","Slam","Strike"}[type],256,Vector2.one*.5f);
 }
 static SpriteRenderer Draw(Transform tr,Sprite sprite,int order,float pitch)
 {
    var mesh=tr.GetComponent<MeshRenderer>();
    if(mesh)
    {
        Object.DestroyImmediate(mesh);
        var filter=tr.GetComponent<MeshFilter>();
        if(filter) Object.DestroyImmediate(filter);
    }
    var r=tr.GetComponent<SpriteRenderer>(); if(!r) r=tr.gameObject.AddComponent<SpriteRenderer>();
    r.sprite=sprite;
    r.color=Color.white;
    r.sortingOrder=order;
    r.sharedMaterial=AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
    tr.localRotation=Quaternion.Euler(pitch,0,0);
    return r;
 }
 static Transform Child(Transform root,string name)
 {
    var tr=new GameObject(name).transform;
    tr.SetParent(root,false);
    return tr;
 }
 static void Actor(bool boss,Sprite shade)
 {
    var root=GameObject.Find(boss?"Boss":"Player").transform;
    root.position=new Vector3(boss ? .45f : -10,.15f,0);
    var v=root.Find("Visual");
    v.localPosition=Vector3.zero;
    v.localScale=Vector3.one;
    var names=boss?new[]{"Idle","Move","Attack_01","Attack_02"}:new[]{"Idle","Run","Attack"};
    var sprites=Bake(boss,names);
    Draw(v,sprites[0],500,60);
    var shadow=root.Find("Shadow"); if(!shadow) shadow=Child(root,"Shadow");
    shadow.localPosition=Vector3.up*.06f;
    shadow.localScale=new Vector3(1.1f,.62f,1)*(boss?1.65f:1);
    Draw(shadow,shade,20,90);
    var ac=AnimatorController.CreateAnimatorControllerAtPath(D+(boss?"Sentinel":"Scout")+".controller");
    for(int i=0;i<names.Length;i++)
    {
        float duration=i==0?1.2f:i==1?(boss?.76f:.52f):boss?1.4f:.4f;
        var clip=new AnimationClip{name=names[i],frameRate=40};
        var curve=AnimationCurve.Linear(0,0,duration,7.999f);
        if(boss && i>=2) curve=new AnimationCurve(new Keyframe(0,0,5,5),new Keyframe(1.2f,6,5,10),new Keyframe(duration,7.99f,10,10));
        AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve("",typeof(MoonFighter),"frame"),curve);
        var settings=AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime=i<2;
        AnimationUtility.SetAnimationClipSettings(clip,settings);
        AssetDatabase.CreateAsset(clip,D+(boss?"Boss":"Player")+names[i]+".anim");
        ac.AddMotion(clip).name=names[i];
    }
    var animator=v.GetComponent<Animator>(); if(!animator) animator=v.gameObject.AddComponent<Animator>();
    animator.runtimeAnimatorController=ac;
    var m=v.gameObject.AddComponent<MoonFighter>();
    m.frames=sprites;
    if(!boss) return;
    m.target=GameObject.Find("Player").transform;
    m.circle=root.Find("AttackWarning").gameObject;
    m.line=root.Find("AttackWarning_Line").gameObject;
    foreach(var obj in new[]{m.circle,m.line})
    {
        obj.GetComponent<Renderer>().enabled=false;
        Draw(Child(obj.transform,"Danger"),Mask(obj==m.circle?1:2),10,90);
    }
 }
 static void Wall(Transform parent,Vector3 a,Vector3 b)
 {
    var w=Child(parent,"Wall");
    w.position=(a+b)/2+Vector3.up;
    w.rotation=Quaternion.LookRotation(b-a);
    w.gameObject.AddComponent<BoxCollider>().size=new Vector3(.24f,2,(a-b).magnitude+.12f);
 }
 public static string Build()
 {
    var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
    if(scene.name!="World_25D_test"||GameObject.Find("Lunar Court")) return "Check scene";
    var env=GameObject.Find("Environment").transform;
    foreach(Transform tr in env) if(tr.name.StartsWith("Wall")||tr.name.StartsWith("Obstacle")) tr.gameObject.SetActive(false);
    var ground=env.Find("Ground");
    ground.gameObject.SetActive(false);
    var court=Child(env,"Lunar Court");
    var floor=Child(court,"Flagstones");
    floor.position=new Vector3(-99f/52,0,-30f/52);
    Draw(floor,Save(Read(D+"Court.png"),"Mosaic",52,Vector2.one*.5f),-100,90);
    var box=court.gameObject.AddComponent<BoxCollider>();
    box.center=new Vector3(-3,-4,0);
    box.size=new Vector3(24,8,18);
    var rim=Child(court,"Rim");
    Vector3 last=default,first=default;
    for(int j=0;j<=48;j++)
    {
        float t=Lerp(-PI+.19f,PI-.19f,j/48f);
        Vector3 pt=new Vector3(7.88f*Cos(t),0,7.34f*Sin(t));
        if(j==0) first=pt;
        else Wall(rim,last,pt);
        last=pt;
    }
    Vector3 end=new Vector3(-13.2f,0,first.z);
    Wall(rim,first,end);
    Wall(rim,last,new Vector3(end.x,0,last.z));
    Wall(rim,end,new Vector3(end.x,0,last.z));
    var cam=GameObject.Find("Main Camera").GetComponent<Camera>();
    cam.clearFlags=CameraClearFlags.SolidColor;
    cam.backgroundColor=new Color(.007f,.024f,.075f);
    cam.orthographicSize=7.95f;
    cam.transform.rotation=Quaternion.Euler(60,0,0);
    Vector3 offset=-cam.transform.forward*19;
    cam.transform.position=offset+Vector3.left*2.55f+Vector3.forward*.55f;
    cam.GetComponent<CameraFollow>().enabled=false;
    var follow=new SerializedObject(cam.GetComponent<CameraFollow>());
    follow.FindProperty("offset").vector3Value=offset;
    follow.ApplyModifiedProperties();
    atlas=Read(D+"Fighters.png");
    original=Read("Assets/Player/Idle/Idle_Down.png");
    var shade=Mask(0);
    Actor(false,shade);
    Actor(true,shade);
    AssetDatabase.SaveAssets();
    EditorSceneManager.MarkSceneDirty(scene);
    return EditorSceneManager.SaveScene(scene).ToString();
 }
}