using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Espejo reducido de las pruebas de tools/LayoutCheck/Hito5Checks.cs.
    public class Hito5Tests
    {
        static LayoutDto Layout() { return JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json")); }
        static PropsFile Props() { return JsonUtility.FromJson<PropsFile>(File.ReadAllText("Assets/_Project/Data/props.json")); }

        [Test]
        public void Utileria_EsValida()
        {
            var d = Layout();
            var issues = PropValidator.Validate(d, TourPlanner.Build(d), Props());
            Assert.IsFalse(issues.Any(i => i.Severity == Severity.Error), string.Join("\n", issues.Select(i => i.ToString())));
        }

        [Test]
        public void LimitesDeTiempo_SonSeguros()
        {
            Assert.IsFalse(ImmersiveSafety.Validate().Any(i => i.Severity == Severity.Error));
        }

        [Test]
        public void Cardumen_NoSaleDelVolumen()
        {
            var f = new FishSchool(36, 9.8f, 14.4f, 0.8f, 4.0f, 0.3f, 2.4f, 8);
            f.Scare(12f, 2f);
            for (int i = 0; i < 1200; i++) f.Update(0.05f);
            for (int k = 0; k < f.Count; k++)
            {
                Assert.GreaterOrEqual(f.X[k], f.MinX); Assert.LessOrEqual(f.X[k], f.MaxX);
                Assert.GreaterOrEqual(f.Z[k], f.MinZ); Assert.LessOrEqual(f.Z[k], f.MaxZ);
            }
        }

        [Test]
        public void CruzDelSur_SeCompletaConDosTrazos()
        {
            var g = new ConstellationGame(SkyCatalog.CruzDelSur());
            g.BeginStroke(0); g.Touch(1); g.EndStroke();
            g.BeginStroke(2); g.Touch(3);
            Assert.IsTrue(g.Complete);
        }

        [Test]
        public void SalasInmersivas_TienenPuntoDeMira()
        {
            var path = TourPlanner.Build(Layout());
            foreach (int room in new[] { 4, 5, 6, 7, 8 })
                Assert.IsTrue(path.stops.First(s => s.roomId == room).hasLook, "sala " + room);
        }
    }
}
