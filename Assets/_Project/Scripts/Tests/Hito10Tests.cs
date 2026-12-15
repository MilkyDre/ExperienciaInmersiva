using System.IO;
using System.Linq;
using CentroInnovacion.Core;
using NUnit.Framework;
using UnityEngine;

namespace CentroInnovacion.Tests
{
    // Hito 10 (más ideas del estudio de casos): biblioteca de materiales en el taller y rincón de mentoría con muro de ideas en la plaza.
    public class Hito10Tests
    {
        static LayoutDto Layout() { return JsonUtility.FromJson<LayoutDto>(File.ReadAllText("Assets/_Project/Data/layout.json")); }
        static PropsFile Props() { return JsonUtility.FromJson<PropsFile>(File.ReadAllText("Assets/_Project/Data/props.json")); }

        [Test]
        public void MuestrarioYRinconDeMentoria_EnSuLugarYValidos()
        {
            var d = Layout(); var props = Props();
            Assert.AreEqual(1, props.props.Count(p => p.room == 12 && p.kind == "muestrario"));
            Assert.AreEqual(1, props.props.Count(p => p.room == 14 && p.kind == "mesa_mentoria"));
            Assert.AreEqual(1, props.props.Count(p => p.room == 14 && p.kind == "muro_ideas"));
            var path = TourPlanner.Build(d);
            Assert.IsFalse(PropValidator.Validate(d, path, props).Any(i => i.Severity == Severity.Error));
            Assert.IsFalse(PeopleValidator.Validate(d, path, props, PeoplePlanner.Plan(d, path, props)).Any(i => i.Severity == Severity.Error));
        }

        [Test]
        public void MuroDeIdeas_PegaNotasSinPasarseDelMaximo()
        {
            var root = new GameObject("prueba");
            try
            {
                var board = GameObject.CreatePrimitive(PrimitiveType.Cube);
                board.transform.SetParent(root.transform);
                board.transform.position = LayoutSpace.ToWorld(41.6f, 13.25f, 0.95f);
                board.transform.localScale = new Vector3(1.6f, 1.9f, 0.5f);
                board.AddComponent<PropTag>().kind = "muro_ideas";
                var muro = new GameObject("muro").AddComponent<MuroDeIdeas>();
                muro.transform.SetParent(root.transform);
                muro.bounds = new Vector4(40.2f, 49.65f, 2.1f, 13.65f);
                muro.board = board.transform;
                muro.ideas = new[] { "Una idea", "Otra idea más larga para partir en líneas" };
                muro.maxNotes = 5;
                for (int i = 0; i < 9; i++) muro.AddAtLocal(new Vector2(0.1f * i - 0.4f, 0f), true);
                Assert.AreEqual(5, muro.NoteCount);
                // Las notas quedan del lado de la sala (al sur del muro), no detrás de la pizarra.
                var nota = muro.transform.GetChild(0);
                Assert.Less(LayoutSpace.ToPlan(nota.position).y, 13.25f);
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
