using System.Linq;
using CentroInnovacion.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CentroInnovacion.Editor
{
    // Additive, reproducible fit-out. WallPlanner openings remain unobstructed.
    public static class ReferenceRoomsBuilder
    {
        const string RootName = "AmbientacionReferencias";
        const string MeshDir = ProjectPaths.Root + "/Art/Meshes/Referencias";
        static Material metal, linen, wood, white, cyan, warm, blue, star, sea, seaFloor;
        static int meshIndex;

        [MenuItem("Tools/Centro Innovación/22 Aplicar ambientación de referencias")]
        public static void Apply()
        {
            if (Application.isPlaying) { Debug.LogError("Sal de Play antes de aplicar la ambientación."); return; }
            var dto = GreyboxBuilder.LoadValidated();
            if (dto == null || GameObject.Find("Greybox") == null) return;
            Build(dto);
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            Debug.Log("[Referencias] Ambientación de las seis salas aplicada y guardada.");
        }

        public static void Build(LayoutDto dto)
        {
            ProjectPaths.EnsureFolder(MeshDir); meshIndex = 0;
            var old = GameObject.Find(RootName); if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject(RootName).transform;
            metal = BarcoBuilder.LitMat("Ref_MetalGrafito", new Color(.055f,.065f,.075f), .36f,.65f);
            linen = BarcoBuilder.LitMat("Ref_Tapizado", new Color(.08f,.115f,.15f), .14f,0);
            white = BarcoBuilder.LitMat("Ref_MuroCalido", new Color(.67f,.65f,.60f), .16f,0);
            wood = AssetDatabase.FindAssets("Mat_wooden_panels t:Material").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).FirstOrDefault();
            if (wood == null) wood = BarcoBuilder.LitMat("Ref_Roble", new Color(.32f,.18f,.08f), .25f,0);
            cyan = BarcoBuilder.EmissiveMat("Ref_AroCian",new Color(.18f,.65f,.8f),1.3f);
            warm = BarcoBuilder.EmissiveMat("Ref_LuzCalida",new Color(1,.77f,.49f),1.2f);
            blue = BarcoBuilder.LitMat("Ref_Lente",new Color(.07f,.18f,.23f),.8f,.2f);
            star = Projection("Ref_Constelaciones",0,.95f,0);
            sea = Projection("Ref_Oceano",1,1.5f,0);
            seaFloor = Projection("Ref_Causticas",1,1.1f,1);
            foreach (int id in new[]{1,2,4,7,8,11})
            {
                var room=dto.rooms.First(r=>r.id==id);var q=room.rects[0];
                var parent=new GameObject("Sala "+id).transform;parent.SetParent(root,false);
                Walls(parent,dto,q,id==8?sea:id==7?star:id==11?white:id==2?wood:metal,id==7?.55f:.12f);
                if(id==7) {
                    Plane(parent,"Cielo de estrellas",new Vector3(q.x0+.12f,3.18f,-q.z0-.12f),Vector3.right,Vector3.back,q.SizeX-.24f,q.SizeZ-.24f,star);
                    Plane(parent,"Carta celeste en suelo",new Vector3(q.x0+.2f,.018f,-q.z0-.2f),Vector3.right,Vector3.back,q.SizeX-.4f,q.SizeZ-.4f,star);
                    Lectern(parent,16.1f,.85f,star); Lectern(parent,19.4f,.85f,star);
                    Armillary(parent,18.0f,.8f);
                    Spot(parent,17.8f,2.35f,3.02f,new Color(.48f,.64f,1),1.5f,84);
                }
                if(id==8) {
                    Plane(parent,"Causticas continuas",new Vector3(q.x0+.12f,.019f,-q.z0-.12f),Vector3.right,Vector3.back,q.SizeX-.24f,q.SizeZ-.24f,seaFloor);
                    Spot(parent,12,2.3f,3.02f,new Color(.24f,.66f,.85f),2.1f,95);
                }
                if(id==1) Gallery(parent);
                if(id==2) Agora(parent);
                if(id==4) {
                    Spot(parent,35.4f,4.5f,2.8f,new Color(1,.65f,.3f),1.7f,76);
                    Lectern(parent,36.3f,6.6f,sea);
                }
                if(id==11) VirtualRoom(parent,q);
                if(id!=11 && id!=2) {
                    Rail(parent,q,dto.shell.clearHeight-.22f);
                    Projector(parent,q.CenterX,q.z0+.65f,2.9f);
                    if(id==7 || id==8 || id==4) Projector(parent,q.CenterX,q.z1-.65f,2.9f);
                }
            }
            // Existing VR lighting gets the same task-light treatment as its new ceiling panels.
            foreach(var l in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if(l.name=="Luz sala 11") {l.intensity=3.2f;l.color=new Color(1,.95f,.86f);EditorUtility.SetDirty(l);}
            AssetDatabase.SaveAssets();
        }
        static Vector3 P(float x,float z,float y)=>new Vector3(x,y,-z);
        static GameObject Box(Transform parent,string name,Vector3 p,Vector3 size,Material mat,bool collision=false)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.SetParent(parent,false);o.transform.position=p;o.transform.localScale=size;
            o.GetComponent<Renderer>().sharedMaterial=mat;
            if(!collision) Object.DestroyImmediate(o.GetComponent<Collider>());
            o.isStatic=true;return o;
        }
        static void Bar(Transform parent,string name,Vector3 a,Vector3 b,float diameter,Material mat)
        {
            var o=Box(parent,name,(a+b)*.5f,new Vector3(diameter,diameter,Vector3.Distance(a,b)),mat);
            o.transform.rotation=Quaternion.LookRotation(b-a);
        }
        static void Ring(Transform parent,string name,Vector3 center,float radius,Material mat,Quaternion rotation)
        {
            var v=new Vector3[128];var tris=new int[64*6];
            for(int i=0;i<64;i++) {float a=i*Mathf.PI*2/64;
                for(int j=0;j<2;j++)v[i*2+j]=center+rotation*(new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*(radius+(j==0?-.008f:.008f)));
                int k=i*6,n=(i+1)%64*2;tris[k]=i*2;tris[k+1]=n;tris[k+2]=i*2+1;tris[k+3]=i*2+1;tris[k+4]=n;tris[k+5]=n+1;
            }
            MeshObject(parent,name,v,tris,new Vector2[v.Length],mat);
        }
        static void MeshObject(Transform parent,string name,Vector3[] v,int[] triangles,Vector2[] uv,Material mat)
        {
            var mesh=new Mesh{name=name};mesh.vertices=v;mesh.triangles=triangles;mesh.uv=uv;mesh.RecalculateNormals();mesh.RecalculateBounds();
            string path=MeshDir+"/Detalle_"+(meshIndex++)+".asset";
            var prior=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(prior==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,prior);Object.DestroyImmediate(mesh);mesh=prior;}
            var o=new GameObject(name);o.transform.SetParent(parent,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=o.AddComponent<MeshRenderer>();r.sharedMaterial=mat;r.shadowCastingMode=ShadowCastingMode.Off;o.isStatic=true;
        }
        static void Plane(Transform parent,string name,Vector3 p,Vector3 u,Vector3 v,float w,float h,Material mat)
        {
            MeshObject(parent,name,new[]{p,p+u*w,p+u*w+v*h,p+v*h},new[]{0,2,1,0,3,2},new[]{Vector2.zero,new Vector2(w,0),new Vector2(w,h),new Vector2(0,h)},mat);
        }
        static Material Projection(string name,float mode,float intensity,float floor)
        {
            var m=BarcoBuilder.ShaderMat(name,"CentroInnovacion/Museo/Proyeccion");m.SetFloat("_Mode",mode);m.SetFloat("_Brightness",intensity);m.SetFloat("_Floor",floor);EditorUtility.SetDirty(m);return m;
        }
        static void Walls(Transform parent,LayoutDto dto,RectDto q,Material mat,float y0)
        {
            foreach(var b in WallPlanner.Plan(dto)) {
                if(b.kind!="wall" || b.y0>.15f)continue;
                float x0=Mathf.Max(b.x0,q.x0+.1f),x1=Mathf.Min(b.x1,q.x1-.1f);
                float z0=Mathf.Max(b.z0,q.z0+.1f),z1=Mathf.Min(b.z1,q.z1-.1f);
                bool horizontal=b.x1-b.x0>b.z1-b.z0;
                if(horizontal && x1-x0>.2f) {
                    if(Mathf.Abs((b.z0+b.z1)*.5f-q.z0)<.2f)
                        Plane(parent,"Revestimiento norte",P(x0,b.z1+.014f,y0),Vector3.right,Vector3.up,x1-x0,3.06f-y0,mat);
                    if(Mathf.Abs((b.z0+b.z1)*.5f-q.z1)<.2f)
                        Plane(parent,"Revestimiento sur",P(x1,b.z0-.014f,y0),Vector3.left,Vector3.up,x1-x0,3.06f-y0,mat);
                } else if(!horizontal && z1-z0>.2f) {
                    if(Mathf.Abs((b.x0+b.x1)*.5f-q.x0)<.2f)
                        Plane(parent,"Revestimiento oeste",P(b.x1+.014f,z1,y0),Vector3.forward,Vector3.up,z1-z0,3.06f-y0,mat);
                    if(Mathf.Abs((b.x0+b.x1)*.5f-q.x1)<.2f)
                        Plane(parent,"Revestimiento este",P(b.x0-.014f,z0,y0),Vector3.back,Vector3.up,z1-z0,3.06f-y0,mat);
                }
            }
        }
        static void Spot(Transform p,float x,float z,float y,Color color,float power,float angle)
        {
            var go=new GameObject("Luz localizada");go.transform.SetParent(p,false);go.transform.position=P(x,z,y);go.transform.rotation=Quaternion.Euler(90,0,0);
            var l=go.AddComponent<Light>();l.type=LightType.Spot;l.color=color;l.intensity=power;l.range=3.8f;l.spotAngle=angle;l.innerSpotAngle=angle*.65f;l.shadows=LightShadows.None;
        }
        static void Rail(Transform p,RectDto q,float y)
        {
            foreach(float z in new[]{q.z0+.65f,q.z1-.65f}) {
                Box(p,"Carril de iluminacion",P(q.CenterX,z,y),new Vector3(q.SizeX-.5f,.045f,.045f),metal);
                for(int i=0;i<3;i++) {
                    float x=Mathf.Lerp(q.x0+.65f,q.x1-.65f,i*.5f);
                    Box(p,"Foco orientable",P(x,z,y-.13f),new Vector3(.09f,.18f,.14f),metal);
                    Box(p,"Optica del foco",P(x,z,y-.225f),new Vector3(.07f,.008f,.10f),warm);
                }
            }
        }
        static void Projector(Transform p,float x,float z,float y)
        {
            Box(p,"Soporte proyector",P(x,z,y+.12f),new Vector3(.05f,.24f,.05f),metal);
            Box(p,"Proyector",P(x,z,y-.06f),new Vector3(.37f,.13f,.28f),white);
            Box(p,"Lente proyector",P(x+.10f,z+.145f,y-.06f),new Vector3(.075f,.07f,.012f),cyan);
            for(int i=0;i<7;i++)Box(p,"Rejilla ventilacion",P(x-.13f+i*.022f,z+.145f,y-.06f),new Vector3(.009f,.065f,.014f),metal);
        }
        static void Lectern(Transform p,float x,float z,Material screen)
        {
            Box(p,"Base de consola",P(x,z,.04f),new Vector3(.62f,.08f,.52f),metal,true);
            Box(p,"Columna consola",P(x,z,.53f),new Vector3(.20f,.98f,.20f),metal,true);
            var top=Box(p,"Marco pantalla inclinada",P(x,z,1.05f),new Vector3(.66f,.055f,.43f),metal,true);top.transform.rotation=Quaternion.Euler(-25,0,0);
            var s=Box(p,"Pantalla de consulta",P(x,z,1.084f),new Vector3(.59f,.009f,.35f),screen);s.transform.rotation=top.transform.rotation;
        }
        static void Armillary(Transform p,float x,float z)
        {
            Box(p,"Pedestal esfera armilar",P(x,z,.46f),new Vector3(.48f,.92f,.48f),metal,true);
            for(int i=0;i<3;i++)Ring(p,"Esfera armilar",P(x,z,1.22f),.27f,warm,Quaternion.Euler(i*60,0,30));
            Bar(p,"Eje esfera",P(x-.14f,z,1),P(x+.14f,z,1.45f),.018f,metal);
        }
        static void Gallery(Transform p)
        {
            foreach(float x in new[]{11.2f,12.5f,13.8f}) {
                Ring(p,"Aro del holograma",P(x,8.5f,1.015f),.33f,cyan,Quaternion.identity);
                Ring(p,"Base del pedestal",P(x,8.5f,.055f),.35f,metal,Quaternion.identity);
                Spot(p,x,8.15f,2.96f,new Color(1,.8f,.58f),2,48);
            }
            foreach(float x in new[]{12.84f,15.56f})Bar(p,"Estructura arenero",P(x,5.5f,.2f),P(x,5.5f,2.7f),.04f,metal);
            Bar(p,"Travesano arenero",P(12.84f,5.5f,2.7f),P(15.56f,5.5f,2.7f),.04f,metal);
            Projector(p,14.2f,5.5f,2.5f);
        }
        static void Prefab(Transform p,string name,float x,float z,float yaw=0)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>(PropsRealistasBuilder.PrefabsDir+"/"+name+".prefab");
            if(asset==null){Debug.LogWarning("[Referencias] Falta "+name);return;}
            var o=(GameObject)PrefabUtility.InstantiatePrefab(asset);o.transform.SetParent(p,false);o.transform.position=P(x,z,0);o.transform.rotation=Quaternion.Euler(0,yaw,0);
        }
        static void Agora(Transform p)
        {
            Prefab(p,"modern_coffee_table_01",22.2f,5.65f);
            Prefab(p,"modern_arm_chair_01",23.55f,5.45f,20);
            Prefab(p,"potted_plant_02",25.45f,8.45f);
            foreach(float x in new[]{19.5f,22.2f,24.8f}) {
                Box(p,"Luz indirecta madera",P(x,8.97f,.17f),new Vector3(1.8f,.028f,.025f),warm);
                Spot(p,x,7.2f,3.03f,new Color(1,.85f,.66f),2.2f,88);
            }
        }
        static void VirtualRoom(Transform p,RectDto q)
        {
            foreach(float x in new[]{23.2f,26,28.8f}) {
                Box(p,"Plafon RV",P(x,11.8f,3.13f),new Vector3(1.05f,.045f,.58f),white);
                Box(p,"Difusor RV",P(x,11.8f,3.10f),new Vector3(.98f,.012f,.51f),warm);
                Spot(p,x,11.8f,3.07f,new Color(1,.96f,.9f),3.8f,92);
                Ring(p,"Limite estacion RV",P(x,12.8f,.025f),.64f,cyan,Quaternion.identity);
                Bar(p,"Mastil sensor RV",P(x+.63f,13.2f,.1f),P(x+.63f,13.2f,2.4f),.03f,metal);
                Bar(p,"Brazo sensor RV",P(x+.63f,13.2f,2.4f),P(x,13.2f,2.4f),.03f,metal);
                Box(p,"Sensor de seguimiento",P(x,13.2f,2.4f),new Vector3(.11f,.08f,.06f),metal);
            }
            foreach(float y in new[]{.45f,.82f,1.19f}) {
                Box(p,"Estante de carga",P(24.25f,9.69f,y),new Vector3(1.35f,.035f,.42f),white);
                Box(p,"LED del estante",P(24.25f,9.93f,y+.012f),new Vector3(1.28f,.013f,.012f),cyan);
                for(int i=0;i<3;i++) {
                    float x=23.83f+i*.42f;
                    Box(p,"Visor en carga",P(x,9.7f,y+.085f),new Vector3(.18f,.12f,.11f),white);
                    Box(p,"Frontal visor",P(x,9.77f,y+.085f),new Vector3(.15f,.08f,.015f),blue);
                }
            }
        }
    }
}
