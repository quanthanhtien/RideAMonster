using UnityEngine;

namespace RideADino
{
    /// <summary>First-session tutorial teaching one mechanic at a time.</summary>
    public class TutorialManager : MonoBehaviour
    {
        public Transform startLine;
        public MachineStation firstMachine;
        public PenStation pen;

        WorldLabel marker;
        int shownStep = -1;
        float bob;
        bool rodeWild;

        GameManager G => GameManager.I;

        void Start()
        {
            if (WorldLabels.I) marker = WorldLabels.I.Add(transform, Vector3.zero, "<size=110><b>▼</b></size>", new Color(1f, 0.9f, 0.2f), 400f, 80);
            if (RunController.I) RunController.I.OnMessage += (t, c) => { if (RunController.I.Capturing) rodeWild = true; };
            if (G) G.OnDinoTamed += _ => { if (G.Data.tutorialStep == 1) { tutCatches++; if (tutCatches >= 2) finishAt = Time.unscaledTime + 1.6f; } };
        }

        bool migrated;
        void Update()
        {
            if (!G) return;
            if (!migrated) { migrated = true; if (G.Data.tutorialStep == 7 && G.Data.unlockedAuraIds.Count > 0) { G.Data.tutorialStep = 8; G.MarkDirty(); } }
            var run = RunController.I;
            int step = G.Data.tutorialStep;
            switch (step)
            {
                case 0:
                    // first launch: straight into the hunt (no walk out), once the loading screen is gone
                    if (run && run.IsBusy) Advance();
                    else if (run && run.State == RunState.Home && LoadingScreen.Done) run.BeginRunNow();
                    break;
                case 1: TickTutorialRun(run); break;
                case 2: Advance(); break;
                case 3: if (run && run.State == RunState.Home && G.Data.securedCatches.Count == 0 && G.Data.dinosaurs.Count >= 1) Advance(); break;
                case 4: if (G.Data.trainedStamina > 0 || (firstMachine && G.HasMachine(firstMachine.config.machineId) && GameUI.I && GameUI.I.TrainingStation)) Advance(); break;
                case 5:
                    if (G.Data.trainedStamina >= 5)
                    {
                        if (GameUI.I && GameUI.I.TrainingStation) GameUI.I.TrainingStation.StopTraining();
                        Advance();
                    }
                    break;
                case 6: TickUpgradeStep(); break;
                case 7: TickAuraStep(); break;
            }
            step = G.Data.tutorialStep;
            bool busy = run && run.IsBusy;
            GameUI.I?.SetTutorial(Hint(step, run));
            GameUI.I?.PointHand(HandTarget(step, run));
            UpdateTrail(step, run);
            UpdateSlowMotion(run);

            Transform target = busy ? null : Target(step);
            if (marker != null)
            {
                marker.Visible = target;
                if (target)
                {
                    bob += Time.deltaTime * 4f;
                    marker.target = target;
                    marker.offset = Vector3.up * (4.5f + Mathf.Sin(bob) * 0.4f);
                }
            }
        }

        // ---------------------------------------------------------------- tutorial run: jump up + land, twice
        int tutCatches;
        float runStartZ = float.NaN;
        const float RunBeforeJump = 40f;
        /// <summary>Step 1: the player has run far enough from the START ZONE (or already caught one).</summary>
        bool TutReady => tutCatches > 0 || (!float.IsNaN(runStartZ) && PlayerController.I && PlayerController.I.transform.position.z - runStartZ >= RunBeforeJump);
        float finishAt = -1f;
        PetAgent tutPet, slowedMount;
        float airSince = -1f;
        float downAt = -1f;

        // ---------------------------------------------------------------- step 6: upgrade the Monster Machine
        MachineUpgradeStation upgradeBoard;
        MachineUpgradeStation UpgradeBoard => upgradeBoard ? upgradeBoard : (upgradeBoard = FindFirstObjectByType<MachineUpgradeStation>());
        int upgradeStartTier = -2;
        void TickUpgradeStep()
        {
            var pm = MachineStation.PlayerMachine;
            if (!pm) return;
            if (upgradeStartTier == -2) upgradeStartTier = pm.OwnedTier;
            if (pm.OwnedTier > upgradeStartTier || G.Data.machineUpgradeLevel > 0) { Advance(); return; }
            var next = pm.NextTier;
            double cost = next ? next.unlockCost : G.NextMachineUpgradeCost;
            if (cost > 0 && G.Data.cash < cost) G.AddCash(cost - G.Data.cash, "tutorial_upgrade");   // enough for this one upgrade
        }

        // ---------------------------------------------------------------- step 7: buy an aura in the SHOP
        AuraConfigSO cheapestAura;
        void TickAuraStep()
        {
            if (G.Data.unlockedAuraIds.Count > 0) { GameUI.I?.CloseAll(); Advance(); return; }
            if (!cheapestAura)
                foreach (var a in G.database.auras) if (a && (!cheapestAura || a.cost < cheapestAura.cost)) cheapestAura = a;
            if (cheapestAura && G.Data.cash < cheapestAura.cost) G.AddCash(cheapestAura.cost - G.Data.cash, "tutorial_aura");   // enough for the first aura
        }

        void TickTutorialRun(RunController run)
        {
            if (run) run.NoDrain = run.IsBusy;
            if (!run || !run.IsBusy) { tutPet = null; runStartZ = float.NaN; if (finishAt < 0) tutCatches = 0; return; }
            if (float.IsNaN(runStartZ)) runStartZ = PlayerController.I.transform.position.z;
            if (run.State == RunState.Down)
            {
                if (downAt < 0) downAt = Time.unscaledTime;
                else if (Time.unscaledTime - downAt > 0.8f) { downAt = -1f; run.Revive(); }
                return;
            }
            downAt = -1f;
            if (run.Mount && run.Mount != slowedMount)
            {
                slowedMount = run.Mount;
                if (run.Mount.Speed > 12f) run.Mount.ScaleSpeed(12f / run.Mount.Speed);
            }
            if (finishAt > 0f)
            {
                if (Time.unscaledTime >= finishAt)
                {
                    finishAt = -1f;
                    run.NoDrain = false;
                    run.FinishToHome();
                    G.Data.tutorialStep = 3;   // carry them home and put them in your pen
                    G.MarkDirty();
                    AudioManager.I?.Play(SfxId.Confirm);
                }
                return;
            }
            // keep an easy monster in front of you while you're on foot or on a monster you already caught
            if (!TutReady) return;   // first let the player run a bit before asking for a jump
            bool ready = run.State == RunState.Riding && !run.Capturing;
            if (ready && (!tutPet || tutPet.State != PetState.Wild))
            {
                var p = PlayerController.I.transform.position;
                float z = p.z + 16f;   // far enough ahead to see it coming before the jump prompt
                var map = WorldMap.I;
                var at = new Vector3(map ? map.CenterX(z) + Mathf.Clamp(p.x - map.CenterX(p.z), -6f, 6f) : p.x, p.y, z);
                tutPet = HerdSpawner.I ? HerdSpawner.I.SpawnTutorial(at) : null;
            }
        }

        void Advance()
        {
            G.Data.tutorialStep++;
            G.MarkDirty();
            AudioManager.I?.Play(SfxId.Confirm);
            if (G.Data.tutorialStep == 8)
            {
                GameUI.I?.ShowBanner("TUTORIAL COMPLETE", "", new Color(0.3f, 0.8f, 0.4f), 2.5f);
                Analytics.Log("tutorial_completed", ("tames", G.Data.totalTames));
            }
        }

        /// <summary>
        /// Short hint like the reference video ("Catch the Dodo!", "Aim at the Dodo!", "Stay on the Dodo to catch it!",
        /// "GO TO YOUR PEN TO DEPOSIT"). Run hints stay on after the tutorial; home hints only during it.
        /// </summary>
        string Hint(int step, RunController run)
        {
            if (step >= 8) return "";   // tutorial complete: no more instruction text
            if (run && run.IsBusy && step == 1)
            {
                if (finishAt > 0f) return "Nice! Taking them home...";
                if (!TutReady) return "Run forward!";
                if (run.State == RunState.Riding && run.Capturing) return "Hold on!";
                if (run.State == RunState.Airborne) return run.Diving ? "" : "Tap JUMP to land on it!";
                return waitJump ? "Tap JUMP to jump!" : (tutCatches == 0 ? "Jump onto the monster!" : "Again! Jump onto the next one!");
            }
            if (run && run.IsBusy)
            {
                if (run.State == RunState.Riding && run.Mount && run.Capturing)
                    return run.LosingGrip ? "Jump off!" : $"Stay on the {run.Mount.Config.displayName} to catch it!";
                if (run.State == RunState.Airborne)
                    return run.PredictedTarget && !run.Diving ? $"Jump onto the {run.PredictedTarget.Config.displayName}!" : "";
                if (step < 6 && run.State == RunState.Riding)
                {
                    var t = run.PredictedTarget ? run.PredictedTarget : TameDonut.GuideTarget(PlayerController.I.transform.position);
                    if (t) return run.PredictedTarget ? $"Jump onto the {t.Config.displayName}!" : $"Catch the {t.Config.displayName}!";
                }
                return "";
            }
            var cur = InteractionSystem.I ? InteractionSystem.I.Current : null;
            bool training = GameUI.I && GameUI.I.TrainingStation;
            if (G.Data.securedCatches.Count > 0)
                return cur is PenStation ? "Tap PLACE to put it in your pen!" : "Carry your monster to your pen!";
            return step switch
            {
                0 => "Walk to the START ZONE!",
                4 => cur is MachineStation ? "Tap RIDE to train!" : "Go to your Monster Machine!",
                5 => training ? "Stay on it: ⚡ Stamina goes up!" : (cur is MachineStation ? "Tap RIDE to train!" : "Go to your Monster Machine!"),
                6 => cur is MachineUpgradeStation ? "Tap UPGRADE: a stronger machine!" : "Upgrade your Monster Machine!",
                7 => GameUI.I && GameUI.I.ShopOpen ? "Buy an Aura: more ⚡ Stamina!" : "Open the SHOP to buy an Aura!",
                _ => ""
            };
        }

        // ---------------------------------------------------------------- slow motion during the spotlight
        bool ownsTimeScale;
        const float SlowScale = 0.05f;   // near-freeze: the player has time to tap

        void UpdateSlowMotion(RunController run)
        {
            bool want = GameUI.I && GameUI.I.FocusActive && run && run.IsBusy;
            if (!want && !ownsTimeScale) return;
            ownsTimeScale = true;
            float target = want ? SlowScale : 1f;
            Time.timeScale = Mathf.MoveTowards(Time.timeScale, target, Time.unscaledDeltaTime * (want ? 4f : 6f));
            Time.fixedDeltaTime = 0.02f * Time.timeScale;
            if (!want && Mathf.Approximately(Time.timeScale, 1f)) { Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f; ownsTimeScale = false; }
        }

        void OnDisable() { if (ownsTimeScale) { Time.timeScale = 1f; Time.fixedDeltaTime = 0.02f; ownsTimeScale = false; } }

        // ---------------------------------------------------------------- ground arrow trail (white chevrons to the target)
        readonly System.Collections.Generic.List<GameObject> trail = new System.Collections.Generic.List<GameObject>();
        const int TrailCount = 7;
        const float TrailGap = 2.6f;

        void UpdateTrail(int step, RunController run)
        {
            Vector3? goal = null;
            var p = PlayerController.I;
            if (p && step >= 8 && !(run && run.IsBusy) && G.Data.securedCatches.Count == 0 && startLine
                && !(GameUI.I && GameUI.I.TrainingStation) && p.transform.position.z < startLine.position.z - 4f)
                goal = startLine.position;   // tutorial done: the path to the next hunt
            else if (p && step < 6)
            {
                if (run && run.IsBusy)
                {
                    if (run.State == RunState.Riding && !run.Capturing)
                    {
                        var t = run.PredictedTarget ? run.PredictedTarget : TameDonut.GuideTarget(p.transform.position);
                        if (t) goal = t.transform.position;
                    }
                }
                else
                {
                    Transform tt = G.Data.securedCatches.Count > 0 && pen ? pen.transform : Target(step);
                    if (tt) goal = tt.position;
                }
            }
            if (trail.Count == 0) BuildTrail();
            Vector3 from = p ? p.transform.position : Vector3.zero;
            Vector3 dir = goal.HasValue ? goal.Value - from : Vector3.zero; dir.y = 0;
            float dist = dir.magnitude;
            bool show = goal.HasValue && dist > 3f;
            if (show) dir /= dist;
            float scroll = Mathf.Repeat(Time.time * 4f, TrailGap);
            for (int i = 0; i < trail.Count; i++)
            {
                float d = 1.6f + i * TrailGap + scroll;
                bool on = show && d < dist - 1.5f;
                if (trail[i].activeSelf != on) trail[i].SetActive(on);
                if (!on) continue;
                var pos = WorldMap.GroundAt(from + dir * d + Vector3.up * 3f, 6f) + Vector3.up * 0.08f;
                trail[i].transform.SetPositionAndRotation(pos, Quaternion.LookRotation(dir));
            }
        }

        void BuildTrail()
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", new Color(1f, 1f, 1f, 0.9f));
            for (int i = 0; i < TrailCount; i++)
            {
                var root = new GameObject("TutorialChevron");
                root.transform.SetParent(transform, false);
                foreach (float s in new[] { -1f, 1f })
                {
                    var bar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    Destroy(bar.GetComponent<Collider>());
                    bar.transform.SetParent(root.transform, false);
                    bar.transform.localPosition = new Vector3(s * 0.42f, 0, -0.3f);
                    bar.transform.localRotation = Quaternion.Euler(0, -s * 50f, 0);
                    bar.transform.localScale = new Vector3(0.32f, 0.06f, 1.25f);
                    var r = bar.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                root.SetActive(false);
                trail.Add(root);
            }
        }

        /// <summary>The tutorial hand taps JUMP when a jump would catch something, and the button to press at home.</summary>
        bool waitJump; RunState waitState; float watchUntil;

        RectTransform HandTarget(int step, RunController run)
        {
            var ui = GameUI.I;
            if (!ui || step >= 8) return null;
            if (step == 6) return !(run && run.IsBusy) && InteractionSystem.I && InteractionSystem.I.Current is MachineUpgradeStation ? ui.InteractButtonRect : null;
            if (step == 7) return run && run.IsBusy || ui.TrainingStation || (!ui.ShopOpen && InteractionSystem.I && InteractionSystem.I.Current) ? null : ui.AuraTutorialRect;   // SHOP tile, then the aura's price
            if (finishAt > 0f) { waitJump = false; return null; }
            if (step == 1 && run && run.IsBusy && !TutReady) { waitJump = false; return null; }   // done: heading home, no more prompts
            if (run && run.IsBusy)
            {
                // once a jump would land, the prompt WAITS for the player: it stays up (with near-frozen time) until JUMP is
                // pressed, even if the monster drifts out of range in the meantime
                if (waitJump && (run.State != waitState || run.Capturing || (run.State == RunState.Airborne && run.Diving)))
                {
                    waitJump = false;
                    if (run.Capturing) watchUntil = Time.unscaledTime + 3.5f;
                    else watchUntil = Time.unscaledTime + 0.9f;   // watch the landing / taming for ~2 s   // let the player watch the jump / landing for ~2 s
                }
                if (run.State == RunState.Airborne) { if (airSince < 0f) airSince = Time.time; } else airSince = -1f;
                bool falling = airSince >= 0f && Time.time - airSince > 0.75f;   // past the top of the leap
                bool canJump = (run.State == RunState.Riding && !run.Capturing && run.PredictedTarget) || (run.State == RunState.Airborne && falling && run.PredictedTarget && !run.Diving);
                if (canJump && !waitJump && Time.unscaledTime >= watchUntil) { waitJump = true; waitState = run.State; }
                return waitJump ? ui.JumpButtonRect : null;
            }
            waitJump = false;
            var cur = InteractionSystem.I ? InteractionSystem.I.Current : null;
            if (G.Data.securedCatches.Count > 0) return cur is PenStation ? ui.InteractButtonRect : null;   // "Place"
            if (step == 4 && cur is MachineStation ms && ms == firstMachine && !(GameUI.I && GameUI.I.TrainingStation)) return ui.InteractButtonRect;   // "Ride"
            return null;
        }

        string Text(int step, bool busy) => step switch
        {
            0 => "Go to the START ZONE",
            1 => "Jump on a monster!",
            2 => "Fill the pink heart ♥",
            3 => "Put it in your pen",
            4 => "Ride your Monster Machine",
            5 => "Train ⚡ Stamina",
            _ => ""
        };

        Transform Target(int step) => step switch
        {
            0 => startLine,
            3 => pen ? pen.transform : null,
            4 => firstMachine ? firstMachine.transform : null,
            5 => firstMachine && !(GameUI.I && GameUI.I.TrainingStation) ? firstMachine.transform : null,
            6 => UpgradeBoard ? UpgradeBoard.transform : null,
            _ => null
        };
    }
}
