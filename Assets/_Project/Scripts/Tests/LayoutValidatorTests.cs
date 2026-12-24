using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Window > General > Test Runner > EditMode. Espejo de las pruebas de tools/LayoutCheck.
    public class LayoutValidatorTests
    {
        const string Path = "Assets/_Project/Data/layout.json";

        static LayoutDto Load() { return JsonUtility.FromJson<LayoutDto>(File.ReadAllText(Path)); }

        [Test]
        public void LayoutReal_NoTieneErrores()
        {
            var errors = LayoutValidator.Validate(Load()).Where(i => i.Severity == Severity.Error).ToList();
            Assert.IsEmpty(errors, string.Join("\n", errors.Select(e => e.ToString())));
        }

        [Test]
        public void SinPuertaEntreSalas7y8_RompeLaRuta()
        {
            var d = Load();
            d.doors.RemoveAll(x => x.id == "P08");
            Assert.IsTrue(LayoutValidator.Validate(d).Any(i => i.Code == "R06"));
        }

        [Test]
        public void SalaOscuraSinEmergencia_EsError()
        {
            var d = Load();
            d.doors.RemoveAll(x => x.id == "E07");
            Assert.IsTrue(LayoutValidator.Validate(d).Any(i => i.Code == "E01"));
        }

        [Test]
        public void PuertasQuedanLibresDeMuros()
        {
            var d = Load();
            var walls = WallPlanner.Plan(d).Where(b => b.kind == "wall").ToList();
            float t = d.shell.wallThickness;
            foreach (var door in d.doors)
            {
                float lo = door.center - door.width / 2 + 0.02f, hi = door.center + door.width / 2 - 0.02f;
                float a0 = door.axis == "X" ? door.at - t / 2 + 0.02f : lo, a1 = door.axis == "X" ? door.at + t / 2 - 0.02f : hi;
                float b0 = door.axis == "X" ? lo : door.at - t / 2 + 0.02f, b1 = door.axis == "X" ? hi : door.at + t / 2 - 0.02f;
                Assert.IsFalse(walls.Any(w => w.x0 < a1 && w.x1 > a0 && w.z0 < b1 && w.z1 > b0), "Puerta tapada: " + door.id);
            }
        }
    }
}
