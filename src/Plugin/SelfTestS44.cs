using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using PhilsReusabilitySuite.Core;
using UnityEngine;

namespace PhilsReusabilitySuite
{
    /// <summary>
    /// S44 and S45, in game (test harness only).
    /// S44 (Phil, 2026-11-29: "chutes need a probecore"): a stage comes home on its parachutes only if a probe core or a
    /// kerbal is aboard to open them. A probe ship drops two chute stages, one with a probe core and one without. The VAB's
    /// landing check, the forecast as they drop and the landing itself all say the one without is lost, and why.
    /// S45 ("big ships the window gets huge"): the Build panel keeps one size. Its parts list and landing check have fixed
    /// heights, so this small ship and a big stock one (Dynawing, 126 parts) give the same panel; a screenshot of each.
    /// </summary>
    class SelfTestS44 : MonoBehaviour
    {
        public const string SaveName = "zz_PRSSelfTestS44";
        const string ShipName = "Chute Test";
        const string BigCraft = "Ships/VAB/Dynawing.craft";
        static bool running;
        int pass, fail;

        public static void Begin()
        {
            if (running) return;
            running = true;
            var go = new GameObject("PRSSelfTestS44");
            DontDestroyOnLoad(go);
            go.AddComponent<SelfTestS44>();
        }

        void Check(bool ok, string what)
        {
            if (ok) { pass++; Debug.Log("[PRS-TEST] PASS " + what); }
            else { fail++; Debug.LogError("[PRS-TEST] FAIL " + what); }
        }

        static void Note(string s) { Debug.Log("[PRS-TEST] " + s); }
        static string F(double v) => v.ToString("0.#", CultureInfo.InvariantCulture);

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

        IEnumerator LoadInVab(string path, int parts, string what)
        {
            GamePersistence.SaveGame("persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
            EditorDriver.StartupBehaviour = EditorDriver.StartupBehaviours.START_CLEAN;
            EditorDriver.StartEditor(EditorFacility.VAB);
            yield return WaitFor(() => HighLogic.LoadedScene == GameScenes.EDITOR && EditorLogic.fetch != null && EditorAddon.Instance != null, 90, "the VAB opened " + what);
            yield return new WaitForSeconds(3f);
            EditorLogic.LoadShipFromFile(path);
            yield return WaitFor(() => EditorLogic.fetch.ship != null && EditorLogic.fetch.ship.parts.Count == parts, 30, what + " loaded (" + parts + " parts)");
            yield return new WaitForSeconds(2f);
        }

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

            // What counts as a probe core: a part that commands the ship with nobody aboard.
            AvailablePart octo = PartLoader.getPartInfoByName("probeCoreOcto.v2"), pod = PartLoader.getPartInfoByName("mk1pod.v2");
            Check(octo != null && pod != null && StageReturns.IsProbeCore(octo.partPrefab) && !StageReturns.IsProbeCore(pod.partPrefab),
                  "a probe core counts, a crew pod (which needs a kerbal) doesn't");
            AvailablePart eru = PartLoader.LoadedPartsList.FirstOrDefault(a => a.title != null && a.title.Contains("Experiment Return Unit"));
            if (eru != null) Check(StageReturns.IsProbeCore(eru.partPrefab), "ReStock+'s Experiment Return Unit counts as a probe core");
            else Note("no Experiment Return Unit on this install (ReStock+ isn't here)");

            // 2. Top to bottom: the ship's probe core; a decoupler, then stage A with a probe core, a tank and a radial
            // chute; a decoupler, then stage B with only a tank and a radial chute.
            var bits = new List<SelfTestScan.Bit>
            {
                new SelfTestScan.Bit { Part = "probeCoreOcto.v2" },                                         // 0 the ship
                new SelfTestScan.Bit { Part = "Decoupler.1", Parent = 0, Decoupler = true },                // 1
                new SelfTestScan.Bit { Part = "probeCoreOcto.v2", Parent = 1 },                             // 2 stage A's probe core
                new SelfTestScan.Bit { Part = "fuelTankSmallFlat", Parent = 2 },                            // 3
                new SelfTestScan.Bit { Part = "parachuteRadial", Parent = 3, Radial = true, X = 0.7f },     // 4
                new SelfTestScan.Bit { Part = "Decoupler.1", Parent = 3, Decoupler = true },                // 5
                new SelfTestScan.Bit { Part = "fuelTankSmallFlat", Parent = 5 },                            // 6 stage B: no probe core
                new SelfTestScan.Bit { Part = "parachuteRadial", Parent = 6, Radial = true, X = 0.7f },     // 7
            };
            foreach (SelfTestScan.Bit b in bits) if (PartLoader.getPartInfoByName(b.Part) == null) { Check(false, "part " + b.Part + " is installed"); yield break; }
            ConfigNode file = SelfTestScan.ShipCraft(bits, ShipName);
            string dir = Path.Combine(KSPUtil.ApplicationRootPath, "saves", SaveName, "Ships", "VAB");
            Directory.CreateDirectory(dir);
            string path = Path.Combine(dir, ShipName + ".craft");
            file.Save(path);

            // 3. The VAB's landing check.
            yield return LoadInVab(path, bits.Count, "the chute test ship");
            EditorAddon.Instance.OpenBuildPanel();
            BuildPanel panel = EditorAddon.Instance.Panel;
            yield return new WaitForSeconds(1f);
            List<StageReturns.EditorPiece> pieces = panel.Landings ?? new List<StageReturns.EditorPiece>();
            foreach (StageReturns.EditorPiece p in pieces) Note("landing check: " + p.Label + " (" + p.Parts + " parts): " + StageReturns.LandingLine(p, out _));
            StageReturns.EditorPiece withProbe = pieces.FirstOrDefault(p => p.Names.Contains("probeCoreOcto.v2"));
            StageReturns.EditorPiece without = pieces.FirstOrDefault(p => !p.Names.Contains("probeCoreOcto.v2"));
            Check(pieces.Count == 2 && withProbe != null && without != null, "the landing check has the two stages (" + pieces.Count + ")");
            if (withProbe == null || without == null) yield break;
            string lineA = StageReturns.LandingLine(withProbe, out int toneA), lineB = StageReturns.LandingLine(without, out int toneB);
            Check(!withProbe.ChutesShut && withProbe.Chutes == 1 && withProbe.Speed <= Landing.SafeSpeed && toneA == 1, "the stage with a probe core comes home on its chute: " + lineA);
            Check(without.ChutesShut && without.Chutes == 1 && without.Speed > Landing.LostSpeed && toneB == -1 && lineB.StartsWith("lost") && lineB.Contains(StageReturns.ShutReason),
                  "the stage without one is lost, and says why: " + lineB);
            float smallWindow = panel.WindowHeight, smallList = panel.ListHeight();
            Shot("s44_build_panel");
            yield return new WaitForSeconds(1f);

            // 4. Build it and launch it from the hangar.
            Check(panel.Confirm(), "building it " + panel.Error);
            PRSScenario sc = PRSScenario.Instance;
            BuildJob job = sc.Jobs.LastOrDefault();
            if (job != null) sc.Outsource(job, out _);
            HangarShip h = sc.Hangar.FirstOrDefault(x => x.Name == ShipName && x.Ready);
            Check(h != null, "it's ready in the hangar (" + h?.DisplayName + ")");
            if (h == null) yield break;
            string shipId = h.Id;
            GamePersistence.SaveGame("persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
            HighLogic.LoadScene(GameScenes.SPACECENTER);
            yield return WaitFor(() => HighLogic.LoadedScene == GameScenes.SPACECENTER && PRSScenario.Instance != null, 90, "the Space Center opened");
            yield return new WaitForSeconds(3f);
            sc = PRSScenario.Instance;
            h = sc.HangarOf(shipId);
            Check(h != null && sc.LaunchReady(h, out string lerr), "launching it from the hangar");
            yield return WaitFor(() => HighLogic.LoadedSceneIsFlight && FlightGlobals.ActiveVessel != null && FlightGlobals.ActiveVessel.loaded && !FlightGlobals.ActiveVessel.packed && StageReturns.Instance != null, 120, "it reached the pad");
            yield return new WaitForSeconds(5f);

            // 5. Spent (tanks empty), up to 20 km and falling, as the Kerbal X stage test does.
            Vessel v = FlightGlobals.ActiveVessel;
            CelestialBody home = v.mainBody;
            foreach (Part p in v.parts) foreach (PartResource r in p.Resources) if (r.resourceName == "LiquidFuel" || r.resourceName == "Oxidizer") r.amount = 0;
            foreach (Part p in v.parts) if (p.Rigidbody != null) p.Rigidbody.isKinematic = false;
            yield return new WaitForSeconds(1f);
            double ra = home.Radius + 20000, rp = 60000;
            FlightGlobals.fetch.SetShipOrbit(FlightGlobals.Bodies.IndexOf(home), (ra - rp) / (ra + rp), (ra + rp) / 2, 0, 0, Math.PI, 0, Planetarium.GetUniversalTime());
            yield return new WaitForSeconds(5f);
            v = FlightGlobals.ActiveVessel;
            Check(!v.LandedOrSplashed && v.altitude > 10000 && v.altitude < 40000, "the ship is flying high over Kerbin (" + Math.Round(v.altitude) + " m)");

            // 6. Drop stage B, then stage A: each is told at once whether it will come home.
            StageReturns sr = StageReturns.Instance;
            int forecastsBefore = sr.Forecasts.Count, outcomesBefore = sr.Outcomes.Count;
            List<ModuleDecouple> decouplers = v.FindPartModulesImplementing<ModuleDecouple>().ToList();
            ModuleDecouple lower = decouplers.FirstOrDefault(d => d.part.parent != null && d.part.parent.partInfo.name == "fuelTankSmallFlat");
            ModuleDecouple upper = decouplers.FirstOrDefault(d => d != lower);
            Check(lower != null && upper != null, "both decouplers are on the ship");
            if (lower == null || upper == null) yield break;
            lower.Decouple();
            yield return new WaitForSeconds(1f);
            upper.Decouple();
            yield return new WaitForSeconds(2f);
            List<string> forecasts = sr.Forecasts.Skip(forecastsBefore).ToList();
            foreach (string f in forecasts) Note("forecast: " + f);
            Check(forecasts.Any(f => f.Contains("will come home") && f.Contains("on 1 chute")), "the stage with a probe core was told it will come home on its chute");
            Check(forecasts.Any(f => f.Contains("won't survive") && f.Contains(StageReturns.ShutReason)), "the stage without one was told it won't survive, and why");

            // 7. The ship goes to orbit, so KSP deletes the stages falling out of range and the suite decides their landings.
            FlightGlobals.fetch.SetShipOrbit(FlightGlobals.Bodies.IndexOf(home), 0, home.Radius + 150000, 0, 0, 0, 0, Planetarium.GetUniversalTime());
            Note("moved the ship to orbit; waiting for KSP to delete the falling stages");
            float t0 = Time.realtimeSinceStartup;
            while (StageReturns.Instance != null && StageReturns.Instance.Outcomes.Count < outcomesBefore + 2 && Time.realtimeSinceStartup - t0 < 90) yield return null;
            List<string> outcomes = StageReturns.Instance != null ? StageReturns.Instance.Outcomes.Skip(outcomesBefore).ToList() : new List<string>();
            foreach (string o in outcomes) Note("outcome: " + o);
            Check(outcomes.Count == 2, "both falling stages were handled (" + outcomes.Count + ")");
            Check(outcomes.Any(o => !o.Contains("was lost") && o.Contains("on 1 chute")), "the stage with a probe core came down on its chute");
            Check(outcomes.Any(o => o.Contains("was lost") && o.Contains(StageReturns.ShutReason)), "the stage without one was lost, and the message says why");

            // 8. S45: a big stock ship's Build panel is the same size as the small ship's.
            string big = Path.Combine(KSPUtil.ApplicationRootPath, BigCraft);
            ConfigNode bigNode = File.Exists(big) ? ConfigNode.Load(big) : null;
            int bigParts = bigNode != null ? bigNode.GetNodes("PART").Length : 0;
            Check(bigParts > 100, "the big stock ship is here (" + bigParts + " parts)");
            if (bigParts == 0) yield break;
            yield return LoadInVab(big, bigParts, "the big ship");
            EditorAddon.Instance.OpenBuildPanel();
            panel = EditorAddon.Instance.Panel;
            yield return new WaitForSeconds(1.5f);
            Shot("s45_build_panel_big");
            yield return new WaitForSeconds(1f);
            int lines = panel.Quote != null ? panel.Quote.Lines.Sum(l => BuildPanel.Items(l).Count + 1) : 0;
            Note("S45: small ship panel " + F(smallWindow) + " px (list " + F(smallList) + "), big ship panel " + F(panel.WindowHeight) + " px (list " + F(panel.ListHeight())
                 + ", " + lines + " list rows, " + panel.Landings.Count + " landing pieces), screen " + Screen.width + " × " + Screen.height);
            Check(Math.Abs(panel.ListHeight() - smallList) < 0.5 && panel.Landings.Count > 0, "the big ship's parts list is the same height as the small ship's (" + F(panel.ListHeight()) + ")");
            Check(Math.Abs(panel.WindowHeight - smallWindow) <= 4, "the Build panel keeps one size: " + F(panel.WindowHeight) + " px for " + bigParts + " parts, " + F(smallWindow) + " px for " + bits.Count);
            Check(panel.WindowHeight <= Screen.height * 0.8f, "it fits well inside the screen (" + F(panel.WindowHeight) + " of " + Screen.height + " px)");
            panel.Showing = false;
        }
    }
}
