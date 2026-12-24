using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CentroInnovacion
{
    [Serializable] public class IfcDestination
    {
        public string label;
        public int floor;
        public Vector3 position, target;
    }

    // Independent visit of the surveyed building. Floor changes are explicit virtual transfers.
    public class IfcVisit : MonoBehaviour
    {
        public IfcDestination[] destinations;
        public Camera view;
        public GaleriaHolografica gallery;
        public RoomInteraction[] interactions;
        public bool showInterface = true;
        public bool cinematicMode;
        CharacterController body;
        float yaw, pitch, vertical, hologramClock;
        int current;
        void Start()
        {
            body = GetComponent<CharacterController>();
            Go(0);
            if(gallery != null) {gallery.Begin(view); for(int i=0;i<3;i++)gallery.Show(i);}
            if(interactions!=null)foreach(var room in interactions)if(room!=null)room.Begin(view);
        }
        public void Go(int i)
        {
            if(destinations == null || i<0 || i>=destinations.Length)return;
            current=i; var d=destinations[i];
            if(body!=null)body.enabled=false;
            transform.position=d.position-Vector3.up*1.6f;
            var e=Quaternion.LookRotation(d.target-d.position).eulerAngles;
            yaw=e.y; pitch=e.x>180?e.x-360:e.x;vertical=0;
            transform.rotation=Quaternion.Euler(0,yaw,0);view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            if(body!=null)body.enabled=true;
        }
        void Update()
        {
            var k=Keyboard.current;var m=Mouse.current;
            if(!cinematicMode){
            if(m!=null && m.rightButton.isPressed) {var d=m.delta.ReadValue();yaw+=d.x*.12f;pitch=Mathf.Clamp(pitch-d.y*.12f,-75,75);}
            transform.rotation=Quaternion.Euler(0,yaw,0);view.transform.localRotation=Quaternion.Euler(pitch,0,0);
            Vector3 v=Vector3.zero;
            if(k!=null){if(k.wKey.isPressed)v+=transform.forward;if(k.sKey.isPressed)v-=transform.forward;if(k.dKey.isPressed)v+=transform.right;if(k.aKey.isPressed)v-=transform.right;}
            if(body!=null && body.enabled){if(body.isGrounded && vertical<0)vertical=-2;vertical-=9.81f*Time.deltaTime;body.Move((v.normalized*2.4f+Vector3.up*vertical)*Time.deltaTime);}
            }
            if(gallery!=null){gallery.Tick(Time.deltaTime,1,false);hologramClock+=Time.deltaTime;if(hologramClock>8){hologramClock=0;for(int i=0;i<3;i++)gallery.Show(i);}}
            if(interactions!=null)foreach(var room in interactions)if(room!=null)room.Tick(Time.deltaTime,1,true);
            if(!cinematicMode && m!=null && destinations[current].floor==1 && m.position.ReadValue().x>340*Mathf.Max(1,Screen.width/1920f))
            {
                var ray=view.ScreenPointToRay(m.position.ReadValue());
                if(m.leftButton.wasPressedThisFrame){if(gallery!=null)gallery.OnTap(ray);if(interactions!=null)foreach(var room in interactions)if(room!=null)room.OnTap(ray);}
                if(current==1 && interactions!=null)foreach(var room in interactions)if(room is CieloElqui)room.OnPointer(ray,m.leftButton.wasPressedThisFrame,m.leftButton.isPressed,m.leftButton.wasReleasedThisFrame);
            }
        }
        void OnGUI()
        {
            if(!showInterface)return;
            float s=Mathf.Max(1,Screen.width/1920f);GUI.matrix=Matrix4x4.Scale(Vector3.one*s);
            GUILayout.BeginArea(new Rect(18,18,310,620),GUI.skin.box);
            GUILayout.Label("CENTRO · MODELO IFC");
            GUILayout.Label("Piso 1: Melgarejo −3,55 m\nPiso 2: Aldunate y sector elevado");
            for(int i=0;i<destinations.Length;i++)if(GUILayout.Button("P"+destinations[i].floor+" · "+destinations[i].label,GUILayout.Height(32)))Go(i);
            GUILayout.Label("WASD: caminar · Botón derecho: mirar\nBotones: traslado virtual entre salas");
            GUILayout.EndArea();
        }
    }
}
