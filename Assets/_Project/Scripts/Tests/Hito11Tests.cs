using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Hito 11: coworking del 3er nivel visto desde el ágora por el patio de luz.
    public class Hito11Tests
    {
        static LayoutDto Layout() { return JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json")); }
        static CoworkingFile Cowork() { return JsonUtility.FromJson<CoworkingFile>(File.ReadAllText("Assets/_Project/Data/coworking.json")); }

        [Test]
        public void Coworking_EsValido_YElAgoraMiraHaciaArriba()
        {
            var d = Layout(); var c = Cowork();
            Assert.IsEmpty(CoworkingValidator.Validate(d, c).Where(i => i.Severity == Severity.Error).Select(i => i.ToString()));
            Assert.AreEqual(3.5f, CoworkingFile.FloorY(d), 1e-4f);
            var agora = d.rooms.Single(r => r.id == c.room);
            Assert.IsTrue(agora.hasLook);
            Assert.Greater(agora.lookY, CoworkingFile.FloorY(d), "la cámara mira por sobre el piso del 3er nivel");
            var v = c.vacio;   // el punto de mira cae sobre el vacío
            Assert.IsTrue(agora.lookX > v.x0 && agora.lookX < v.x1 && agora.lookZ > v.z0 && agora.lookZ < v.z1);
            Assert.IsTrue(c.items.Any(i => i.kind == "escritorio_cowork") && c.items.Any(i => i.kind == "cabina_telefonica"));
            Assert.GreaterOrEqual(c.personas.Count, 1);
        }

        [Test]
        public void Coworking_Negativas()
        {
            var d = Layout();
            var c = Cowork(); c.vacio.x1 = 25.9f;                    // pegado al muro del ágora
            Assert.IsTrue(CoworkingValidator.Validate(d, c).Any(i => i.Code == "C01"));
            c = Cowork(); c.room = 7;                                // sobre el cielo estrellado (sala oscura)
            Assert.IsTrue(CoworkingValidator.Validate(d, c).Any(i => i.Code == "C01" || i.Code == "C02"));
            c = Cowork(); c.baranda = 0.9f;
            Assert.IsTrue(CoworkingValidator.Validate(d, c).Any(i => i.Code == "C03"));
            c = Cowork(); c.items[0].x = 24.0f;                      // mesa sobre el vacío
            Assert.IsTrue(CoworkingValidator.Validate(d, c).Any(i => i.Code == "C04"));
            c = Cowork(); c.items[1].x = c.items[0].x;               // dos mesas en el mismo lugar
            Assert.IsTrue(CoworkingValidator.Validate(d, c).Any(i => i.Code == "C05"));
            c = Cowork(); c.personas[0].x = 24.0f;                   // persona flotando en el vacío
            Assert.IsTrue(CoworkingValidator.Validate(d, c).Any(i => i.Code == "C06"));
        }
    }
}
