using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// Another "player" on the track: rides a pet down the canyon, now and then leaps into the sky,
    /// glides and drops onto a new pet, like the player does. Purely cosmetic (never takes wild pets).
    /// </summary>
    public class NpcRider : MonoBehaviour
    {
        public Transform rider;            // character root (model inside)
        public Transform riderModel;
        public string displayName;

        Transform petRoot, petModel;
        float speed, lane, jumpTimer, airT, airDur;
        Vector3 airFrom, airTo;
        bool airborne;
        List<(Transform bone, Quaternion rot)> sitBones;
        float seatHeight = 1.5f, seatDrop = 0.8f;
        Vector3 riderModelBase;
        Animator riderAnim;
        WorldLabel label;
        static readonly int FlyId = Animator.StringToHash("Fly");
        static readonly int GroundId = Animator.StringToHash("Ground");

        static readonly List<NpcRider> All = new List<NpcRider>();
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); }

        public void Init(string name, Vector3 pos)
        {
            displayName = name;
            riderAnim = rider ? rider.GetComponentInChildren<Animator>() : null;
            if (riderModel)
            {
                riderModelBase = riderModel.localPosition;
                sitBones = RidePose.Collect(riderModel);
                foreach (var t in riderModel.GetComponentsInChildren<Transform>())
                    if (t.name == "Hips") { seatDrop = Mathf.Max(0.3f, t.position.y - rider.position.y - 0.12f); break; }
            }
            transform.position = pos;
            var map = WorldMap.I;
            lane = map ? pos.x - map.CenterX(pos.z) : 0f;
            NewPet();
            jumpTimer = Random.Range(4f, 10f);
            if (WorldLabels.I && label == null) label = WorldLabels.I.Add(rider, Vector3.up * 2.4f, name, new Color(0.85f, 0.95f, 1f, 0.95f), 70f, 22);
            else if (label != null) label.Text = name;
        }

        void OnDestroy() { if (label != null) WorldLabels.I?.Remove(label); }

        void NewPet()
        {
            if (petRoot) Destroy(petRoot.gameObject);
            var map = WorldMap.I;
            var g = GameManager.I;
            if (!map || !g) return;
            int zi = Mathf.Max(0, map.ZoneIndexAt(transform.position.z));
            var pool = new List<DinosaurConfigSO>();
            foreach (var d in g.database.dinosaurs) if (d.zoneIndex == zi && !d.isEvent && d.prefab) pool.Add(d);
            if (pool.Count == 0) foreach (var d in g.database.dinosaurs) if (d.prefab && !d.isEvent) pool.Add(d);
            var cfg = pool[Random.Range(0, pool.Count)];
            petRoot = new GameObject("NpcPet_" + cfg.displayName).transform;
            petRoot.SetParent(transform, false);
            petModel = DinoFactory.CreateModel(cfg, DinoVariant.Normal, petRoot);
            var b = petModel.gameObject.MeshBounds();
            seatHeight = Mathf.Max(0.8f, (b.max.y - petRoot.position.y) * 0.82f);
            speed = cfg.runSpeed * Random.Range(0.85f, 1.1f);
            var anim = petModel.GetComponentInChildren<Animator>();
            PetAnim.SetMoving(anim, true);
        }

        void Update()
        {
            var map = WorldMap.I;
            if (!map) return;
            float dt = Time.deltaTime;
            var pos = transform.position;
            if (!airborne)
            {
                lane += Mathf.Sin(Time.time * 0.4f + pos.x) * dt * 1.5f;
                // keep clear of the player and of other NPC riders (no riding through each other)
                if (PlayerController.I)
                {
                    var pp = PlayerController.I.transform.position;
                    if (Mathf.Abs(pp.z - pos.z) < 10f && Mathf.Abs(pp.x - pos.x) < 7f)
                        lane += Mathf.Sign(pos.x - pp.x + 0.01f) * dt * 9f;
                }
                foreach (var o in All)
                {
                    if (o == this || o.airborne) continue;
                    var op = o.transform.position;
                    if (Mathf.Abs(op.z - pos.z) < 7f && Mathf.Abs(op.x - pos.x) < 5f)
                        lane += Mathf.Sign(pos.x - op.x + 0.01f) * dt * 6f;
                }
                lane = Mathf.Clamp(lane, -map.HalfWidth + 3f, map.HalfWidth - 3f);
                pos.z += speed * dt;
                pos.x = map.CenterX(pos.z) + lane;
                pos.y = WorldMap.GroundAt(pos).y;
                transform.position = pos;
                transform.rotation = Quaternion.LookRotation(new Vector3(map.CenterX(pos.z + 2f) - map.CenterX(pos.z), 0, 2f));
                if (rider)
                {
                    rider.position = pos + Vector3.up * seatHeight - transform.forward * 0.2f;
                    rider.rotation = transform.rotation;
                    if (riderModel) riderModel.localPosition = riderModelBase + Vector3.down * seatDrop;
                }
                jumpTimer -= dt;
                if (jumpTimer <= 0) Leap();
            }
            else
            {
                airT += dt;
                float k = Mathf.Clamp01(airT / airDur);
                var p = Vector3.Lerp(airFrom, airTo, k);
                p.x = map.CenterX(p.z) + Mathf.Lerp(airFrom.x - map.CenterX(airFrom.z), lane, k);
                p.y = Mathf.Lerp(airFrom.y, airTo.y, k) + Mathf.Sin(k * Mathf.PI) * 9f;
                if (rider) { rider.position = p; rider.rotation = Quaternion.LookRotation(Vector3.forward); }
                if (k >= 1f) Land();
            }
        }

        void LateUpdate()
        {
            RidePose.Apply(sitBones, airborne ? 0f : 1f);
        }

        void Leap()
        {
            var map = WorldMap.I;
            airborne = true;
            airT = 0;
            airDur = Random.Range(1.6f, 2.6f);
            airFrom = rider ? rider.position : transform.position;
            lane = Mathf.Clamp(lane + Random.Range(-10f, 10f), -map.HalfWidth + 3f, map.HalfWidth - 3f);
            var land = transform.position + Vector3.forward * (speed * 1.25f * airDur);
            airTo = WorldMap.GroundAt(land) + Vector3.up * 1.5f;
            if (riderModel) riderModel.localPosition = riderModelBase;
            if (riderAnim && riderAnim.parameters.Length > 0) { riderAnim.SetBool(GroundId, false); riderAnim.SetBool(FlyId, true); }
            if (petRoot) { FxFactory.Poof(petRoot.position + Vector3.up, Color.white, 8); Destroy(petRoot.gameObject); petRoot = null; }
        }

        void Land()
        {
            airborne = false;
            var map = WorldMap.I;
            var p = airTo; p.x = map.CenterX(p.z) + lane;
            transform.position = WorldMap.GroundAt(p);
            NewPet();
            jumpTimer = Random.Range(5f, 12f);
            if (riderAnim && riderAnim.parameters.Length > 0) { riderAnim.SetBool(FlyId, false); riderAnim.SetBool(GroundId, true); }
        }
    }
}
