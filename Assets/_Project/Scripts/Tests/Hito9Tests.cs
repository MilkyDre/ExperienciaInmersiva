using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Hito 9 (ideas del estudio de casos): ventanal taller-plaza, pantalla en vivo en el pasillo, vitrina y mamparas curvas.
    public class Hito9Tests
    {
        static LayoutDto Layout() { return JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json")); }
        static PropsFile Props() { return JsonUtility.FromJson<PropsFile>(File.ReadAllText("Assets/_Project/Data/props.json")); }
        static ScreensFile Screens() { return JsonUtility.FromJson<ScreensFile>(File.ReadAllText("Assets/_Project/Data/screens.json")); }

        [Test]
        public void Ventanal_TallerPlaza_EsValidoYTieneVidrio()
        {
            var d = Layout();
            var v = d.windows.Single(w => w.id == "V01");
            Assert.AreEqual(12, v.a); Assert.AreEqual(14, v.b);
            Assert.IsFalse(LayoutValidator.Validate(d).Any(i => i.Severity == Severity.Error && i.Code.StartsWith("V")));
            var boxes = WallPlanner.Plan(d);
            var glass = boxes.Where(b => b.kind == "glass").ToList();
            Assert.AreEqual(1, glass.Count);
            Assert.AreEqual(v.sill, glass[0].y0, 1e-4f); Assert.AreEqual(v.head, glass[0].y1, 1e-4f);
            // El antepecho sigue siendo muro en toda la planta: nadie cruza por el ventanal.
            Assert.IsTrue(boxes.Any(b => b.kind == "wall" && b.y1 <= v.sill + 1e-4f && b.z0 <= v.center && b.z1 >= v.center));
        }

        [Test]
        public void Ventanal_Negativas()
        {
            var d = Layout(); d.windows[0].center = 9.0f;   // sobre el pilar (40,2; 8,9)
            Assert.IsTrue(LayoutValidator.Validate(d).Any(i => i.Code == "V03"));
            d = Layout(); d.windows[0].a = 4; d.windows[0].b = 12; d.windows[0].axis = "Z"; d.windows[0].at = 9.2f; d.windows[0].center = 36.0f; d.windows[0].width = 1.6f;
            Assert.IsTrue(LayoutValidator.Validate(d).Any(i => i.Code == "V05"), "un ventanal hacia la sala oscura del barco");
            d = Layout(); d.windows[0].head = 3.2f;
            Assert.IsTrue(LayoutValidator.Validate(d).Any(i => i.Code == "V02"));
            d = Layout(); d.windows[0].at = 39.0f;
            Assert.IsTrue(LayoutValidator.Validate(d).Any(i => i.Code == "V01"));
        }

        [Test]
        public void PantallaEnVivo_EnElPasillo_YNadaSeCuelgaDelVidrio()
        {
            var d = Layout(); var props = Props(); var screens = Screens();
            Assert.IsTrue(screens.screens.Any(s => s.room == 9 && s.content == ScreenCatalog.LiveTaller));
            Assert.IsFalse(WallScreenValidator.Validate(d, props, screens).Any(i => i.Severity == Severity.Error));
            var s9 = screens.screens.First(s => s.content == "taller");
            s9.x = 40.125f; s9.z = 11.4f; s9.nx = -1; s9.nz = 0;   // sobre el ventanal
            Assert.IsTrue(WallScreenValidator.Validate(d, props, screens).Any(i => i.Code == "W01"));
        }

        [Test]
        public void VitrinaYMamparas_EnSuLugarYValidas()
        {
            var d = Layout(); var props = Props();
            Assert.AreEqual(1, props.props.Count(p => p.room == 0 && p.kind == "vitrina"));
            Assert.AreEqual(1, props.props.Count(p => p.room == 0 && p.kind == "muro_curvo"));
            Assert.AreEqual(2, props.props.Count(p => p.room == 11 && p.kind == "muro_curvo"));
            Assert.IsFalse(PropValidator.Validate(d, TourPlanner.Build(d), props).Any(i => i.Severity == Severity.Error));
        }
    }
}
