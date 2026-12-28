using Rupture.Baked;
using UnityEditor;
using UnityEngine;

namespace Rupture.Editor
{
    /// <summary>
    /// Window > Rupture > Impact: what a building would cost the game before you put it in. Pick a building, say
    /// how many and how many fall at once, try a finer cut or another pattern, and read frame time, memory and
    /// file size beside how it is now. Nothing in the scene changes until you press Apply.
    /// </summary>
    public class RuptureImpactWindow : EditorWindow
    {
        [SerializeField] BreakableBuilding building;
        [SerializeField] BakedStructure baked;
        [SerializeField] int copies = 1, falling = 1, designs = 1, maxPieces, maxBodies;
        [SerializeField] float pieceMass, targetFps = 60f, gameMs = -1f;
        [SerializeField] bool otherPattern;
        [SerializeField] FracturePattern pattern;

        ImpactReport now, then;
        Vector2 scroll;

        /// <summary>Open the window on the building that is selected.</summary>
        [MenuItem("Window/Rupture/Impact")]
        public static void Open()
        {
            var picked = Selection.activeGameObject;
            Open(picked ? picked.GetComponentInParent<BreakableBuilding>() : null, picked ? StructureOf(picked) : null);
        }

        /// <summary>Open the window on a building.</summary>
        /// <param name="building">The building, or null.</param>
        /// <param name="baked">Its bake, when the building itself is not there.</param>
        public static void Open(BreakableBuilding building, BakedStructure baked)
        {
            var window = GetWindow<RuptureImpactWindow>("Rupture Impact");
            window.minSize = new Vector2(380f, 420f);
            if (building || baked) window.Take(building, baked);
            window.Show();
        }

        static BakedStructure StructureOf(GameObject go)
        {
            var player = go.GetComponentInParent<BakedBuilding>();
            return player ? player.structure : null;
        }

        void Take(BreakableBuilding newBuilding, BakedStructure newBaked)
        {
            building = newBuilding;
            baked = newBaked;
            copies = Mathf.Max(1, RuptureImpact.CopiesInScene(newBuilding, newBaked));
            falling = Mathf.Clamp(falling, 1, copies);
            pieceMass = 0f;
            maxPieces = 0;
            otherPattern = false;
            now = then = null;
        }

        void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            PickBuilding();
            if (!building && !baked)
            {
                EditorGUILayout.HelpBox("Pick a Breakable Building in the scene, or a baked building asset.", MessageType.Info);
                EditorGUILayout.EndScrollView();
                return;
            }
            EditorGUI.BeginChangeCheck();
            AskHowMany();
            AskHowCut();
            AskGame();
            if (EditorGUI.EndChangeCheck()) now = then = null;

            EditorGUILayout.Space();
            // (Finding the size cuts a sample of the building, so it waits for the button after a change of cut.)
            if (GUILayout.Button(new GUIContent("Forecast", "Works out what this would cost. A building that is not baked like this has a sample of its parts cut, which takes a second or two."), GUILayout.Height(28f))) Work();
            if (now != null) ShowResult();
            EditorGUILayout.EndScrollView();
        }

        void PickBuilding()
        {
            var picked = (BreakableBuilding)EditorGUILayout.ObjectField(new GUIContent("Building", "A Breakable Building in the scene. It need not be baked."), building, typeof(BreakableBuilding), true);
            if (picked != building) Take(picked, picked ? picked.baked : null);
            if (building) return;
            var asset = (BakedStructure)EditorGUILayout.ObjectField(new GUIContent("Or a baked asset", "A building that is baked already."), baked, typeof(BakedStructure), false);
            if (asset != baked) Take(null, asset);
        }

        void AskHowMany()
        {
            EditorGUILayout.LabelField("In the level", EditorStyles.boldLabel);
            copies = Mathf.Max(1, EditorGUILayout.IntField(new GUIContent("Buildings", "How many of them stand in the level."), copies));
            falling = EditorGUILayout.IntSlider(new GUIContent("Fall at once", "How many come down at the same time. This is what frame time depends on most."), Mathf.Min(falling, copies), 1, copies);
            designs = EditorGUILayout.IntSlider(new GUIContent("Different designs", "How many different buildings they are. Copies of one share its memory and its file."), Mathf.Min(designs, copies), 1, copies);
        }

        void AskHowCut()
        {
            if (!building) return;
            EditorGUILayout.LabelField("What if it were cut differently", EditorStyles.boldLabel);
            float mass = EditorGUILayout.FloatField(new GUIContent("Piece Mass", "About how heavy each piece would be, kg. Lower: smaller pieces."), pieceMass > 0f ? pieceMass : building.pieceMass);
            pieceMass = Mathf.Approximately(mass, building.pieceMass) ? 0f : Mathf.Max(1f, mass);
            int most = EditorGUILayout.IntField(new GUIContent("Max Pieces", "The most pieces one part would be cut into."), maxPieces > 0 ? maxPieces : building.maxPieces);
            maxPieces = most == building.maxPieces ? 0 : Mathf.Max(1, most);
            var own = OwnPattern;
            var chosen = (FracturePattern)EditorGUILayout.EnumPopup(new GUIContent("Pattern", "How the building's own material would break. Parts with a material of their own keep theirs."), otherPattern ? pattern : own);
            otherPattern = chosen != own;
            pattern = chosen;
        }

        FracturePattern OwnPattern
        {
            get
            {
                var material = BreakableBuildingBaker.MaterialOf(building);
                return material ? material.style.pattern : FracturePattern.Voronoi;
            }
        }

        void AskGame()
        {
            EditorGUILayout.LabelField("Your game", EditorStyles.boldLabel);
            int most = EditorGUILayout.IntField(new GUIContent("Max Bodies", "The most loose parts that may move at once. Set it on the Rupture Manager; here you can try another number."), BodyLimit);
            maxBodies = most == BakedBuilding.MaxBodies ? 0 : Mathf.Max(1, most);
            targetFps = Mathf.Max(1f, EditorGUILayout.FloatField(new GUIContent("Target frame rate", "Frames per second to keep."), targetFps));
            bool known = EditorGUILayout.Toggle(new GUIContent("Frame time known", "Off: half the frame is taken for the rest of the game."), gameMs >= 0f);
            if (!known) gameMs = -1f;
            else gameMs = Mathf.Max(0f, EditorGUILayout.FloatField(new GUIContent("Frame time now (ms)", "What a frame takes without any breaking, from the Profiler or a build."), Mathf.Max(0f, gameMs)));
            RuptureImpact.MachineFactor = EditorGUILayout.Slider(new GUIContent(
                "Machine, times slower",
                "How many times slower the machine you make the game for is than an Apple M5 Pro, which the forecast was measured on. Measure below to find yours."), RuptureImpact.MachineFactor, 0.5f, 8f);
        }

        int BodyLimit => maxBodies > 0 ? maxBodies : BakedBuilding.MaxBodies;

        ImpactPlan PlanNow => new() { building = building, baked = baked, copies = copies, falling = falling, designs = designs, maxBodies = maxBodies, targetFps = targetFps, gameMs = gameMs };

        bool Changed => building && (pieceMass > 0f || maxPieces > 0 || otherPattern);

        void Work()
        {
            now = RuptureImpact.Forecast(PlanNow);
            then = null;
            if (!Changed) return;
            var plan = PlanNow;
            plan.pieceMass = pieceMass;
            plan.maxPieces = maxPieces;
            plan.pattern = otherPattern ? pattern : null;
            then = RuptureImpact.Forecast(plan);
        }

        void ShowResult()
        {
            var shown = then ?? now;
            EditorGUILayout.HelpBox(ImpactText.Verdict(shown.Verdict) + "\n" + ImpactText.Most(shown), RuptureGUI.MessageOf(shown.Verdict));
            EditorGUILayout.LabelField(ImpactText.Plan(shown), EditorStyles.wordWrappedMiniLabel);
            if (then != null) Row("", "As it is", "Changed", EditorStyles.boldLabel);
            using (var rows = ImpactText.Rows(now).GetEnumerator())
                foreach (var (name, value, hint) in ImpactText.Rows(shown))
                {
                    rows.MoveNext();
                    Row(name, rows.Current.value, then != null ? value : null, EditorStyles.label, hint);
                }
            foreach (string line in shown.Advice) EditorGUILayout.HelpBox(line, MessageType.None);
            EditorGUILayout.LabelField(ImpactText.Basis(shown), EditorStyles.wordWrappedMiniLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (then != null && GUILayout.Button(new GUIContent("Apply", "Puts these cut settings on the building. Bake it afterwards. Undo takes it back."))) Apply();
                if (GUILayout.Button(new GUIContent(
                    "Measure for real",
                    "Brings this many down for real in an empty scene, as the building is baked now, and writes a report. Numbers in the Editor are higher than in a build."))) Measure();
                if (GUILayout.Button(new GUIContent("Copy", "Copies the forecast as text."))) EditorGUIUtility.systemCopyBuffer = shown.Summary;
            }
        }

        static void Row(string name, string first, string second, GUIStyle style, string hint = "")
        {
            var rect = EditorGUILayout.GetControlRect();
            float third = rect.width / 3f;
            GUI.Label(new Rect(rect.x, rect.y, third, rect.height), new GUIContent(name, hint), style);
            GUI.Label(new Rect(rect.x + third, rect.y, third, rect.height), first, style);
            if (second != null) GUI.Label(new Rect(rect.x + third * 2f, rect.y, third, rect.height), second, style);
        }

        void Apply()
        {
            Undo.RecordObject(building, "Apply Rupture impact settings");
            if (pieceMass > 0f) building.pieceMass = pieceMass;
            if (maxPieces > 0) building.maxPieces = maxPieces;
            EditorUtility.SetDirty(building);
            if (otherPattern) Debug.Log($"Rupture: the pattern belongs to the material. Give {building.name} a Rupture Material whose Style is {pattern} to use it.", building);
            pieceMass = 0f;
            maxPieces = 0;
            now = then = null;
        }

        void Measure()
        {
            var structure = building ? building.baked : baked;
            if (!structure) { EditorUtility.DisplayDialog("Rupture Impact", "Bake the building first: only a baked one can be measured.", "OK"); return; }
            RuptureBenchmarkMenu.RunBuilding(structure, falling, copies - falling);
        }
    }
}
