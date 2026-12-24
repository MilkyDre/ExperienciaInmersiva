using UnityEngine;
using System.Collections.Generic;

namespace CentroInnovacion
{
    // Keep lights on the visitor's floor; avoid illumination leaking through slabs.
    public class IfcLighting:MonoBehaviour
    {
        public Camera view;
        public Light[] lights;
        float next;
        readonly List<Light> nearby = new List<Light>();
        void Update()
        {
            if(view==null||lights==null||Time.unscaledTime<next)return;
            next=Time.unscaledTime+.25f;
            bool lower=view.transform.position.y<0;
            RenderSettings.ambientLight=lower?new Color(.08f,.10f,.14f):new Color(.21f,.23f,.26f);
            nearby.Clear();
            foreach(var l in lights)if(l!=null)
            {
                var d=l.transform.position-view.transform.position;
                l.enabled=false;
                l.shadows=LightShadows.None;
                if((l.transform.position.y<0)==lower&&d.sqrMagnitude<81)nearby.Add(l);
            }
            nearby.Sort((a,b)=>(a.transform.position-view.transform.position).sqrMagnitude.CompareTo((b.transform.position-view.transform.position).sqrMagnitude));
            bool shadowUsed=false;
            for(int i=0;i<Mathf.Min(6,nearby.Count);i++)
            {
                var l=nearby[i];l.enabled=true;
                if(!shadowUsed&&l.type==LightType.Spot&&(l.transform.position-view.transform.position).sqrMagnitude<25)
                {l.shadows=LightShadows.Soft;shadowUsed=true;}
            }
        }
    }
}
