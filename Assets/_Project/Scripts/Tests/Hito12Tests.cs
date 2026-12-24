using System.Collections.Generic;
using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Hito 12: utilería realista de Poly Haven (prefabs de PropsRealistasBuilder) colocada desde props.json con las reglas P01-P08.
    public class Hito12Tests
    {
        static LayoutDto Layout() { return JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json")); }
        static PropsFile Props() { return JsonUtility.FromJson<PropsFile>(File.ReadAllText("Assets/_Project/Data/props.json")); }

        [Test]
        public void PropsRealistas_TienenPrefabYSonValidos()
        {
            var d = Layout(); var props = Props();
            var reales = props.props.Where(p => !string.IsNullOrEmpty(p.prefab)).ToList();
            Assert.GreaterOrEqual(reales.Count, 20);
            foreach (var p in reales)
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/PropsRealistas/" + p.prefab + ".prefab"), "falta el prefab " + p.prefab);
            Assert.AreEqual(2, props.props.Count(p => p.room == 14 && p.kind == "silla_panel" && p.prefab == "modern_arm_chair_01"));
            var path = TourPlanner.Build(d);
            Assert.IsFalse(PropValidator.Validate(d, path, props).Any(i => i.Severity == Severity.Error));
            Assert.IsFalse(PeopleValidator.Validate(d, path, props, PeoplePlanner.Plan(d, path, props)).Any(i => i.Severity == Severity.Error));
        }

        [Test]
        public void LucesDeTrabajo_ConosDentroDeLaSalaYSinIluminarSalasOscuras()
        {
            var d = Layout();
            var lights = LightPlanner.Accents(d, Props());
            Assert.IsNotEmpty(lights);
            Assert.LessOrEqual(lights.Count, 8, "Mantener acotado el coste de sombras en el kiosco");
            foreach (var light in lights)
            {
                var room = d.rooms.First(r => r.id == light.roomId);
                Assert.AreNotEqual(Lighting.Dark, room.lighting);
                Assert.AreNotEqual(Lighting.Natural, room.lighting);
                Assert.IsTrue(room.rects.Any(r => light.x - light.floorRadius > r.x0 && light.x + light.floorRadius < r.x1
                    && light.z - light.floorRadius > r.z0 && light.z + light.floorRadius < r.z1));
                Assert.That(light.y, Is.InRange(0.1f, d.shell.clearHeight));
                Assert.That(light.temperature, Is.InRange(3000f, 4500f));
                float radius = light.y * Mathf.Tan(light.spotAngle * Mathf.Deg2Rad / 2f);
                Assert.AreEqual(light.floorRadius, radius, 0.001f);
            }
        }

        [Test]
        public void PropValidator_SobreLaMesaYColgandoSiPeroNoAtravesandoElTecho()
        {
            var d = Layout();
            var path = TourPlanner.Build(d);
            var mesa = new PropDto { room = 14, kind = "mesa_mentoria", x = 42.6f, z = 10.5f, w = 1.9f, d = 1.9f, h = 0.9f };
            var notas = new PropDto { room = 14, kind = "notas", x = 42.4f, z = 10.35f, w = 0.07f, d = 0.07f, h = 0.02f, y = 0.74f };
            var lampara = new PropDto { room = 14, kind = "lampara_techo", x = 42.6f, z = 10.5f, w = 0.55f, d = 0.55f, h = 1.36f, y = 1.89f };
            var file = new PropsFile { props = new List<PropDto> { mesa, notas, lampara } };
            var issues = PropValidator.Validate(d, path, file).Where(i => i.Code == "P05" || i.Code == "P08").ToList();
            Assert.IsEmpty(issues, string.Join("\n", issues.Select(i => i.Message)));

            lampara.y = 2.2f;   // 2,2 + 1,36 > alto libre
            Assert.IsTrue(PropValidator.Validate(d, path, file).Any(i => i.Code == "P08"));
            var piso = new PropDto { room = 14, kind = "planta", x = 42.6f, z = 10.5f, w = 0.6f, d = 0.6f, h = 1.3f };   // en el piso, choca con la mesa
            file.props.Add(piso);
            Assert.IsTrue(PropValidator.Validate(d, path, file).Any(i => i.Code == "P05"));
        }
    }
}
