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
    /// S51 and S52, in game (test harness only).
    /// S51 (Phil, 2026-11-30: "I still don't really see anything when building about powered landing"): the VAB's landing
    /// check says what flight does. A burn line says how much of its propellant a stage must keep; a stage with the engines
    /// for a burn but nothing to steer it says what it lacks; a chute stage landing at 6-12 m/s shows its burn; and a
    /// stage's strength is judged on sea-level thrust, so a Terrier stage that its vacuum thrust would hold up is too weak.
    /// S52 ("hit em both - just count legs"): a landing burn needs 3 landing legs, or it tips over and comes home hard.
    /// One test ship with five stages for the VAB's lines (two screenshots), then a ship dropping two burn stages, one
    /// with 3 legs and one with none, that land in flight.
    /// </summary>
    class SelfTestS51 : MonoBehaviour
    {
        public const string SaveName = "zz_PRSSelfTestS51";
        const string CheckShip = "Landing Check", FlightShip = "Leg Test";
        const string Spark = "liquidEngineMini.v2", Leg = "landingLeg1";
        static bool running;
        int pass, fail;

        public static void Begin()
        {
            if (running) return;
            running = true;
            var go = new GameObject("PRSSelfTestS51");
            DontDestroyOnLoad(go);
            go.AddComponent<SelfTestS51>();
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

        IEnumerator LoadCraft(string path, int parts, string what)
        {
            EditorLogic.LoadShipFromFile(path);
            yield return WaitFor(() => EditorLogic.fetch.ship != null && EditorLogic.fetch.ship.parts.Count == parts, 30, what + " loaded (" + parts + " parts)");
            yield return new WaitForSeconds(2f);
        }

        /// <summary>A burn stage: a decoupler, then a probe core, a tank and an engine, with legs on the tank if asked.</summary>
        static void Stage(List<SelfTestScan.Bit> bits, int under, string engine, int legs, bool probe = true, string tank = "fuelTankSmallFlat", int tanks = 1, bool chute = false)
        {
            bits.Add(new SelfTestScan.Bit { Part = "Decoupler.1", Parent = under, Decoupler = true });
            if (probe) bits.Add(new SelfTestScan.Bit { Part = "probeCoreOcto.v2", Parent = bits.Count - 1 });
            int top = -1;
            for (int i = 0; i < tanks; i++)
            {
                bits.Add(new SelfTestScan.Bit { Part = tank, Parent = bits.Count - 1 });
                if (top < 0) top = bits.Count - 1;
            }
            int engineAt = bits.Count;
            bits.Add(new SelfTestScan.Bit { Part = engine, Parent = engineAt - 1 });
            float[] x = { 0.7f, -0.7f, 0.7f };
            for (int i = 0; i < legs; i++) bits.Add(new SelfTestScan.Bit { Part = Leg, Parent = top, Radial = true, X = x[i % 3] });
            if (chute) bits.Add(new SelfTestScan.Bit { Part = "parachuteRadial", Parent = top, Radial = true, X = -0.7f });
        }

        static int LastEngine(List<SelfTestScan.Bit> bits) => bits.FindLastIndex(b => b.Part.Contains("ngine"));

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

            // What counts as a landing leg: stock legs and landing gear, not rover wheels.
            Func<string, bool> leg = n => StageReturns.IsLandingLeg(PartLoader.getPartInfoByName(n)?.partPrefab);
            Check(leg(Leg) && leg("miniLandingLeg") && leg("landingLeg1-2") && leg("SmallGearBay") && !leg("roverWheel2") && !leg("probeCoreOcto.v2"),
                  "stock legs (LT-1, LT-05, LT-2) and landing gear count as landing legs; a rover wheel and a probe core don't");

            // 2. The VAB check ship, top to bottom: the ship's probe core, then
            //    A: probe core, tank, Spark, 3 legs (lands with a burn);  B: the same with no legs (tips over);
            //    C: tank and Spark, no probe core (lost, says what it lacks);  D: probe core, tank, chute, Reliant, 3 legs
            //    (6-12 m/s on its chute: lands with a burn);  E: probe core, two FL-T800s, Terrier (too weak at sea level).
            var bits = new List<SelfTestScan.Bit> { new SelfTestScan.Bit { Part = "probeCoreOcto.v2" } };
            Stage(bits, 0, Spark, 3);
            Stage(bits, LastEngine(bits), Spark, 0);
            int flightParts2 = bits.Count;
            Stage(bits, LastEngine(bits), Spark, 0, probe: false);
            Stage(bits, LastEngine(bits), "liquidEngine.v2", 3, chute: true);
            Stage(bits, LastEngine(bits), "liquidEngine3.v2", 0, tank: "fuelTank.long", tanks: 2);
            foreach (SelfTestScan.Bit bit in bits) if (PartLoader.getPartInfoByName(bit.Part) == null) { Check(false, "part " + bit.Part + " is installed"); yield break; }
            string checkPath = WriteCraft(bits, CheckShip);
            var flightBits = bits.Take(flightParts2).ToList();
            string flightPath = WriteCraft(flightBits, FlightShip);

            GamePersistence.SaveGame("persistent", HighLogic.SaveFolder, SaveMode.OVERWRITE);
            EditorDriver.StartupBehaviour = EditorDriver.StartupBehaviours.START_CLEAN;
            EditorDriver.StartEditor(EditorFacility.VAB);
            yield return WaitFor(() => HighLogic.LoadedScene == GameScenes.EDITOR && EditorLogic.fetch != null && EditorAddon.Instance != null, 90, "the VAB opened");
            yield return new WaitForSeconds(3f);
            yield return LoadCraft(checkPath, bits.Count, "the landing check ship");

            // 3. The VAB's landing check, piece by piece.
            EditorAddon.Instance.OpenBuildPanel();
            BuildPanel panel = EditorAddon.Instance.Panel;
            yield return new WaitForSeconds(1f);
            List<StageReturns.EditorPiece> pieces = panel.Landings ?? new List<StageReturns.EditorPiece>();
            foreach (StageReturns.EditorPiece p in pieces)
                Note("landing check: " + p.Label + " (" + p.Parts + " parts, " + p.Legs + " legs): " + StageReturns.LandingLine(p, out int t) + " [tone " + t + "]");
            Check(pieces.Count == 5, "the landing check has the five stages (" + pieces.Count + ")");
            Func<StageReturns.EditorPiece, int> sparks = p => p.Names.Count(n => n == Spark);
            StageReturns.EditorPiece a = pieces.FirstOrDefault(p => sparks(p) == 1 && p.Legs == 3);
            StageReturns.EditorPiece b = pieces.FirstOrDefault(p => sparks(p) == 1 && p.Legs == 0 && p.Names.Contains("probeCoreOcto.v2"));
            StageReturns.EditorPiece c = pieces.FirstOrDefault(p => sparks(p) == 1 && !p.Names.Contains("probeCoreOcto.v2"));
            StageReturns.EditorPiece d = pieces.FirstOrDefault(p => p.Names.Contains("liquidEngine.v2"));
            StageReturns.EditorPiece e = pieces.FirstOrDefault(p => p.Names.Contains("liquidEngine3.v2"));
            Check(a != null && b != null && c != null && d != null && e != null, "each of the five stages is there");
            if (a == null || b == null || c == null || d == null || e == null) yield break;

            string la = StageReturns.LandingLine(a, out int ta);
            Check(a.CanBurn && a.EnginesCouldLand && ta == 0 && la.StartsWith("lands with a burn if it keeps ") && la.Contains(" t of its ")
                  && la.Contains(" t propellant (") && la.Contains("%)") && !la.Contains("tips over") && la.Contains("m/s without a burn")
                  && a.PropellantHeld > a.BurnPropellant && a.BurnPropellant > 0,
                  "a probe-core stage with 3 legs lands with a burn, and says how much of its propellant to keep: " + la);
            double share = a.PropellantHeld > 0 ? 100 * a.BurnPropellant / a.PropellantHeld : -1;
            Check(la.Contains("(" + Math.Round(share) + "%)"), "the share is what it keeps of what it holds (" + Math.Round(share) + "%)");

            string lb = StageReturns.LandingLine(b, out int tb);
            Check(b.CanBurn && b.EnginesCouldLand && tb == 0 && lb.StartsWith("lands with a burn") && lb.Contains(", but tips over: 0 landing legs (needs 3)"),
                  "the same stage with no legs still lands with a burn, but tips over: " + lb);

            string lc = StageReturns.LandingLine(c, out int tc);
            Check(!c.Controlled && !c.CanBurn && c.EnginesCouldLand && tc == -1 && lc.StartsWith("lost: ") && lc.Contains("with no chutes; with a probe core or pilot it could land with a burn, keeping ")
                  && lc.Contains(" t propellant ("),
                  "a stage with the engines for a burn but no probe core or pilot is lost, and says what it lacks: " + lc);

            string ld = StageReturns.LandingLine(d, out int td);
            Check(d.Chutes == 1 && !d.ChutesShut && d.Speed > Landing.SafeSpeed && d.Speed <= Landing.LostSpeed,
                  "the chute stage falls at " + d.Speed.ToString("0.0") + " m/s on its chute, between 6 and 12");
            Check(d.CanBurn && d.EnginesCouldLand && td == 0 && ld.StartsWith("lands with a burn") && ld.Contains("m/s on its chutes alone") && !ld.Contains("comes home hard") && !ld.Contains("tips over"),
                  "at 6-12 m/s on its chutes it shows the burn flight makes, not \"comes home hard\": " + ld);

            string le = StageReturns.LandingLine(e, out int te);
            double emptyE = e.Names.Sum(n => PartLoader.getPartInfoByName(n)?.partPrefab.mass ?? 0);
            ModuleEngines terrier = PartLoader.getPartInfoByName("liquidEngine3.v2").partPrefab.FindModuleImplementing<ModuleEngines>();
            double seaLevel = Landing.SeaLevelThrust(terrier.maxThrust, terrier.atmosphereCurve.Evaluate(0), terrier.atmosphereCurve.Evaluate(1));
            Note("Terrier stage: " + emptyE.ToString("0.00") + " t empty, weighs " + (emptyE * 9.81).ToString("0.0") + " kN; Terrier " + terrier.maxThrust.ToString("0") + " kN in vacuum, "
                 + seaLevel.ToString("0.0") + " kN at sea level");
            Check(terrier.maxThrust > emptyE * 9.81 && seaLevel < emptyE * 9.81, "the Terrier stage is light enough for its vacuum thrust but too heavy for its sea-level thrust");
            Check(e.CanBurn && e.TooWeakToBurn && te == -1 && le.StartsWith("lost: ") && le.Contains("its engines are too weak for a landing burn"),
                  "so it's told its engines are too weak, judged at sea level: " + le);

            // Screenshots of the panel's landing lines: the top, then scrolled to the bottom.
            Shot("s51_landing_check_top");
            yield return new WaitForSeconds(1f);
            panel.landingScroll = new Vector2(0, 100000);
            yield return new WaitForSeconds(1f);
            Shot("s51_landing_check_bottom");
            yield return new WaitForSeconds(1f);
            panel.Showing = false;

            // 4. The flight ship: the first two stages (A with 3 legs, B with none), tanks full. Build it and launch it.
            yield return LoadCraft(flightPath, flightBits.Count, "the leg test ship");
            EditorAddon.Instance.OpenBuildPanel();
            panel = EditorAddon.Instance.Panel;
            yield return new WaitForSeconds(1f);
            foreach (StageReturns.EditorPiece p in panel.Landings) Note("leg test ship's landing check: " + StageReturns.LandingLine(p, out _));
            Check(panel.Confirm(), "building it " + panel.Error);
            PRSScenario sc = PRSScenario.Instance;
            BuildJob job = sc.Jobs.LastOrDefault();
            if (job != null) sc.Outsource(job, out _);
            HangarShip h = sc.Hangar.FirstOrDefault(x => x.Name == FlightShip && x.Ready);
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

            // 5. Up to 20 km and falling, as the other stage tests do. Tanks stay full: the burns need them.
            Vessel v = FlightGlobals.ActiveVessel;
            CelestialBody home = v.mainBody;
            Check(v.parts.Count == flightBits.Count, "the ship has its " + flightBits.Count + " parts (" + v.parts.Count + ")");
            foreach (Part p in v.parts) if (p.Rigidbody != null) p.Rigidbody.isKinematic = false;
            yield return new WaitForSeconds(1f);
            double ra = home.Radius + 20000, rp = 60000;
            FlightGlobals.fetch.SetShipOrbit(FlightGlobals.Bodies.IndexOf(home), (ra - rp) / (ra + rp), (ra + rp) / 2, 0, 0, Math.PI, 0, Planetarium.GetUniversalTime());
            yield return new WaitForSeconds(5f);
            v = FlightGlobals.ActiveVessel;
            Check(!v.LandedOrSplashed && v.altitude > 10000 && v.altitude < 40000, "the ship is flying high over Kerbin (" + Math.Round(v.altitude) + " m)");

            // 6. Drop stage B, then stage A: each is told at once how it will come home.
            StageReturns sr = StageReturns.Instance;
            int forecastsBefore = sr.Forecasts.Count, outcomesBefore = sr.Outcomes.Count;
            List<ModuleDecouple> decouplers = v.FindPartModulesImplementing<ModuleDecouple>().ToList();
            ModuleDecouple lower = decouplers.FirstOrDefault(m => m.part.parent != null && m.part.parent.partInfo.name == Spark);
            ModuleDecouple upper = decouplers.FirstOrDefault(m => m != lower);
            Check(lower != null && upper != null, "both decouplers are on the ship");
            if (lower == null || upper == null) yield break;
            lower.Decouple();
            yield return new WaitForSeconds(1f);
            upper.Decouple();
            yield return new WaitForSeconds(2f);
            List<string> forecasts = sr.Forecasts.Skip(forecastsBefore).ToList();
            foreach (string f in forecasts) Note("forecast: " + f);
            Check(forecasts.Any(f => f.Contains("will come home with a landing burn.")), "the stage with 3 legs was told it will come home with a landing burn");
            Check(forecasts.Any(f => f.Contains("will come home hard with a landing burn: it tips over, 0 landing legs (needs 3).")), "the stage with no legs was told it will tip over, and why");

            // 7. The ship goes to orbit, so KSP deletes the stages falling out of range and the suite lands them.
            FlightGlobals.fetch.SetShipOrbit(FlightGlobals.Bodies.IndexOf(home), 0, home.Radius + 150000, 0, 0, 0, 0, Planetarium.GetUniversalTime());
            Note("moved the ship to orbit; waiting for KSP to delete the falling stages");
            float t0 = Time.realtimeSinceStartup;
            while (StageReturns.Instance != null && StageReturns.Instance.Outcomes.Count < outcomesBefore + 2 && Time.realtimeSinceStartup - t0 < 90) yield return null;
            List<string> outcomes = StageReturns.Instance != null ? StageReturns.Instance.Outcomes.Skip(outcomesBefore).ToList() : new List<string>();
            foreach (string o in outcomes) Note("outcome: " + o);
            Check(outcomes.Count == 2, "both falling stages were handled (" + outcomes.Count + ")");
            Check(outcomes.Any(o => o.Contains("2.0 m/s with a landing burn") && !o.Contains("tipped") && !o.Contains("came home hard") && !o.Contains(" Lost ") && !o.Contains("was lost")),
                  "the stage with 3 legs landed upright with a burn, whole");
            Check(outcomes.Any(o => o.Contains("2.0 m/s with a landing burn, tipped over (0 landing legs)") && !o.Contains("was lost")),
                  "the stage with no legs landed with a burn but tipped over, and the message says so");
            Check(outcomes.Where(o => o.Contains("tipped over")).All(o => !o.Contains(" came home:")), "a stage that tipped over doesn't come home as a soft landing");
        }
    }
}
