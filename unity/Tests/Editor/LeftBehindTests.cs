using System.Collections;
using System.Linq;
using NUnit.Framework;
using Rupture.Baked;
using Rupture.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Rupture.Tests
{
    /// <summary>A camera that does not look back: what it has left behind stops, or goes, and Restore brings it all back.</summary>
    public class LeftBehindTests
    {
        const string Asset = "Assets/RuptureLeftBehindTest_Baked.asset";

        [TearDown]
        public void PutBack()
        {
            Time.captureDeltaTime = 0f;
            AssetDatabase.DeleteAsset(Asset);
        }

        // The camera stands in front of the origin and looks along z.
        static RuptureManager Stage()
        {
            TestScene.WithGround(600f, 600f);
            Camera.main.transform.SetPositionAndRotation(new Vector3(0f, 10f, -60f), Quaternion.identity);
            return new GameObject("Manager").AddComponent<RuptureManager>();
        }

        static void Tower(Vector3 at)
        {
            var tower = SampleTower.Create(at, 6);
            BreakableBuildingBaker.Bake(tower, Asset);
        }

        static IEnumerator Steps(int count)
        {
            for (int i = 0; i < count; i++) yield return new WaitForFixedUpdate();
        }

        static int Moving() => Object.FindObjectsByType<Rigidbody>().Count(b => !b.isKinematic);

        // The camera goes on along z, m/s. (after: what to do after each step.)
        static IEnumerator Drive(int steps, float speed, System.Action after = null)
        {
            for (int i = 0; i < steps; i++)
            {
                Camera.main.transform.position += Vector3.forward * (speed * Time.fixedDeltaTime);
                yield return new WaitForFixedUpdate();
                after?.Invoke();
            }
        }

        static bool Seen(BakedBuilding building)
        {
            var planes = GeometryUtility.CalculateFrustumPlanes(Camera.main);
            return GeometryUtility.TestPlanesAABB(planes, building.WorldBounds)
                || building.bodies.all.Any(b => b.active && GeometryUtility.TestPlanesAABB(planes, new Bounds(b.rb.worldCenterOfMass, Vector3.one * (b.radius * 2f))));
        }

        static IEnumerator StaysStill(RuptureManager manager, float speed)
        {
            yield return Drive(100, speed, () =>
            {
                Assert.That(BakedBuilding.ActiveBodies, Is.Zero, "nothing moves");
                Assert.That(Moving(), Is.Zero);
            });
            if (manager.removeBehind) Assert.That(BakedBuilding.FrozenBodies, Is.Zero, "nor lies there");
            else Assert.That(manager.HeldBehind, Is.GreaterThan(0));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ABrokenBuildingLeftBehindHasNothingMovingASecondLaterAndComesBackWhole([Values("off", "frozen", "removed", "frozen, driving on", "removed, in a Rupture World")] string how)
        {
            var manager = Stage();
            Assert.That(manager.freezeBehind, Is.False, "off by default");
            Assert.That(manager.behindTime, Is.EqualTo(0.7f));
            Assert.That(manager.behindDistance, Is.EqualTo(6f));
            manager.freezeBehind = how != "off";
            manager.removeBehind = how.StartsWith("removed", System.StringComparison.Ordinal);
            if (how.EndsWith("World", System.StringComparison.Ordinal)) new GameObject("World").AddComponent<RuptureWorld>();
            Tower(Vector3.zero);
            yield return new EnterPlayMode();
            manager = RuptureManager.Instance;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = BakedBuilding.All[0];
            var camera = Camera.main.transform;
            yield return Steps(20);
            building.Collapse(1f, 2f);
            yield return Steps(60);
            int before = BakedBuilding.ActiveBodies;
            Assert.That(before, Is.GreaterThan(30), "it is coming down");
            Assert.That(manager.HeldBehind, Is.Zero, "and nothing stops while it can be seen");

            float speed = how.EndsWith("on", System.StringComparison.Ordinal) ? 30f : 0f;
            if (speed <= 0f) camera.position = Vector3.forward * 60f + Vector3.up * 10f;
            // (Out of view, and from then on a second.)
            for (int guard = 0; guard < 1000 && Seen(building); guard++) yield return Drive(1, 30f);
            int least = int.MaxValue;
            yield return Drive(50, speed, () => least = Mathf.Min(least, BakedBuilding.ActiveBodies));
            Debug.Log($"SHAPE {how}: {before} moving in view, {BakedBuilding.ActiveBodies} a second after it was gone (least {least}), {BakedBuilding.FrozenBodies} lie, {manager.HeldBehind} of them stopped in mid-fall, standing {building.StandingShare:0.00}");
            if (manager.freezeBehind) yield return StaysStill(manager, speed);
            else Assert.That(BakedBuilding.ActiveBodies, Is.GreaterThan(0), "without the option they go on");

            Assert.That(building.Restore(), Is.True);
            Assert.That(building.StandingPieces, Is.EqualTo(building.structure.pieceCount), "whole again");
            Assert.That(BakedBuilding.ActiveBodies + BakedBuilding.FrozenBodies, Is.Zero);
            camera.position = new Vector3(0f, 10f, -60f);
            yield return Steps(10);
            Assert.That(building.StandingShare, Is.EqualTo(1f), "and it stays so");
            building.Collapse(1f, 1f);
            yield return Steps(400);
            Assert.That(building.StandingShare, Is.LessThan(0.15f), "and can come down again");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WhatWasStoppedInTheAirGoesOnWhenTheCameraComesBack([Values(false, true)] bool switchedOff)
        {
            var manager = Stage();
            manager.freezeBehind = true;
            Tower(Vector3.zero);
            yield return new EnterPlayMode();
            manager = RuptureManager.Instance;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var camera = Camera.main.transform;
            yield return Steps(20);
            BakedBuilding.All[0].Collapse(1f, 2f);
            yield return Steps(60);
            camera.position += Vector3.forward * 120f;
            yield return Steps(60);
            int held = manager.HeldBehind;
            Assert.That(held, Is.GreaterThan(0));
            if (switchedOff) manager.freezeBehind = false;
            else camera.position -= Vector3.forward * 120f;
            yield return Steps(5);
            Assert.That(manager.HeldBehind, Is.Zero);
            Assert.That(BakedBuilding.ActiveBodies, Is.GreaterThanOrEqualTo(held / 2), "they fall on");
            yield return Steps(600);
            float highest = BakedBuilding.All[0].bodies.all.Where(b => b.active).Select(b => b.rb.worldCenterOfMass.y).DefaultIfEmpty(0f).Max();
            Debug.Log($"SHAPE back: {held} were stopped, highest part at the end {highest:0.0} m, standing {BakedBuilding.All[0].StandingShare:0.00}");
            Assert.That(BakedBuilding.All[0].StandingShare, Is.LessThan(0.15f), "and it comes down");
            Assert.That(highest, Is.LessThan(8f), "nothing hangs in the air");
            yield return new ExitPlayMode();
        }

        // What is there, counted one by one.
        static (int moving, int lying) Counted()
        {
            var bodies = Object.FindObjectsByType<BakedBody>(FindObjectsInactive.Include).Where(b => b.active).ToArray();
            return (bodies.Count(b => !b.frozen), bodies.Count(b => b.frozen));
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator TheCountsStayRightWhenStoppedPartsGoOnUnderALowLimit()
        {
            var manager = Stage();
            manager.freezeBehind = true;
            manager.maxBodies = manager.maxBodiesWebAndPhones = 300;
            Tower(Vector3.zero);
            var first = Object.FindAnyObjectByType<BakedBuilding>().gameObject;
            for (int i = 1; i < 8; i++) Object.Instantiate(first, Vector3.forward * (30f * i), Quaternion.identity);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            manager = RuptureManager.Instance;
            var camera = Camera.main.transform;
            camera.position = new Vector3(0f, 10f, 260f);
            yield return Steps(50);
            foreach (var b in BakedBuilding.All) b.Collapse(1f, 6f);
            int most = 0, wentOn = 0, wrong = 0, before = 0;
            for (int i = 0; i < 500; i++)
            {
                // To and fro over the row, so that some go on while others are just being stopped.
                camera.position = new Vector3(0f, 10f, 130f + (130f * Mathf.Cos(i * 0.04f)));
                yield return new WaitForFixedUpdate();
                if (manager.HeldBehind < before) wentOn++;
                before = manager.HeldBehind;
                most = Mathf.Max(most, before);
                if (Counted() != (BakedBuilding.ActiveBodies, BakedBuilding.FrozenBodies)) wrong++;
            }

            var there = Counted();
            Debug.Log($"SHAPE counts: up to {most} stopped, went on in {wentOn} steps, wrong in {wrong}; {there} there, counted {BakedBuilding.ActiveBodies} and {BakedBuilding.FrozenBodies}");
            Assert.That(most, Is.GreaterThan(100));
            Assert.That(wentOn, Is.GreaterThan(0));
            BakedBuilding.RestoreAll();
            Debug.Log($"SHAPE after RestoreAll {BakedBuilding.ActiveBodies} and {BakedBuilding.FrozenBodies}");
            Assert.That(BakedBuilding.ActiveBodies, Is.Zero);
            Assert.That(BakedBuilding.FrozenBodies, Is.Zero);
            Assert.That(wrong, Is.Zero, "and the counts were right all along");
            yield return new ExitPlayMode();
        }

        static readonly RaycastHit[] Hits = new RaycastHit[512];

        static bool OverWhatMayGo(BakedBody part)
        {
            int n = Physics.RaycastNonAlloc(part.rb.worldCenterOfMass, Vector3.down, Hits, 1000f);
            foreach (var hit in Hits.Take(n).OrderBy(h => h.distance))
            {
                var body = hit.collider.attachedRigidbody;
                if (body == part.rb || (body && body.TryGetComponent<BakedBody>(out var other) && other.left.held)) continue;
                return body || hit.collider.GetComponentInParent<BakedBuilding>();
            }

            return false;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator WhatStaysBehindJoinsTheRubbleOnTheGround()
        {
            var manager = Stage();
            manager.freezeBehind = true;
            Tower(Vector3.zero);
            yield return new EnterPlayMode();
            manager = RuptureManager.Instance;
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var building = BakedBuilding.All[0];
            yield return Steps(20);
            building.Collapse(1f, 2f);
            yield return Steps(60);
            Camera.main.transform.position += Vector3.forward * 120f;
            yield return Steps(60);
            int held = manager.HeldBehind, lay = BakedBuilding.FrozenBodies;
            float highest = building.bodies.all.Where(b => b.active && b.rb.mass < building.mergeBelowMass).Max(b => b.rb.worldCenterOfMass.y);
            Assert.That(held, Is.GreaterThan(100));
            for (int i = 0; i < 150; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(BakedBuilding.ActiveBodies, Is.LessThanOrEqualTo(40), "hardly any is let go for it");
            }

            Assert.That(manager.HeldBehind, Is.GreaterThan(held / 2), "for some seconds they can still go on");
            yield return Steps(1500);
            var field = RubbleField.Instance.GetComponentsInChildren<Collider>();
            float hangs = field.Length == 0 ? 0f : field.Max(c => c.bounds.min.y);
            var left = building.bodies.all.Where(b => b.active).ToArray();
            // (What hangs over the remains of the building, its ground floor, stays a body: those can still go.)
            int waits = left.Count(b => b.rb.mass < building.mergeBelowMass && !OverWhatMayGo(b));
            Debug.Log($"SHAPE rubble: {held} held and {lay} frozen (highest {highest:0.0} m), later {manager.HeldBehind} and {BakedBuilding.FrozenBodies}, {waits} of them light and over the ground; {RubbleField.Triangles} triangles merged, the highest from {hangs:0.0} m up; counted {Counted()}");
            Assert.That(RubbleField.Triangles, Is.GreaterThan(0));
            Assert.That(waits, Is.Zero, "the light ones are bodies no more");
            Assert.That(hangs, Is.LessThan(highest * 0.5f), "and none hangs in the air");
            Assert.That(Counted(), Is.EqualTo((BakedBuilding.ActiveBodies, BakedBuilding.FrozenBodies)));
            BakedBuilding.RestoreAll();
            Assert.That(BakedBuilding.ActiveBodies + BakedBuilding.FrozenBodies + RubbleField.Triangles, Is.Zero);
            Assert.That(building.StandingPieces, Is.EqualTo(building.structure.pieceCount));
            yield return new ExitPlayMode();
        }

        static Rigidbody[] Shatter(BreakableObject one)
        {
            var before = Object.FindObjectsByType<Rigidbody>();
            one.Break(one.transform.position, Vector3.zero, 1e6f);
            return Object.FindObjectsByType<Rigidbody>().Except(before).ToArray();
        }

        static BreakableObject Block(string name, Vector3 at, Vector3 size)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.position = at;
            go.transform.localScale = size;
            var one = go.AddComponent<BreakableObject>();
            one.pieces = 12;
            return one;
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PiecesUnderSomethingThatStaysAreLeftAlone([Values(false, true)] bool remove)
        {
            var manager = Stage();
            manager.freezeBehind = true;
            manager.removeBehind = remove;
            Block("Carrier", new Vector3(0f, 0.5f, -100f), new Vector3(3f, 1f, 3f));
            Block("Free", new Vector3(30f, 0.5f, -100f), new Vector3(3f, 1f, 3f));
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            var carrier = GameObject.Find("Carrier").GetComponent<BreakableObject>();
            var free = GameObject.Find("Free").GetComponent<BreakableObject>();
            var under = Shatter(carrier);
            var alone = Shatter(free);
            Assert.That(under.Length, Is.GreaterThan(5));
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Crate";
            crate.transform.position = new Vector3(0f, 2f, -100f);
            crate.transform.localScale = new Vector3(2.6f, 1.8f, 2.6f);
            crate.AddComponent<Rigidbody>().mass = 500f;
            yield return Steps(75);
            float rests = crate.transform.position.y;
            yield return Steps(100);
            bool Gone(Rigidbody b) => remove ? !b : b && b.isKinematic;
            Debug.Log($"SHAPE carrying, remove {remove}: {under.Count(Gone)} of {under.Length} under the crate, {alone.Count(Gone)} of {alone.Length} of the others, crate {rests:0.00} then {crate.transform.position.y:0.00}");
            Assert.That(alone.All(Gone), Is.True, "what carries nothing is dealt with");
            Assert.That(under.Count(b => !Gone(b)), Is.GreaterThan(0), "what carries the crate is not");
            Assert.That(crate.transform.position.y, Is.EqualTo(rests).Within(0.1f), "and the crate lies where it lay");
            carrier.Restore();
            free.Restore();
            Assert.That(carrier.IsBroken || free.IsBroken, Is.False);
            Assert.That(free.GetComponent<Renderer>().enabled, Is.True);
            yield return null;
            Assert.That(under.Concat(alone).Any(b => b), Is.False, "their pieces are gone, and they are whole");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator APieceOnItsWayToABuildingInViewIsLeftAlone()
        {
            var manager = Stage();
            manager.freezeBehind = true;
            Tower(Vector3.zero);
            Block("Coming", new Vector3(0f, 25f, -110f), Vector3.one * 2f);
            Block("Going", new Vector3(20f, 25f, -110f), Vector3.one * 2f);
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return Steps(5);
            var coming = Shatter(GameObject.Find("Coming").GetComponent<BreakableObject>());
            var going = Shatter(GameObject.Find("Going").GetComponent<BreakableObject>());
            foreach (var b in coming) b.linearVelocity = new Vector3(0f, 15f, 32f);
            foreach (var b in going) b.linearVelocity = new Vector3(0f, 15f, -32f);
            float nearest = float.MinValue;
            for (int i = 0; i < 200; i++)
            {
                yield return new WaitForFixedUpdate();
                nearest = Mathf.Max(nearest, coming.Where(b => b).Max(b => b.position.z));
                // (Until they come into view.)
                if (nearest < -60f) Assert.That(coming.Count(b => b.isKinematic), Is.Zero, "they may hit the tower, which can be seen");
            }

            Debug.Log($"SHAPE on its way: came as far as {nearest:0.0}, the others stopped {going.Count(b => b.isKinematic)} of {going.Length}");
            Assert.That(nearest, Is.GreaterThan(-12f), "and they got there");
            Assert.That(going.All(b => b.isKinematic), Is.True, "those that fly the other way are stopped");
            yield return new ExitPlayMode();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator PartsOfAnObjectThatFallAsOneStopTooAndComeBack([Values(false, true)] bool remove)
        {
            var manager = Stage();
            manager.freezeBehind = true;
            manager.removeBehind = remove;
            var column = Block("Column", new Vector3(0f, 10f, -100f), new Vector3(1f, 20f, 1f));
            column.holdTogether = true;
            column.pieces = 40;
            yield return new EnterPlayMode();
            Time.captureDeltaTime = Time.fixedDeltaTime;
            yield return Steps(5);
            column = GameObject.Find("Column").GetComponent<BreakableObject>();
            column.Break(new Vector3(0f, 3f, -100f), Vector3.zero, column.BreakEnergy * 0.2f);
            yield return Steps(5);
            var falling = Object.FindObjectsByType<Rigidbody>().Count(b => !b.isKinematic && b.name.EndsWith("(part)", System.StringComparison.Ordinal));
            Assert.That(falling, Is.GreaterThan(0), "its top falls as one part");
            yield return Steps(45);
            Debug.Log($"SHAPE as one: {falling} fell, {Moving()} move, {RuptureManager.Instance.HeldBehind} stopped");
            Assert.That(Moving(), Is.Zero);
            if (remove) Assert.That(Object.FindObjectsByType<Rigidbody>(), Is.Empty);
            column.Restore();
            yield return Steps(5);
            Assert.That(column.IsBroken, Is.False);
            Assert.That(Object.FindObjectsByType<Rigidbody>(), Is.Empty);
            column.Break(new Vector3(0f, 3f, -100f), Vector3.zero, column.BreakEnergy * 0.2f);
            Assert.That(column.IsBroken, Is.True, "and it breaks anew");
            yield return new ExitPlayMode();
        }
    }
}
