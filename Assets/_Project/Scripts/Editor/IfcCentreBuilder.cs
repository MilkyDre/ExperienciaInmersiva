using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

namespace CentroInnovacion.Editor
{
    public static class IfcCentreBuilder
    {
        const string Dir="Assets/_Project/Art/Models/CentroIFC";
        public const string ScenePath="Assets/_Project/Scenes/Centro_IFC.unity";
        [Serializable] class Item {public int id,storey; public string type,name,guid;}
        [Serializable] class Inventory {public Item[] elements;}
        class Placement
        {
            public int id,floor;public string name;public Vector3 shift;public Vector4 rect;public float y;
            public Placement(int id,int floor,string name,float dx,float dz,float y,float x0,float x1,float z0,float z1)
            {this.id=id;this.floor=floor;this.name=name;this.y=y;shift=new Vector3(dx,y,-dz);rect=new Vector4(x0,x1,z0,z1);}
        }
        static readonly Placement[] Places={
            new Placement(1,1,"Galería holográfica",0,0,-3.55f,9.2f,18.4f,4.6f,9.2f),
            new Placement(7,1,"Astronomía",0,0,-3.55f,15,20.6f,.3f,4.6f),
            new Placement(8,1,"Océano inmersivo",0,0,-3.55f,9.2f,15,.3f,4.6f),
            new Placement(6,1,"Maqueta interactiva",-3.8f,8.4f,-3.55f,16.8f,22.2f,8.55f,13),
            new Placement(5,1,"Bahía pirata",0,0,-3.55f,26,31.4f,.3f,4.6f),
            new Placement(4,1,"Navegación inmersiva",2,0,-3.55f,33.4f,39.2f,.3f,9.2f),
            new Placement(2,2,"Ágora y conversatorio",-9.2f,0,0,9.2f,16.8f,4.6f,9.2f),
            new Placement(3,2,"Innovación y aprendizaje",-16.8f,-4.3f,0,9.2f,14.6f,.3f,4.9f),
            new Placement(10,2,"Videojuegos",16.8f,-8.8f,.6f,26,37.8f,.4f,5),
            new Placement(11,2,"Laboratorio RV",5,-1.7f,.6f,26,35.6f,7.5f,12.1f),
            new Placement(12,2,"Taller de fabricación",8.4f,-8.8f,.6f,39,48.6f,.4f,5),
        };
        [MenuItem("Tools/Centro Innovación/23 Construir centro desde IFC")]
        public static void Build()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Salir de Play antes de construir.");
            if(SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Hay cambios sin guardar en la escena abierta; guárdalos antes de importar.");
            var source=EditorSceneManager.OpenPreviewScene(TourSceneBuilder.TourScene);
            try
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var roots=source.GetRootGameObjects();
                ProjectPaths.EnsureFolder(Dir+"/Meshes");ProjectPaths.EnsureFolder(Dir+"/Materials");
                ImportShell();
                var fit=new GameObject("Distribucion_por_pisos").transform;
                var destinations=new List<IfcDestination>();GaleriaHolografica gallery=null;
                foreach(var p in Places)
                {
                    var group=new GameObject("Piso "+p.floor+" · "+p.name).transform;group.SetParent(fit,false);
                    CloneChild(roots,"Utileria","Sala "+p.id,group,p.shift);
                    // Retain furniture and equipment; old wall overlays belong to the old partitions.
                    var detail=CloneChild(roots,"AmbientacionReferencias","Sala "+p.id,group,p.shift);
                    if(detail!=null)foreach(Transform c in detail.transform.Cast<Transform>().ToArray())
                        if(c.name.StartsWith("Revestimiento"))Object.DestroyImmediate(c.gameObject);
                    foreach(var rootName in new[]{"LucesTecho","IluminacionDeTrabajo"})
                    {
                        var r=roots.FirstOrDefault(x=>x.name==rootName);
                        if(r!=null)foreach(Transform c in r.transform)if(c.name.EndsWith("sala "+p.id))Clone(c.gameObject,group,p.shift);
                    }
                    var screens=roots.FirstOrDefault(x=>x.name=="Pantallas");
                    if(screens!=null)foreach(Transform c in screens.transform)if(c.name.Contains("(sala "+p.id+")"))Clone(c.gameObject,group,p.shift);
                    if(p.id==4){var boat=roots.FirstOrDefault(x=>x.name=="Barco");if(boat!=null){var b=Clone(boat,group,p.shift);foreach(var mb in b.GetComponentsInChildren<MonoBehaviour>())mb.enabled=false;}}
                    if(p.id==1)
                    {
                        var original=roots.SelectMany(x=>x.GetComponentsInChildren<GaleriaHolografica>()).FirstOrDefault();
                        if(original!=null){gallery=group.gameObject.AddComponent<GaleriaHolografica>();EditorUtility.CopySerialized(original,gallery);gallery.pedestals=group.GetComponentsInChildren<PropTag>().Where(x=>x.kind=="pedestal_holo").OrderBy(x=>x.transform.position.x).Select(x=>x.transform).ToArray();}
                    }
                    if(p.id==6)
                    {
                        var r=roots.FirstOrDefault(x=>x.name=="SalasInmersivas");
                        if(r!=null)foreach(var c in r.GetComponentsInChildren<RoomInteraction>())if(c.roomId==6){var g=Clone(c.gameObject,group,p.shift);foreach(var mb in g.GetComponentsInChildren<MonoBehaviour>())mb.enabled=false;}
                    }
                    FitRoom(group,p);
                    float cx=(p.rect.x+p.rect.y)*.5f,cz=(p.rect.z+p.rect.w)*.5f;
                    destinations.Add(new IfcDestination{label=p.name,floor=p.floor,position=new Vector3(cx,p.y+1.6f,-(p.rect.w-.8f)),target=new Vector3(cx,p.y+1.3f,-(p.rect.z+.8f))});
                }
                Cowork(fit);
                destinations.Add(new IfcDestination{label="Cowork",floor=2,position=new Vector3(19,1.6f,-10.8f),target=new Vector3(21,1.1f,-6.8f)});
                var player=new GameObject("Visita_IFC");var cc=player.AddComponent<CharacterController>();cc.height=1.7f;cc.radius=.24f;cc.center=new Vector3(0,.85f,0);cc.stepOffset=.22f;
                var cameraObject=new GameObject("Main Camera");cameraObject.transform.SetParent(player.transform,false);cameraObject.transform.localPosition=Vector3.up*1.6f;cameraObject.tag="MainCamera";
                var cam=cameraObject.AddComponent<Camera>();cam.nearClipPlane=.06f;cam.farClipPlane=150;cam.fieldOfView=70;cameraObject.AddComponent<AudioListener>();
                var visit=player.AddComponent<IfcVisit>();visit.view=cam;visit.destinations=destinations.ToArray();visit.gallery=gallery;
                player.transform.position=destinations[0].position-Vector3.up*1.6f;
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.32f,.34f,.38f);
                PolishBuilder.Build();
                EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
                Refine();
                File.WriteAllText("Temp/IFC/unity-import.txt","Scene: "+ScenePath+"\n455 IFC elements; original coordinates retained in inventory.\n12 destinations; first floor -3.55, second floor 0 / +0.60.\n");
                Debug.Log("[IFC] Edificio y distribución construidos en "+ScenePath);
            }
            finally{EditorSceneManager.ClosePreviewScene(source);}
        }
        static GameObject CloneChild(GameObject[] roots,string root,string child,Transform parent,Vector3 shift)
        {var r=roots.FirstOrDefault(x=>x.name==root);var c=r==null?null:r.transform.Find(child);return c==null?null:Clone(c.gameObject,parent,shift);}
        static GameObject Clone(GameObject original,Transform parent,Vector3 shift)
        {var o=Object.Instantiate(original,parent);o.name=original.name;o.transform.position=original.transform.position+shift;return o;}
        static Material Material(string name,Color c,float smooth=.2f)
        {
            string path=Dir+"/Materials/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",c);m.SetFloat("_Smoothness",smooth);m.SetFloat("_Cull",0);EditorUtility.SetDirty(m);return m;
        }
        static void ImportShell()
        {
            var info=JsonUtility.FromJson<Inventory>(File.ReadAllText(Dir+"/inventory.json")).elements.ToDictionary(x=>x.id);
            var root=new GameObject("Edificio_IFC_original").transform;
            var wall=Material("Muros",new Color(.61f,.60f,.57f));var floor=Material("Hormigon",new Color(.33f,.34f,.35f),.3f);
            var steel=Material("Metal",new Color(.15f,.17f,.19f),.5f);var glass=Material("Vidrio",new Color(.22f,.38f,.45f),.8f);var wood=Material("Puertas",new Color(.28f,.18f,.1f));
            using(var r=new BinaryReader(File.OpenRead(Dir+"/centro.bytes")))
            {
                int count=r.ReadInt32();for(int i=0;i<count;i++)
                {
                    int id=r.ReadInt32(),nv=r.ReadInt32(),nt=r.ReadInt32();var v=new Vector3[nv];for(int j=0;j<nv;j++)v[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    var triangles=new int[nt];for(int j=0;j<nt;j++)triangles[j]=r.ReadInt32();
                    var mesh=new Mesh{name="IFC_"+id,indexFormat=IndexFormat.UInt32};mesh.vertices=v;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();
                    var uv=new Vector2[nv];for(int j=0;j<nv;j++)uv[j]=new Vector2(v[j].x,v[j].z);mesh.uv=uv;
                    string path=Dir+"/Meshes/"+id+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old==null)AssetDatabase.CreateAsset(mesh,path);else{EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);mesh=old;}
                    var e=info[id];var o=new GameObject(e.type+" #"+id+" "+e.name);o.transform.SetParent(root,false);o.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var renderer=o.AddComponent<MeshRenderer>();renderer.sharedMaterial=e.type.Contains("Wall")?wall:e.type=="IfcSlab"?floor:e.type=="IfcDoor"?wood:e.type=="IfcWindow"||e.type=="IfcPlate"?glass:steel;
                    // Curtains and windows stay visual; slabs, walls and stairs define walkable geometry.
                    if(e.type.Contains("Wall")||e.type=="IfcSlab"||e.type=="IfcColumn"||e.type=="IfcStairFlight"||e.type=="IfcRampFlight")o.AddComponent<MeshCollider>().sharedMesh=mesh;
                    o.isStatic=true;
                }
            }
        }
        static GameObject Box(Transform p,string n,Vector3 at,Vector3 size,Material mat,bool solid=true)
        {var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=n;o.transform.SetParent(p,false);o.transform.position=at;o.transform.localScale=size;o.GetComponent<Renderer>().sharedMaterial=mat;if(!solid)Object.DestroyImmediate(o.GetComponent<Collider>());return o;}
        static void FitRoom(Transform parent,Placement p)
        {
            var q=p.rect;float cx=(q.x+q.y)/2,cz=(q.z+q.w)/2;
            var dark=Material("Panel_oscuro",new Color(.055f,.065f,.08f));var pale=Material("Panel_claro",new Color(.65f,.63f,.59f));
            var finish=p.floor==1?dark:pale;
            // Exhibition screens are freestanding additions, never cuts to IFC structure.
            if(p.floor==1)
            {
                string name=p.id==7?"Ref_Constelaciones":p.id==8?"Ref_Oceano":null;
                var projection=name==null?null:AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.Materials+"/"+name+".mat");
                Box(parent,"Panel de exposición",new Vector3(cx,p.y+1.4f,-(q.z+.18f)),new Vector3(q.y-q.x-.5f,2.8f,.10f),projection!=null?projection:finish);
            }
            else
            {
                var light=new GameObject("Luz de ambiente de sala").AddComponent<Light>();light.transform.SetParent(parent,false);light.transform.position=new Vector3(cx,p.y+2.5f,-cz);light.type=LightType.Point;light.range=8;light.intensity=3;light.color=new Color(1,.93f,.82f);light.shadows=LightShadows.None;
            }
            var text=new GameObject("Nombre de sala");text.transform.SetParent(parent,false);text.transform.position=new Vector3(cx,p.y+2.5f,-(q.z+.26f));text.transform.rotation=Quaternion.Euler(0,180,0);
            var tm=text.AddComponent<TextMesh>();tm.text=p.name;tm.fontSize=56;tm.characterSize=.035f;tm.anchor=TextAnchor.MiddleCenter;tm.color=p.floor==1?Color.white:new Color(.12f,.15f,.2f);CentroInnovacion.Runtime.Texto3D.Aplicar(tm);
        }
        static void Cowork(Transform parent)
        {
            var g=new GameObject("Piso 2 · Cowork").transform;g.SetParent(parent,false);
            for(int row=0;row<2;row++)for(int col=0;col<2;col++)
            {
                float x=18.3f+col*3,z=6+row*3;
                Prefab("modern_coffee_table_01",g,new Vector3(x,0,-z),0);
                Prefab("modern_arm_chair_01",g,new Vector3(x-1.05f,0,-z),90);
                Prefab("mid_century_lounge_chair",g,new Vector3(x+1.05f,0,-z),-90);
            }
            Prefab("potted_plant_01",g,new Vector3(23.4f,0,-10.8f),0);
            var l=new GameObject("Luz cowork").AddComponent<Light>();l.transform.SetParent(g,false);l.transform.position=new Vector3(20,2.9f,-8);l.type=LightType.Point;l.range=10;l.intensity=4;
        }
        [MenuItem("Tools/Centro Innovación/25 Afinar distribución IFC")]
        public static void Refine()
        {
            if(Application.isPlaying||SceneManager.GetActiveScene().path!=ScenePath)return;
            var visit=Object.FindAnyObjectByType<IfcVisit>();if(visit==null)return;
            Vector3[] eyes={new Vector3(16,-1.95f,-6.9f),new Vector3(15.8f,-1.95f,-4.0f),new Vector3(10,-1.95f,-4),new Vector3(21.1f,-1.95f,-12.6f),new Vector3(30.8f,-1.95f,-5),new Vector3(34.9f,-1.85f,-4.5f),new Vector3(9.8f,1.6f,-10),new Vector3(10,1.6f,-5.3f),new Vector3(26.7f,2.2f,-6),new Vector3(26.6f,2.2f,-10.5f),new Vector3(39.5f,2.2f,-6),new Vector3(18.4f,1.6f,-11.4f)};
            Vector3[] aims={new Vector3(12.4f,-2.1f,-8.5f),new Vector3(18,-2.2f,-1.2f),new Vector3(12.3f,-2.2f,-1),new Vector3(20.3f,-2.7f,-10.4f),new Vector3(28,-2.6f,-1.7f),new Vector3(38.2f,-2.1f,-4.5f),new Vector3(13.7f,1,-6.2f),new Vector3(12.3f,1,-2.2f),new Vector3(32.5f,1.5f,-2.3f),new Vector3(31,1.7f,-9.3f),new Vector3(44,1.5f,-2.3f),new Vector3(21,1,-7.7f)};
            for(int i=0;i<eyes.Length;i++){visit.destinations[i].position=eyes[i];visit.destinations[i].target=aims[i];}
            var fit=GameObject.Find("Distribucion_por_pisos").transform;
            var model=fit.Find("Piso 1 · Maqueta interactiva");if(model!=null)model.position=new Vector3(1.5f,0,-.6f);
            foreach(var tm in fit.GetComponentsInChildren<TextMesh>())if(tm.name=="Nombre de sala")tm.transform.rotation=Quaternion.identity;
            // Independent material copies retain the prepared PBR textures without editing their source assets.
            foreach(var pair in new[]{new[]{"Hormigon","Acab_Piso_claro"},new[]{"Muros","Acab_Pared"}})
            {
                var sourceMat=AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.Materials+"/"+pair[1]+".mat");
                var target=AssetDatabase.LoadAssetAtPath<Material>(Dir+"/Materials/"+pair[0]+".mat");
                if(sourceMat!=null&&target!=null){target.CopyPropertiesFromMaterial(sourceMat);target.SetFloat("_Cull",0);EditorUtility.SetDirty(target);}
            }
            AssetDatabase.StartAssetEditing();
            try{foreach(var mf in GameObject.Find("Edificio_IFC_original").GetComponentsInChildren<MeshFilter>())
            {
                var mesh=mf.sharedMesh;var vertices=mesh.vertices;var normals=mesh.normals;var uv=new Vector2[vertices.Length];
                for(int i=0;i<uv.Length;i++){var v=vertices[i];var n=normals[i];uv[i]=Mathf.Abs(n.y)>.6f?new Vector2(v.x,v.z):Mathf.Abs(n.x)>.6f?new Vector2(v.z,v.y):new Vector2(v.x,v.y);}
                mesh.uv=uv;
                if(mf.name.StartsWith("IfcSlab"))
                {
                    var all=mesh.triangles;var surface=new List<int>();var underside=new List<int>();
                    for(int k=0;k<all.Length;k+=3){var n=Vector3.Cross(vertices[all[k+1]]-vertices[all[k]],vertices[all[k+2]]-vertices[all[k]]).normalized;var dst=n.y<-.7f?underside:surface;dst.Add(all[k]);dst.Add(all[k+1]);dst.Add(all[k+2]);}
                    mesh.subMeshCount=2;mesh.SetTriangles(surface,0);mesh.SetTriangles(underside,1);
                    mf.GetComponent<MeshRenderer>().sharedMaterials=new[]{AssetDatabase.LoadAssetAtPath<Material>(Dir+"/Materials/Hormigon.mat"),AssetDatabase.LoadAssetAtPath<Material>(ProjectPaths.Materials+"/Acab_Cielo.mat")};
                }
                EditorUtility.SetDirty(mesh);
            }}finally{AssetDatabase.StopAssetEditing();}
            var preview=EditorSceneManager.OpenPreviewScene(TourSceneBuilder.TourScene);
            try
            {
                var originals=preview.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<RoomInteraction>()).ToArray();
                foreach(int id in new[]{5,6,7,8})
                {
                    var p=Places.First(x=>x.id==id);var group=fit.Find("Piso "+p.floor+" · "+p.name);var existing=group.GetComponentInChildren<RoomInteraction>();
                    var original=originals.FirstOrDefault(x=>x.roomId==id);if(original==null)continue;
                    if(existing==null)existing=Clone(original.gameObject,group,p.shift).GetComponent<RoomInteraction>();
                    existing.enabled=true;existing.bounds=p.rect;
                    if(existing is BahiaPirata bp){bp.floorY=-3.55f;bp.chest=group.GetComponentsInChildren<PropTag>().FirstOrDefault(t=>t.kind=="cofre")?.transform;}
                    if(existing is CieloElqui sky)sky.ceilingY=-.40f;
                    if(existing is BajoElMar sea)sea.floorY=-3.55f;
                    if(existing is MaquetaViva ma && original is MaquetaViva src){ma.waterBaseY=src.waterBaseY-3.55f;ma.boatCenter=src.boatCenter+p.shift+new Vector3(1.5f,0,-.6f);}
                }
            }
            finally{EditorSceneManager.ClosePreviewScene(preview);}
            visit.interactions=fit.GetComponentsInChildren<RoomInteraction>().Where(x=>!(x is GaleriaHolografica)).ToArray();
            var oldCowork=fit.Find("Piso 2 · Cowork");if(oldCowork!=null)Object.DestroyImmediate(oldCowork.gameObject);
            var cowork=new GameObject("Piso 2 · Cowork").transform;cowork.SetParent(fit,false);
            for(int row=0;row<2;row++)for(int col=0;col<2;col++)
            {
                float x=18.3f+col*3,z=6.4f+row*3;
                Prefab("metal_office_desk",cowork,new Vector3(x,0,-z),0);
                Prefab("SchoolChair_01",cowork,new Vector3(x,0,-(z+.85f)),0);
                Prefab("classic_laptop",cowork,new Vector3(x,.76f,-z),180);
                Prefab("office_notepads_a4",cowork,new Vector3(x+.5f,.76f,-z),0);
            }
            Prefab("pachira_aquatica_01_b",cowork,new Vector3(23.3f,0,-10.8f),0);
            var light=new GameObject("Luz cowork").AddComponent<Light>();light.transform.SetParent(cowork,false);light.transform.position=new Vector3(20,2.8f,-8);light.type=LightType.Point;light.range=9;light.intensity=3;
            visit.Go(0);EditorUtility.SetDirty(visit);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());AssetDatabase.SaveAssets();
            File.WriteAllText("Temp/IFC/refinado.txt","Encuadres, columna de maqueta, materiales PBR, cowork y cuatro experiencias reconectadas.");
        }
        static void Prefab(string name,Transform parent,Vector3 at,float yaw)
        {
            var guid=AssetDatabase.FindAssets(name+" t:Prefab",new[]{"Assets/Prefabs/PropsRealistas"}).FirstOrDefault();if(guid==null)return;
            var o=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)));o.transform.SetParent(parent,false);o.transform.position=at;o.transform.rotation=Quaternion.Euler(0,yaw,0);
        }
    }
}
