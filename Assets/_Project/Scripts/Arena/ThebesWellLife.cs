using System.Collections.Generic;
using Gladiator.Character;
using Gladiator.Combat;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The women at the wells (<see cref="ThebesCity.WellSpots"/>), their jars on the ground beside them: by day one or two
    /// at a well, chatting - now facing the well, now turned to each other. Made the first time the player comes near a
    /// well (one at a time), shown only near and by day. Civilians: whoever strikes one has the watch on him.
    /// </summary>
    public class ThebesWellLife : MonoBehaviour
    {
        class Well { public Vector3 At; public List<string> Marks; public bool Made, Shown; public readonly List<Fighter> Women = new List<Fighter>(); public float T; }
        readonly List<Well> wells = new List<Well>();
        Fighter player; float checkT;
        public static int Made { get; private set; }

        static readonly string[] Names = { "Vecina", "Aguatera", "Ciudadana", "Tejedora", "Anciana", "Criada" };
        static readonly Color[] Cloth = { new Color(0.78f, 0.72f, 0.6f), new Color(0.62f, 0.36f, 0.32f), new Color(0.5f, 0.56f, 0.62f), new Color(0.72f, 0.62f, 0.42f), new Color(0.55f, 0.6f, 0.45f), new Color(0.66f, 0.5f, 0.56f) };

        public static ThebesWellLife Attach(GameObject host, Fighter p)
        {
            var l = host.AddComponent<ThebesWellLife>();
            l.player = p; Made = 0;
            foreach (var w in ThebesCity.WellSpots) l.wells.Add(new Well { At = w.at, Marks = w.marks, T = Random.Range(0f, 6f) });
            return l;
        }

        Fighter Woman(int seed, Vector3 at, Vector3 face)
        {
            var rng = new System.Random(seed);
            var look = CharacterAppearance.Random(rng, true);
            string name = Names[seed % Names.Length];
            look.Femininity = 0.85f + 0.15f * (float)rng.NextDouble(); look.Beard = 0; look.HairStyle = new[] { 1, 2, 3, 5 }[rng.Next(4)];
            look.Muscle = 0.25f; look.Shoulders = 0.35f;
            look.Name = name; look.Helmet = false; look.Outfit = 1; look.Shirt = 1 + seed % 3;
            look.ClothOverride = Cloth[seed % Cloth.Length] * (0.9f + 0.2f * (float)rng.NextDouble());
            var f = CharacterFactory.Create(name, look, at + Vector3.up * 0.1f, Quaternion.LookRotation(face), 50, ArmorSet.Empty);
            if (f == null) return null;
            foreach (var ai in f.GetComponents<EnemyAI>()) ai.enabled = false;
            f.Health.Unkillable = true; f.Harmless = true; f.Civilian = true;
            f.SetFacing(face);
            ThebesWatch.Instance?.Folk.Add(f);
            return f;
        }

        void Make(Well w, int id)
        {
            w.Made = true;
            for (int i = 0; i < w.Marks.Count; i++)
            {
                string m = w.Marks[i];
                var f = Woman(15000 + id * 31 + i, ThebesCity.Marks[m], ThebesCity.Faces[m]);
                if (f != null) { w.Women.Add(f); Made++; }
            }
        }

        void Update()
        {
            if (player == null) return;
            float dt = Time.deltaTime;
            if ((checkT -= dt) > 0f) return;
            checkT = 0.5f;
            Vector3 p = player.transform.position;
            bool day = Thebes.Hour >= 7f && Thebes.Hour < 19f;
            bool madeOne = false;
            for (int i = 0; i < wells.Count; i++)
            {
                var w = wells[i];
                Vector3 eye = ThebesSight.Eye(player);
                if (!w.Made && !madeOne && day && ThebesSight.Make(eye, w.At, 5f)) { Make(w, i); madeOne = true; }
                if (!w.Made) continue;
                bool on = day && ThebesSight.Show(w.Shown, eye, w.At, 5f);
                if (on != w.Shown) { w.Shown = on; foreach (var f in w.Women) if (f != null) f.gameObject.SetActive(on); }
                if (!on) continue;
                // chatting: now to the well, now to each other (every few seconds)
                w.T += 0.5f;
                bool turned = w.Women.Count == 2 && (w.T % 9f) > 5f;
                for (int k = 0; k < w.Women.Count; k++)
                {
                    var f = w.Women[k]; if (f == null) continue;
                    Vector3 home = ThebesCity.Marks[w.Marks[k]];
                    Vector3 off = home - f.transform.position; off.y = 0f;
                    if (off.magnitude > 3f) ThebesWatch.Place(f, home);
                    Vector3 face = ThebesCity.Faces[w.Marks[k]];
                    if (turned) { var o = w.Women[1 - k]; if (o != null) { face = o.transform.position - f.transform.position; face.y = 0f; } }
                    f.SetFacing(face);
                }
            }
        }
    }
}
