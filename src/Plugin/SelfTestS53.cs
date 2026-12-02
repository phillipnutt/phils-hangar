using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using KSP.UI.Screens;
using PhilsReusabilitySuite.Core;
using UnityEngine;

namespace PhilsReusabilitySuite
{
    /// <summary>
    /// S53 and S19, in game (test harness only).
    /// S53 (Phil, 2026-12-01: "Could we make recoveries from Phil's Hangar create a message, like the way contracts do when
    /// they complete?"): a ship drops three stages, one that comes home whole on its chute, one that lands with a burn but
    /// tips over (no legs) and one that's lost (its chute can't open), and each leaves a message in KSP's Messages app with
    /// the right colour and icon. A ship recovered with the Recover button leaves one too, saying what KSP's dialog doesn't.
    /// S19 (Phil's screenshot: the Recover prompt for Bob Kerman on EVA): kerbals and planted flags aren't hardware. No kerbal
    /// part carries the suite's module, a kerbal on EVA gets plain KSP recovery (no prompt, nothing in the bin or hangar, no
    /// message), and a parts bin holding an old kerbal or flag entry loses it when the save loads.
    /// S56 ("my game has stopped autorecovering the launch clamps from the launch pad"): the stage ship's two launch clamps,
    /// left standing on the pad, are recovered into the parts bin when the Space Center loads; nothing else is touched.
    /// </summary>
    class SelfTestS53 : MonoBehaviour
    {
        public const string SaveName = "zz_PRSSelfTestS53";
        const string StageShip = "Message Test", PodShip = "Recover Test";
        const string Spark = "liquidEngineMini.v2", Tank = "fuelTankSmallFlat";
        static bool running;
        int pass, fail;

        public static void Begin()
        {
            if (running) return;
            running = true;
            var go = new GameObject("PRSSelfTestS53");
            DontDestroyOnLoad(go);
            go.AddComponent<SelfTestS53>();
        }

        void Check(bool ok, string what)
        {
            if (ok) { pass++; Debug.Log("[PRS-TEST] PASS " + what); }
            else { fail++; Debug.LogError("[PRS-TEST] FAIL " + what); }
        }

        static void Note(string s) { Debug.Log("[PRS-TEST] " + s); }

        void Start() { StartCoroutine(Run()); }

        IEnumerator Run()
        {
            bool designRule = Suite.Settings.RequireDesign;
            Suite.Settings.RequireDesign = false;
            IEnumerator inner = Body();
            while (true)
            {
                object cur;
                try { if (!inner.MoveNext()) break; cur = inner.Current; }
                catch (Exception ex) { Check(false, "the test threw " + ex); break; }
                yield return cur;
            }
            Note("done: " + pass + " passed, " + fail + " failed");
            Suite.Settings.RequireDesign = designRule;
            Debug.Log("[PRS-TEST-DONE]");
            Destroy(gameObject);
        }

        IEnumerator WaitFor(Func<bool> cond, float timeout, string what)
        {
            float t0 = Time.realtimeSinceStartup;
            while (!cond())
            {
                if (Time.realtimeSinceStartup - t0 > timeout) { Check(false, what + " (timed out)"); yield break; }
                yield return null;
            }
        }

        static void Shot(string name)
        {
            string dir = Path.Combine(KSPUtil.ApplicationRootPath, "KSPTestHarness", "out");
            Directory.CreateDirectory(dir);
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, "prs_" + name + ".png"));
        }

        static string WriteCraft(List<SelfTestScan.Bit> bits, string name)
        {
            string dir = Path.Combine(KSPUtil.ApplicationRootPath, "saves", SaveName, "Ships", "VAB");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, name + ".craft");
            SelfTestScan.ShipCraft(bits, name).Save(path);
            return path;
        }

        IEnumerator BuildInVab(string path, int parts, string name)
        {
            EditorLogic.LoadShipFromFile(path);
            yield return WaitFor(() => EditorLogic.fetch.ship != null && EditorLogic.fetch.ship.parts.Count == parts, 30, name + " loaded (" + parts + " parts)");
            yield return new WaitForSeconds(2f);
            EditorAddon.Instance.OpenBuildPanel();
            BuildPanel panel = EditorAddon.Instance.Panel;
            yield return new WaitForSeconds(1f);
            Check(panel.Confirm(), "building " + name + " " + panel.Error);
            PRSScenario sc = PRSScenario.Instance;
            BuildJob job = sc.Jobs.LastOrDefault();
            if (job != null) sc.Outsource(job, out _);
            panel.Showing = false;
            Check(sc.Hangar.Any(x => x.Name == name && x.Ready), name + " is ready in the hangar");
            yield return new WaitForSeconds(1f);
        }

        IEnumerator ToSpaceCenter()
        {
            GamePersistence.SaveGame("persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
            HighLogic.LoadScene(GameScenes.SPACECENTER);
            yield return WaitFor(() => HighLogic.LoadedScene == GameScenes.SPACECENTER && PRSScenario.Instance != null, 90, "the Space Center opened");
            yield return new WaitForSeconds(3f);
        }

        IEnumerator Launch(string name)
        {
            PRSScenario sc = PRSScenario.Instance;
            HangarShip h = sc.Hangar.FirstOrDefault(x => x.Name == name && x.Ready);
            Check(h != null && sc.LaunchReady(h, out string err), "launching " + name + " from the hangar");
            yield return WaitFor(() => HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null && FlightGlobals.ActiveVessel.loaded && !FlightGlobals.ActiveVessel.packed && StageReturns.Instance != null, 120, name + " reached the pad");
            yield return new WaitForSeconds(5f);
        }

        /// <summary>Presses the flight Recover button, as the player does.</summary>
        static void PressRecover()
        {
            var altimeter = FindObjectOfType<AltimeterSliderButtons>();
            typeof(AltimeterSliderButtons).GetMethod("recoverVessel", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(altimeter, null);
        }

        /// <summary>The message in KSP's Messages app with this title, colour and icon, if it's there.</summary>
        static bool InMessagesApp(RecoveryMessages.Posted p)
        {
            MessageSystem ms = MessageSystem.Instance;
            if (ms == null) return false;
            return ms.FindMessages(m => m.messageTitle == p.Title && m.message == p.Text && m.color == RecoveryMessages.Color(p.Kind) && m.icon == RecoveryMessages.Icon(p.Kind)).Count > 0;
        }

        static int BinCount(PRSScenario sc) => sc.Bin.Sum(k => k.Count);
        static int ClampsInBin(PRSScenario sc) => sc.Bin.Where(k => Hardware.PartName(k.Sample) == "launchClamp1").Sum(k => k.Count);

        IEnumerator Body()
        {
            // 1. A career game of its own, every technology researched, plenty of funds.
            GameParameters gp = GameParameters.GetDefaultParameters(Game.Modes.CAREER, GameParameters.Preset.Normal);
            Game g = GamePersistence.CreateNewGame(SaveName, Game.Modes.CAREER, gp, "Squad/Flags/default", GameScenes.SPACECENTER, EditorFacility.VAB);
            HighLogic.CurrentGame = g;
            HighLogic.SaveFolder = SaveName;
            g.startScene = GameScenes.SPACECENTER;
            g.Start();
            yield return WaitFor(() => HighLogic.LoadedScene == GameScenes.SPACECENTER && PRSScenario.Instance != null && Funding.Instance != null && ResearchAndDevelopment.Instance != null, 120, "the career game reached the Space Center");
            yield return new WaitForSeconds(4f);
            Funding.Instance.SetFunds(5000000, TransactionReasons.Cheating);
            foreach (ProtoRDNode rd in AssetBase.RnDTechTree.GetTreeNodes())
            {
                ProtoTechNode t = rd.tech;
                t.state = RDTech.State.Available;
                ResearchAndDevelopment.Instance.SetTechState(t.techID, t);
            }

            // 2. S19: no kerbal and no planted flag carries the suite's module; flag parts on a ship and other parts do.
            List<AvailablePart> kerbals = PartLoader.LoadedPartsList.Where(a => a.name != null && a.name.StartsWith("kerbalEVA", StringComparison.Ordinal)).ToList();
            Note("kerbal parts: " + string.Join(", ", kerbals.Select(a => a.name + (a.partPrefab.FindModuleImplementing<PRSPart>() != null ? " (has PRSPart)" : "")).ToArray()));
            Check(kerbals.Count >= 2 && kerbals.All(a => a.partPrefab.FindModuleImplementing<PRSPart>() == null), "no kerbal part carries the suite's module (" + kerbals.Count + " kerbal parts)");
            AvailablePart flag = PartLoader.getPartInfoByName("flag"), flagPart = PartLoader.getPartInfoByName("flagPartSize1"), octo = PartLoader.getPartInfoByName("probeCoreOcto.v2");
            Check(flag != null && flag.partPrefab.FindModuleImplementing<PRSPart>() == null, "a planted flag doesn't carry it");
            Check(octo != null && octo.partPrefab.FindModuleImplementing<PRSPart>() != null && (flagPart == null || flagPart.partPrefab.FindModuleImplementing<PRSPart>() != null),
                  "a probe core and a flag part on a ship still do");

            // 3. S19: a bin saved before the fix, with a kerbal's and a flag's entries, loses them when it loads.
            PRSScenario sc = PRSScenario.Instance;
            var saved = new ConfigNode();
            sc.OnSave(saved);
            foreach (string[] e in new[] { new[] { "kerbalEVA", "9" }, new[] { "flag", "0" }, new[] { "probeCoreOcto.v2", "480" } })
            {
                ConfigNode b = saved.AddNode("BIN");
                b.AddValue("key", e[0] + "||" + e[1]);
                b.AddValue("count", 2);
                b.AddNode("PART").AddValue("part", e[0] + "_4290000001");
            }
            sc.OnLoad(saved);
            Note("bin after loading: " + string.Join(", ", sc.Bin.Select(k => k.Count + " × " + Hardware.PartName(k.Sample)).ToArray()));
            Check(!sc.Bin.Any(k => Hardware.IsKerbalOrFlag(Hardware.PartName(k.Sample))) && sc.Bin.Any(k => Hardware.PartName(k.Sample) == "probeCoreOcto.v2"),
                  "loading a bin with a kerbal's and a flag's entries drops them and keeps the probe cores");
            sc.Bin.RemoveAll(k => Hardware.PartName(k.Sample) == "probeCoreOcto.v2");

            // 4. The two ships. Message Test, top to bottom: its probe core; stage A (probe core, tank, chute: home whole);
            //    stage B (probe core, tank, Spark, no legs: a burn that tips over); stage C (tank, chute, no probe core: lost).
            //    Recover Test: a Mk1 pod, with a kerbal aboard.
            var bits = new List<SelfTestScan.Bit>
            {
                new SelfTestScan.Bit { Part = "probeCoreOcto.v2" },                                   // 0 the ship
                new SelfTestScan.Bit { Part = "Decoupler.1", Parent = 0, Decoupler = true },          // 1 A
                new SelfTestScan.Bit { Part = "probeCoreOcto.v2", Parent = 1 },                       // 2
                new SelfTestScan.Bit { Part = Tank, Parent = 2 },                                     // 3
                new SelfTestScan.Bit { Part = "parachuteRadial", Parent = 3, Radial = true, X = 0.7f }, // 4
                new SelfTestScan.Bit { Part = "Decoupler.1", Parent = 3, Decoupler = true },          // 5 B
                new SelfTestScan.Bit { Part = "probeCoreOcto.v2", Parent = 5 },                       // 6
                new SelfTestScan.Bit { Part = Tank, Parent = 6 },                                     // 7
                new SelfTestScan.Bit { Part = Spark, Parent = 7 },                                    // 8
                new SelfTestScan.Bit { Part = "Decoupler.1", Parent = 8, Decoupler = true },          // 9 C
                new SelfTestScan.Bit { Part = Tank, Parent = 9 },                                     // 10
                new SelfTestScan.Bit { Part = "parachuteRadial", Parent = 10, Radial = true, X = 0.7f }, // 11
                new SelfTestScan.Bit { Part = "launchClamp1", Parent = 7, Radial = true, X = 0.7f },    // 12 S56: two launch clamps
                new SelfTestScan.Bit { Part = "launchClamp1", Parent = 10, Radial = true, X = -0.7f },  // 13
            };
            var pod = new List<SelfTestScan.Bit> { new SelfTestScan.Bit { Part = "mk1pod.v2" } };
            foreach (SelfTestScan.Bit bit in bits.Concat(pod)) if (PartLoader.getPartInfoByName(bit.Part) == null) { Check(false, "part " + bit.Part + " is installed"); yield break; }
            string stagePath = WriteCraft(bits, StageShip), podPath = WriteCraft(pod, PodShip);

            GamePersistence.SaveGame("persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
            EditorDriver.StartupBehaviour = EditorDriver.StartupBehaviours.START_CLEAN;
            EditorDriver.StartEditor(EditorFacility.VAB);
            yield return WaitFor(() => HighLogic.LoadedScene == GameScenes.EDITOR && EditorLogic.fetch != null && EditorAddon.Instance != null, 90, "the VAB opened");
            yield return new WaitForSeconds(3f);
            yield return BuildInVab(stagePath, bits.Count, StageShip);
            yield return BuildInVab(podPath, pod.Count, PodShip);

            // 5. The stages: launched, spent (A's and C's tanks empty; B keeps its fuel for the burn), up to 20 km and falling.
            yield return ToSpaceCenter();
            yield return Launch(StageShip);
            Vessel v = FlightGlobals.ActiveVessel;
            CelestialBody home = v.mainBody;
            // S56: the launch clamps let go and stay standing on the pad.
            foreach (LaunchClamp lc in v.FindPartModulesImplementing<LaunchClamp>().ToList()) lc.Release();
            yield return new WaitForSeconds(2f);
            v = FlightGlobals.ActiveVessel;
            int clampVessels = FlightGlobals.Vessels.Count(x => x != null && x != v && x.parts.Count > 0 && x.parts.All(p => p.FindModuleImplementing<LaunchClamp>() != null));
            Check(clampVessels == 2 && v.parts.Count == bits.Count - 2, "the two launch clamps let go and stand on the pad on their own (" + clampVessels + ")");
            foreach (Part p in v.parts.Where(p => p.partInfo.name == Tank && !p.children.Any(c => c.partInfo.name == Spark)))
                foreach (PartResource r in p.Resources) if (r.resourceName == "LiquidFuel" || r.resourceName == "Oxidizer") r.amount = 0;
            foreach (Part p in v.parts) if (p.Rigidbody != null) p.Rigidbody.isKinematic = false;
            yield return new WaitForSeconds(1f);
            double ra = home.Radius + 20000, rp = 60000;
            FlightGlobals.fetch.SetShipOrbit(FlightGlobals.Bodies.IndexOf(home), (ra - rp) / (ra + rp), (ra + rp) / 2, 0, 0, Math.PI, 0, Planetarium.GetUniversalTime());
            yield return new WaitForSeconds(5f);
            v = FlightGlobals.ActiveVessel;
            Check(!v.LandedOrSplashed && v.altitude > 10000 && v.altitude < 40000, "the ship is flying high over Kerbin (" + Math.Round(v.altitude) + " m)");

            // Drop the stages, lowest first.
            Func<Part, int> depth = p => { int d = 0; for (Part q = p; q.parent != null; q = q.parent) d++; return d; };
            List<ModuleDecouple> decouplers = v.FindPartModulesImplementing<ModuleDecouple>().OrderByDescending(m => depth(m.part)).ToList();
            Check(decouplers.Count == 3, "the ship has its three stage decouplers (" + decouplers.Count + ")");
            StageReturns sr = StageReturns.Instance;
            int outcomesBefore = sr.Outcomes.Count, messagesBefore = RecoveryMessages.All.Count;
            foreach (ModuleDecouple m in decouplers) { m.Decouple(); yield return new WaitForSeconds(1f); }
            yield return new WaitForSeconds(1f);
            FlightGlobals.fetch.SetShipOrbit(FlightGlobals.Bodies.IndexOf(home), 0, home.Radius + 150000, 0, 0, 0, 0, Planetarium.GetUniversalTime());
            Note("moved the ship to orbit; waiting for KSP to delete the falling stages");
            float t0 = Time.realtimeSinceStartup;
            while (StageReturns.Instance != null && StageReturns.Instance.Outcomes.Count < outcomesBefore + 3 && Time.realtimeSinceStartup - t0 < 90) yield return null;
            yield return new WaitForSeconds(1f);
            foreach (string o in StageReturns.Instance.Outcomes.Skip(outcomesBefore)) Note("outcome: " + o);
            List<RecoveryMessages.Posted> stageMessages = RecoveryMessages.All.Skip(messagesBefore).ToList();
            foreach (RecoveryMessages.Posted p in stageMessages) Note("message (" + p.Kind + "): " + p.Title + " | " + p.Text.Replace("\n", " | "));
            Check(stageMessages.Count == 3, "each of the three stages left one message (" + stageMessages.Count + ")");
            RecoveryMessages.Posted whole = stageMessages.FirstOrDefault(p => p.Kind == RecoveryMessages.Kind.Whole);
            RecoveryMessages.Posted hard = stageMessages.FirstOrDefault(p => p.Kind == RecoveryMessages.Kind.Hard);
            RecoveryMessages.Posted lost = stageMessages.FirstOrDefault(p => p.Kind == RecoveryMessages.Kind.Lost);
            Check(whole != null && whole.Title.EndsWith(" came home") && whole.Text.Contains("on 1 chute") && whole.Text.Contains("Transport"),
                  "the stage home whole on its chute: green, \"" + whole?.Title + "\"");
            Check(hard != null && hard.Title.EndsWith(" came home hard") && hard.Text.Contains("with a landing burn, tipped over (0 landing legs)"),
                  "the stage that tipped over: yellow, \"" + hard?.Title + "\"");
            Check(lost != null && lost.Title.EndsWith(" was lost") && lost.Text.Contains(StageReturns.ShutReason),
                  "the stage whose chute couldn't open: red, \"" + lost?.Title + "\"");
            Check(stageMessages.Count > 0 && stageMessages.All(InMessagesApp), "all three are in KSP's Messages app, with those colours and icons");
            Check(stageMessages.Count(p => p.Text.Contains("parts bin") || p.Text.Contains("In the hangar as")) == 2, "the two that came home say where they went");

            // 6. S56: back at the Space Center, the clamps left on the pad are recovered into the parts bin, and nothing else is.
            uint stageShipId = FlightGlobals.ActiveVessel.persistentId;
            int clampsInBin = ClampsInBin(PRSScenario.Instance), messagesBeforeClamps = RecoveryMessages.All.Count;
            yield return ToSpaceCenter();
            Func<bool> clampsGone = () => !ShipConstruction.FindVesselsLandedAt(HighLogic.CurrentGame.flightState, "LaunchPad")
                .Any(pv => pv.protoPartSnapshots.All(ps => ps.partInfo?.partPrefab?.FindModuleImplementing<LaunchClamp>() != null));
            yield return WaitFor(clampsGone, 15, "the launch clamps were cleared off the pad");
            yield return new WaitForSeconds(1f);
            sc = PRSScenario.Instance;
            Note("launch clamps in the parts bin: " + clampsInBin + " → " + ClampsInBin(sc));
            Check(clampsGone() && ClampsInBin(sc) == clampsInBin + 2, "coming back to the Space Center recovered the two launch clamps into the parts bin, with no prompt");
            Check(HighLogic.CurrentGame.flightState.protoVessels.Any(pv => pv.persistentId == stageShipId) && RecoveryMessages.All.Count == messagesBeforeClamps,
                  "nothing else was touched: " + StageShip + " is still in orbit, and the clamps left no message");

            // 7. The Recover button: the pod, its kerbal out on EVA first.
            yield return Launch(PodShip);
            Vessel podShip = FlightGlobals.ActiveVessel;
            yield return WaitFor(() => podShip.srfSpeed < 0.05, 30, "the pod is standing still on the pad");
            Part podPart = podShip.parts[0];
            ProtoCrewMember kerbal = podPart.protoModuleCrew.FirstOrDefault();
            Check(kerbal != null, "a kerbal is aboard the pod (" + kerbal?.name + ")");
            if (kerbal == null) yield break;
            string kerbalName = kerbal.name;
            KerbalEVA eva = FlightEVA.fetch.spawnEVA(kerbal, podPart, podPart.airlock, true);
            yield return WaitFor(() => FlightGlobals.ActiveVessel != null && FlightGlobals.ActiveVessel.isEVA, 15, kerbalName + " went out on EVA");
            yield return new WaitForSeconds(5f);
            Vessel kv = FlightGlobals.ActiveVessel;
            uint kerbalId = kv.persistentId;
            Note(kerbalName + " on EVA: " + kv.situation + ", parts " + string.Join(", ", kv.parts.Select(p => p.partInfo.name + (PRSPart.Of(p) != null ? " (PRSPart)" : "")).ToArray()));
            Check(kv.isEVA && PRSPart.Of(kv.rootPart) == null && !PRSPart.HardwareIn(kv) && !RecoverGate.ShouldAsk(kv), kerbalName + " on EVA isn't hardware: no module, and no Recover prompt for them");
            FlightGlobals.ForceSetActiveVessel(podShip);
            yield return WaitFor(() => FlightGlobals.ActiveVessel == podShip, 15, "back on the pod");
            yield return new WaitForSeconds(3f);

            // A kerbal holding the pod's ladder: KSP won't recover anything, and says so in its own dialog. The suite's
            // prompt stays out of it (the 2026-12-01 run asked, then KSP refused behind it).
            Note(kerbalName + " on the ladder: " + eva.OnALadder + ", KSP: " + FlightGlobals.ClearToSave());
            if (eva.OnALadder)
            {
                PressRecover();
                yield return new WaitForSeconds(1f);
                Check(RecoverPrompt.Current == null && HighLogic.LoadedSceneIsFlight, "with " + kerbalName + " on the ladder, no Recover prompt: KSP's own dialog says it can't");
                RecoverPrompt.Current?.TestChoose(null);
                PopupDialog.DismissPopup("LeaveToSpaceCenter");
                eva.fsm.RunEvent(eva.On_ladderLetGo);
                yield return new WaitForSeconds(3f);
                if (eva.OnALadder)
                {
                    // Not let go from the pod's side: do it as the kerbal.
                    Note(kerbalName + " still on the ladder: letting go as " + kerbalName);
                    FlightGlobals.ForceSetActiveVessel(kv);
                    yield return WaitFor(() => FlightGlobals.ActiveVessel == kv, 15, "on " + kerbalName);
                    yield return new WaitForSeconds(2f);
                    eva.fsm.RunEvent(eva.On_ladderLetGo);
                    yield return new WaitForSeconds(5f);
                    FlightGlobals.ForceSetActiveVessel(podShip);
                    yield return WaitFor(() => FlightGlobals.ActiveVessel == podShip, 15, "back on the pod");
                    yield return new WaitForSeconds(3f);
                }
            }
            yield return WaitFor(() => !eva.OnALadder && FlightGlobals.ClearToSave() == ClearToSaveStatus.CLEAR, 30, kerbalName + " let go of the ladder");
            yield return new WaitForSeconds(2f);

            int messagesBeforePod = RecoveryMessages.All.Count;
            PressRecover();
            yield return new WaitForSeconds(1f);
            Check(RecoverPrompt.Current != null, "the pod (hardware) gets the Recover prompt");
            RecoverPrompt.Current?.TestChoose(RecoverChoice.Hangar);
            yield return WaitFor(() => HighLogic.LoadedScene == GameScenes.SPACECENTER && PRSScenario.Instance != null && Funding.Instance != null, 120, "recovery returned to the Space Center");
            yield return new WaitForSeconds(4f);
            List<RecoveryMessages.Posted> podMessages = RecoveryMessages.All.Skip(messagesBeforePod).ToList();
            foreach (RecoveryMessages.Posted p in podMessages) Note("message (" + p.Kind + "): " + p.Title + " | " + p.Text.Replace("\n", " | "));
            RecoveryMessages.Posted rec = podMessages.FirstOrDefault();
            Check(podMessages.Count == 1 && rec.Kind == RecoveryMessages.Kind.Whole && rec.Title == PodShip + " #1 recovered" && rec.Text.Contains("Recovered at KSC.")
                  && rec.Text.Contains("Kept the hardware: transport free, and KSP's refund of ") && rec.Text.Contains("In the hangar as " + PodShip + " #1: now 1 flight"),
                  "the Recover button left one message saying what KSP's dialog doesn't: \"" + rec?.Title + "\"");
            Check(rec != null && InMessagesApp(rec), "it's in KSP's Messages app, green with a tick");

            // 8. S19: the kerbal left on the pad (S56 left him there: he isn't clamps), recovered with the Recover button:
            // plain KSP recovery.
            sc = PRSScenario.Instance;
            int binBefore = BinCount(sc), hangarBefore = sc.Hangar.Count, messagesBeforeKerbal = RecoveryMessages.All.Count;
            GamePersistence.SaveGame("persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
            int idx = HighLogic.CurrentGame.flightState.protoVessels.FindIndex(p => p.persistentId == kerbalId);
            Check(idx >= 0, kerbalName + " is still on the pad, in the save");
            if (idx < 0) yield break;
            FlightDriver.StartAndFocusVessel("persistent", idx);
            yield return new WaitForSeconds(2f);
            yield return WaitFor(() => HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null && FlightGlobals.ActiveVessel.persistentId == kerbalId && FlightGlobals.ActiveVessel.loaded && !FlightGlobals.ActiveVessel.packed, 120, "flying " + kerbalName + " again");
            yield return new WaitForSeconds(3f);
            PressRecover();
            yield return new WaitForSeconds(1f);
            Check(RecoverPrompt.Current == null, "no Recover prompt for " + kerbalName);
            RecoverPrompt.Current?.TestChoose(null);
            yield return WaitFor(() => HighLogic.LoadedScene == GameScenes.SPACECENTER && PRSScenario.Instance != null, 120, kerbalName + "'s recovery returned to the Space Center");
            yield return new WaitForSeconds(4f);
            sc = PRSScenario.Instance;
            ProtoCrewMember back = HighLogic.CurrentGame.CrewRoster[kerbalName];
            Check(back != null && back.rosterStatus == ProtoCrewMember.RosterStatus.Available, kerbalName + " is home (" + back?.rosterStatus + ")");
            Check(BinCount(sc) == binBefore && sc.Hangar.Count == hangarBefore && RecoveryMessages.All.Count == messagesBeforeKerbal,
                  "nothing went to the parts bin or the hangar, and no message (bin " + binBefore + " → " + BinCount(sc) + ", hangar " + hangarBefore + " → " + sc.Hangar.Count + ")");
            Check(!HighLogic.CurrentGame.flightState.protoVessels.Any(p => p.persistentId == kerbalId), kerbalName + " is no longer out on the pad");

            // 9. Screenshots: KSP's Messages app with the messages, then the tipped-over stage's message open.
            yield return new WaitForSeconds(2f);
            MessageSystem ms = MessageSystem.Instance;
            try { ms?.appLauncherButton?.SetTrue(true); } catch (Exception ex) { Note("couldn't open the Messages app: " + ex.Message); }
            yield return new WaitForSeconds(2f);
            Shot("s53_messages");
            yield return new WaitForSeconds(1f);
            try
            {
                MessageSystem.Message m = ms?.FindMessages(x => hard != null && x.messageTitle == hard.Title).FirstOrDefault();
                FieldInfo button = typeof(MessageSystem.Message).GetField("button", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                MethodInfo show = typeof(MessageSystem).GetMethod("ShowMessage", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new[] { typeof(MessageSystemButton) }, null);
                if (m != null && button != null && show != null && button.GetValue(m) != null) show.Invoke(ms, new[] { button.GetValue(m) });
            }
            catch (Exception ex) { Note("couldn't open the message: " + ex.Message); }
            yield return new WaitForSeconds(2f);
            Shot("s53_message_open");
            yield return new WaitForSeconds(1f);
        }
    }
}
