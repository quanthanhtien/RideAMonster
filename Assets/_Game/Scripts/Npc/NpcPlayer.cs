using System.Collections.Generic;
using UnityEngine;

namespace RideADino
{
    /// <summary>
    /// A fake "other player" living in one of the houses so the world doesn't feel empty.
    /// Loops between: wandering the plaza, riding their own house's Dino Machine, and heading out
    /// through the START ZONE on a run (hidden for a while, then walking back home).
    /// </summary>
    public class NpcPlayer : MonoBehaviour
    {
        enum State { Idle, Walk, Train, Away }

        public string displayName = "Player";
        public MachineStation homeMachine;
        public Vector3 homeCenter;
        public Transform model;
        public Animator animator;
        public float walkSpeed = 8.1f;

        State state;
        Vector3 target;
        System.Action onArrive;
        float timer;
        List<(Transform bone, Quaternion rot)> sitBones;
        float sitBlend;
        WorldLabel label;
        bool hasMove;
        static readonly int MoveSpeedId = Animator.StringToHash("MoveSpeed");
        static readonly int GroundId = Animator.StringToHash("Ground");
        float seatDrop = 0.8f;
        Vector3 modelBase;

        void Start()
        {
            if (!animator) animator = GetComponentInChildren<Animator>();
            if (animator)
                foreach (var p in animator.parameters) if (p.nameHash == MoveSpeedId) hasMove = true;
            if (animator && animator.parameters.Length > 0) animator.SetBool(GroundId, true);
            if (model)
            {
                modelBase = model.localPosition;
                sitBones = RidePose.Collect(model);
                foreach (var t in model.GetComponentsInChildren<Transform>())
                    if (t.name == "Hips") { seatDrop = Mathf.Max(0.3f, t.position.y - transform.position.y - 0.12f); break; }
            }
            if (WorldLabels.I) label = WorldLabels.I.Add(transform, Vector3.up * 2.6f, displayName, new Color(1f, 1f, 1f, 0.95f), 40f, 22);
            timer = Random.Range(0.5f, 4f);
            state = State.Idle;
        }

        void OnDestroy() { if (label != null) WorldLabels.I?.Remove(label); }

        void Update()
        {
            float dt = Time.deltaTime;
            switch (state)
            {
                case State.Idle:
                    SetMove(0);
                    timer -= dt;
                    if (timer <= 0) Decide();
                    break;
                case State.Walk:
                    Walk(dt);
                    break;
                case State.Train:
                    timer -= dt;
                    if (timer <= 0) StopTrain();
                    break;
                case State.Away:
                    timer -= dt;
                    if (timer <= 0) ComeBack();
                    break;
            }
        }

        void LateUpdate()
        {
            sitBlend = Mathf.MoveTowards(sitBlend, state == State.Train ? 1f : 0f, Time.deltaTime * 6f);
            RidePose.Apply(sitBones, sitBlend);
        }

        void Decide()
        {
            float r = Random.value;
            if (r < 0.4f && homeMachine && !homeMachine.NpcRiding)
                GoTo(homeMachine.transform.position + homeMachine.transform.right * 2.2f, StartTrain);
            else if (r < 0.65f)
                GoTo(new Vector3(Random.Range(-14f, 14f), 0, WorldMap.I ? WorldMap.I.startLineZ + 2f : 56f), GoAway);
            else
            {
                // stroll around the plaza / shops, sometimes back into the house pen
                Vector3 p = Random.value < 0.4f
                    ? homeCenter + new Vector3(Random.Range(-7f, 7f), 0, Random.Range(-7f, 7f))
                    : new Vector3(Random.Range(-80f, 80f), 0, Random.Range(-28f, 42f));
                GoTo(p, () => { state = State.Idle; timer = Random.Range(1.5f, 6f); });
            }
        }

        void GoTo(Vector3 p, System.Action arrive)
        {
            target = p;
            onArrive = arrive;
            state = State.Walk;
        }

        void Walk(float dt)
        {
            var pos = transform.position;
            var d = target - pos; d.y = 0;
            if (d.magnitude < 0.6f)
            {
                SetMove(0);
                var a = onArrive; onArrive = null;
                if (a != null) a(); else state = State.Idle;
                return;
            }
            var dir = d.normalized;
            pos += dir * walkSpeed * dt;
            pos.y = WorldMap.GroundAt(pos + Vector3.up * 3f).y;
            transform.position = pos;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(dir), 10f * dt);
            SetMove(1f);
        }

        void StartTrain()
        {
            if (!homeMachine || homeMachine.NpcRiding || !homeMachine.standPoint) { state = State.Idle; timer = 2f; return; }
            homeMachine.NpcRiding = true;
            transform.SetParent(homeMachine.standPoint, true);   // keep own scale (the machine is scaled up)
            transform.SetPositionAndRotation(homeMachine.standPoint.position, homeMachine.standPoint.rotation);
            if (model) model.localPosition = modelBase + Vector3.down * seatDrop;
            SetMove(0);
            state = State.Train;
            timer = Random.Range(12f, 30f);
        }

        void StopTrain()
        {
            if (homeMachine) homeMachine.NpcRiding = false;
            transform.SetParent(null, true);
            transform.localScale = Vector3.one;
            if (model) model.localPosition = modelBase;
            var p = homeMachine ? homeMachine.transform.position + homeMachine.transform.right * 2.2f : transform.position;
            transform.position = WorldMap.GroundAt(p + Vector3.up * 3f);
            transform.rotation = Quaternion.Euler(0, Random.Range(0f, 360f), 0);
            state = State.Idle;
            timer = Random.Range(1f, 3f);
        }

        void GoAway()
        {
            // "started a run": vanish past the start line for a while
            state = State.Away;
            timer = Random.Range(25f, 70f);
            SetVisible(false);
        }

        void ComeBack()
        {
            SetVisible(true);
            transform.position = WorldMap.GroundAt(new Vector3(Random.Range(-12f, 12f), 3f, WorldMap.I ? WorldMap.I.startLineZ : 56f));
            GoTo(homeCenter + new Vector3(Random.Range(-6f, 6f), 0, Random.Range(-6f, 6f)), () => { state = State.Idle; timer = Random.Range(2f, 6f); });
        }

        void SetVisible(bool v)
        {
            if (model) model.gameObject.SetActive(v);
            if (label != null) label.Visible = v;
        }

        void SetMove(float v) { if (animator && hasMove) animator.SetFloat(MoveSpeedId, v); }
    }
}
