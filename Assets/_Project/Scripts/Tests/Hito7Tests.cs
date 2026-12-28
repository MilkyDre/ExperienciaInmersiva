using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;

namespace CentroInnovacion.Tests
{
    // Espejo reducido de tools/LayoutCheck/Hito7Checks.cs.
    public class Hito7Tests
    {
        [Test]
        public void Limites_SonSeguros()
        {
            Assert.IsFalse(PolishLimits.Validate().Any(i => i.Severity == Severity.Error));
        }

        [Test]
        public void ModoCalma_BajaLuzSonidoYMovimientoSinSaltos()
        {
            var c = new CalmState();
            c.Set(true);
            float prev = c.Light;
            for (int i = 0; i < 100; i++) { c.Tick(0.05f); Assert.LessOrEqual(prev - c.Light, 0.02f); prev = c.Light; }
            Assert.AreEqual(PolishLimits.CalmLightFactor, c.Light, 1e-4f);
            Assert.AreEqual(PolishLimits.CalmVolumeFactor, c.Volume, 1e-4f);
            Assert.AreEqual(BarcoSafety.CalmFactor, c.Motion, 1e-4f);
        }

        [Test]
        public void CadaSalaTieneAmbiente()
        {
            foreach (int id in new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 })
                Assert.AreEqual(id, AmbientCatalog.ForRoom(id).roomId);
        }
    }
}
