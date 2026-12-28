using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Espejo reducido de las pruebas de tools/LayoutCheck/BarcoChecks.cs.
    public class BarcoTests
    {
        static LayoutDto Layout()
        {
            return JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json"));
        }

        [Test]
        public void GeometriaDelBarco_EsValida()
        {
            var d = Layout();
            var issues = BarcoValidator.Validate(d, BarcoPlanner.Plan(d));
            Assert.IsFalse(issues.Any(i => i.Severity == Severity.Error), string.Join("\n", issues.Select(i => i.ToString())));
        }

        [Test]
        public void PaloMayor_EsElPilarDeLaSala()
        {
            var p = BarcoPlanner.Plan(Layout());
            Assert.IsTrue(p.hasMast);
            Assert.AreEqual(35.4f, p.mastX, 0.01f);
            Assert.AreEqual(1, p.notches.Count, "un hueco para la salida E04");
        }

        [Test]
        public void Timon_RespetaTopesYGiroMaximo()
        {
            var h = new HelmModel();
            h.Grab();
            for (int i = 0; i < 30; i++) h.Drag(80f);
            Assert.AreEqual(270f, h.Wheel, 0.01f);
            Assert.LessOrEqual(Mathf.Abs(h.TurnRate), BarcoSafety.MaxTurnRateDegPerSec + 0.001f);
            h.Release();
            for (int i = 0; i < 200; i++) h.Tick(0.05f);
            Assert.AreEqual(0f, h.Wheel, 0.001f);
        }

        [Test]
        public void MovimientoReducido_GiraMenosDe3GradosPorSegundo()
        {
            var h = new HelmModel { Calm = BarcoSafety.CalmFactor };
            h.Grab();
            for (int i = 0; i < 30; i++) h.Drag(80f);
            Assert.LessOrEqual(Mathf.Abs(h.TurnRate), 3f);
        }

        [Test]
        public void Seguridad_NadaParpadeaMasDe3PorSegundo()
        {
            Assert.IsFalse(BarcoSafety.Validate().Any(i => i.Severity == Severity.Error));
        }
    }
}
