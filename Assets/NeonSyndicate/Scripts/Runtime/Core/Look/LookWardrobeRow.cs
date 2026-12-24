using System.Collections.Generic;
using UnityEngine;

namespace NeonSyndicate
{
    /// <summary>
    /// Look Revamp review: six townspeople of six trades standing still in a row (LookWardrobe.DebugRow). It waits until each
    /// body has arrived, dresses it and holds it in place; Release sends them all away.
    /// </summary>
    public sealed class LookWardrobeRow : MonoBehaviour
    {
        private static readonly string[] Trades = { "artisan", "traveler", "gardener", "dress", "robe", "worker" };
        private static readonly bool[] Women = { false, true, false, true, false, true };
        private const float Step = 0.62f;

        private readonly List<NpcController> _people = new List<NpcController>();
        private readonly List<bool> _dressed = new List<bool>();
        private Vector3 _middle, _ahead;
        private float _age;

        /// <summary>Calls the six people. The row is centred on the middle point and looks back along the ahead direction.</summary>
        internal void Begin(Vector3 middle, Vector3 ahead)
        {
            _middle = middle;
            _ahead = ahead;
            float yaw = Mathf.Atan2(-ahead.x, -ahead.z) * Mathf.Rad2Deg;
            System.Random rand = new System.Random(11);
            for (int i = 0; i < Trades.Length; i++)
            {
                Appearance look = default(Appearance);
                for (int tries = 0; tries < 200; tries++)
                {
                    look = BodyFactory.CivilianLook(rand);
                    if (look.Female == Women[i] && look.Age == AgeClass.Adult) break;
                }
                NpcController person = null;
                try { person = NpcController.Spawn(Place(i), yaw, NpcRole.Civilian, look, -1); }
                catch (System.Exception e) { Log.Exception("Look wardrobe row", e); }
                _people.Add(person);
                _dressed.Add(false);
            }
        }

        private Vector3 Place(int i)
        {
            Vector3 side = new Vector3(_ahead.z, 0f, -_ahead.x);
            return _middle + side * ((i - (Trades.Length - 1) * 0.5f) * Step);
        }

        private void Update()
        {
            _age += Time.unscaledDeltaTime;
            Quaternion facing = Quaternion.LookRotation(-_ahead, Vector3.up);
            for (int i = 0; i < _people.Count; i++)
            {
                NpcController person = _people[i];
                if (person == null) continue;
                if (!_dressed[i])
                {
                    if (!LookWardrobe.DressRow(person.gameObject, Trades[i], 40 + i * 37)) { if (_age > 8f) _dressed[i] = true; continue; }
                    _dressed[i] = true;
                    person.enabled = false;
                }
                Vector3 at = Place(i);
                person.transform.SetPositionAndRotation(new Vector3(at.x, person.transform.position.y, at.z), facing);
            }
        }

        /// <summary>Sends the six people away and removes the row.</summary>
        internal void Release()
        {
            for (int i = 0; i < _people.Count; i++) if (_people[i] != null) Destroy(_people[i].gameObject);
            _people.Clear();
            Destroy(gameObject);
        }
    }
}
