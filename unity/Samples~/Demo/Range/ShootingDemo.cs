using System.Collections.Generic;
using Rupture.Baked;
using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// The shooting range: a stand for each material Rupture comes with, and a house made of them all behind it. Walk round and
    /// shoot. A rifle leaves marks and cracks and takes a pane out part by part, a cannon breaks pieces out and dents steel, a
    /// grenade does the rest. Nothing here is told what to do with which gun: it follows from the material and the blow.
    /// </summary>
    public class ShootingDemo : DemoStage
    {
        /// <summary>Who walks through the scene.</summary>
        [Header("Shooting range")]
        [Tooltip("Who walks through the scene.")]
        public DemoWalker walker;
        /// <summary>The guns, for the keys 1, 2 and 3. Only the one in hand is switched on.</summary>
        [Tooltip("The guns, for the keys 1, 2 and 3. Only the one in hand is switched on.")]
        public DemoGun[] guns = System.Array.Empty<DemoGun>();

        /// <summary>Whether the cross in the middle of the view is drawn. With <see cref="DemoStage.showKeys"/> off as well, nothing is on screen but the scene.</summary>
        [Tooltip("Whether the cross in the middle of the view is drawn. With Show Keys off as well, nothing is on screen but the scene.")]
        public bool showCross = true;

        /// <summary>The gun in hand.</summary>
        public DemoGun Gun => guns[inHand];

        readonly List<(Rigidbody body, Pose place)> stood = new();      // what may be knocked over, and where it stood
        int inHand;
        bool tookMouse;
        string sees = "";

        /// <inheritdoc />
        protected override string Keys => "Hold the mouse button  Fire\n1  Rifle\n2  Cannon\n3  Grenades\n4  Put everything back";

        /// <inheritdoc />
        protected override string CameraKeys => "Mouse  Look round\nW A S D or arrows  Walk (Shift runs, Space jumps)";

        /// <inheritdoc />
        protected override string Status => $"<b>{Gun.title}</b>: {Gun.about}{sees}\n{RuptureMarks.Count} marks";

        /// <inheritdoc />
        protected override bool ClickFires => false;

        /// <inheritdoc />
        protected override void Start()
        {
            base.Start();
            Take(0);
            foreach (var body in FindObjectsByType<Rigidbody>())
                if (!body.isKinematic) stood.Add((body, new Pose(body.position, body.rotation)));
            var sound = FindAnyObjectByType<RuptureSound>();
            if (sound)
            {
                sound.breaking = DemoNoise.Rubble;
                sound.blasting = new[] { DemoNoise.Blast };
            }
            foreach (var one in FindObjectsByType<DentableObject>()) one.Dented += Rings;
        }

        static void Rings(DentableObject one, Vector3 at) => AudioSource.PlayClipAtPoint(DemoNoise.Ping, at, 0.5f);

        /// <inheritdoc />
        protected override void Update()
        {
            base.Update();
            LookAhead();
            // (The click that takes hold of the mouse fires nothing.)
            if (!DemoWalker.HasMouse)
            {
                tookMouse = DemoInput.Clicked;
                if (tookMouse) DemoWalker.TakeMouse();
            }
            else if (!Held) tookMouse = false;
            else if (!tookMouse) Shoot();
        }

        /// <inheritdoc />
        protected override void MoveCamera()
        {
            // The camera goes with whoever walks.
        }

        /// <summary>Fires the gun in hand, if it is ready for the next round.</summary>
        /// <returns>The round, or null.</returns>
        public Rigidbody Shoot()
        {
            if (!Gun.IsReady) return null;
            walker.Kick(new Vector2(Random.Range(-0.3f, 0.3f), 1f) * Gun.kick);
            return Gun.Fire(View.transform, new Vector2(Random.Range(-1f, 1f), Random.Range(-1f, 1f)));
        }

        /// <summary>Takes a gun in hand.</summary>
        /// <param name="which">Its place in <see cref="guns"/>.</param>
        public void Take(int which)
        {
            inHand = which;
            for (int i = 0; i < guns.Length; i++) guns[i].gameObject.SetActive(i == which);
        }

        /// <summary>Stands everything up again, and takes the marks off.</summary>
        public void PutBack()
        {
            BreakableObject.RestoreAll();
            DentableObject.RestoreAll();
            BakedBuilding.RestoreAll();
            RuptureMarks.Clear();
            foreach (var (body, place) in stood)
            {
                if (!body) continue;
                body.linearVelocity = body.angularVelocity = Vector3.zero;
                body.position = body.transform.position = place.position;
                body.rotation = body.transform.rotation = place.rotation;
            }
        }

        /// <inheritdoc />
        protected override void Act(int key)
        {
            if (key <= guns.Length) Take(key - 1);
            else if (key == 4) PutBack();
        }

        // What the cross is on.
        void LookAhead()
        {
            sees = "";
            if (!Physics.Raycast(View.transform.position, View.transform.forward, out var hit, 100f)) return;
            var thing = hit.collider.GetComponentInParent<BreakableObject>();
            if (thing && thing.material) sees = $"\nAhead: {thing.material.name}";
            else if (hit.collider.GetComponentInParent<DentableObject>()) sees = "\nAhead: Steel, which only dents";
            else if (BakedBuilding.Of(hit.collider)) sees = "\nAhead: a baked building";
        }

        /// <inheritdoc />
        protected override void OnGUI()
        {
            base.OnGUI();
            if (showCross && Event.current.type == EventType.Repaint) DrawCross(Mathf.Round(Screen.width * 0.5f), Mathf.Round(Screen.height * 0.5f));
        }

        // Four short strokes, dark round light, so that it shows on anything.
        static void DrawCross(float x, float y)
        {
            foreach (var (colour, more) in new[] { (new Color(0f, 0f, 0f, 0.55f), 1f), (Color.white, 0f) })
            {
                GUI.color = colour;
                foreach (float side in new[] { -10f, 10f })
                {
                    GUI.DrawTexture(Rect.MinMaxRect(x + side - 4f - more, y - 1f - more, x + side + 4f + more, y + 1f + more), Texture2D.whiteTexture);
                    GUI.DrawTexture(Rect.MinMaxRect(x - 1f - more, y + side - 4f - more, x + 1f + more, y + side + 4f + more), Texture2D.whiteTexture);
                }
            }
            GUI.color = Color.white;
        }
    }
}
