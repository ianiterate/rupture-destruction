using UnityEngine;
using UnityEngine.SceneManagement;

namespace Rupture.Samples
{
    /// <summary>
    /// What every Rupture demo scene shares: a camera that circles the scene with the arrow keys, a box that
    /// lists the scene's keys, a slug fired at the mouse, and R to load the scene again. Each scene's own script
    /// derives from it and says what its number keys do; those few lines are the example to read.
    /// </summary>
    public abstract class DemoStage : MonoBehaviour
    {
        /// <summary>The scene's name, shown above its keys.</summary>
        [Header("Stage")]
        [Tooltip("The scene's name, shown above its keys.")]
        public string title = "Rupture";
        /// <summary>The camera circles this point.</summary>
        [Tooltip("The camera circles this point.")]
        public Vector3 lookAt = new(0f, 2f, 0f);
        /// <summary>How far the camera stands from that point, m.</summary>
        [Tooltip("How far the camera stands from that point, m.")]
        public float distance = 12f;
        /// <summary>The camera's angle round the point, degrees.</summary>
        [Tooltip("The camera's angle round the point, degrees.")]
        public float yaw = -35f;
        /// <summary>The camera's angle above the ground, degrees.</summary>
        [Tooltip("The camera's angle above the ground, degrees.")]
        public float pitch = 14f;

        /// <summary>Slug mass, kg.</summary>
        [Header("Slug (click)")]
        [Tooltip("Slug mass, kg.")]
        public float slugMass = 60f;
        /// <summary>Slug speed, m/s.</summary>
        [Tooltip("Slug speed, m/s.")]
        public float slugSpeed = 120f;
        /// <summary>Drawn on each slug.</summary>
        [Tooltip("Drawn on each slug.")]
        public Material slugMaterial;

        /// <summary>Whether the box that lists the keys is drawn. H switches it; off for a clean picture or recording.</summary>
        [Tooltip("Whether the box that lists the keys is drawn. H switches it; off for a clean picture or recording.")]
        public bool showKeys = true;

        /// <summary>The camera the scene is seen through.</summary>
        protected Camera View { get; private set; }

        GUIStyle style;
        bool hasMenu;
        float frame;

        /// <summary>The scene's keys, one to a line, as shown on screen.</summary>
        protected abstract string Keys { get; }

        /// <summary>A line under the keys that changes as the scene plays; empty for none.</summary>
        protected virtual string Status => string.Empty;

        /// <summary>Whether a click fires a slug in this scene.</summary>
        protected virtual bool ClickFires => true;

        /// <summary>The keys that move the camera, as shown on screen.</summary>
        protected virtual string CameraKeys => "Arrows  Turn the camera";

        /// <summary>Whether the mouse button is held down.</summary>
        protected static bool Held => DemoInput.Held;

        /// <summary>A number key was pressed.</summary>
        /// <param name="key">Which: 1 to 5.</param>
        protected abstract void Act(int key);

        /// <summary>Finds the camera. An override calls this first.</summary>
        protected virtual void Start()
        {
            View = Camera.main;
            hasMenu = DemoMenu.Exists(gameObject.scene);
        }

        /// <summary>Reads the keys and turns the camera. An override calls this first.</summary>
        protected virtual void Update()
        {
            for (int key = 1; key <= 5; key++)
                if (DemoInput.Pressed(key)) Act(key);
            if (ClickFires && DemoInput.Clicked) Fire();
            if (DemoInput.Reload) Restart();
            if (hasMenu && DemoInput.Back) DemoMenu.Back(gameObject.scene);
            if (DemoInput.Hide) showKeys = !showKeys;
            frame = frame <= 0f ? Time.unscaledDeltaTime : Mathf.Lerp(frame, Time.unscaledDeltaTime, 0.05f);
            MoveCamera();
        }

        /// <summary>Fires one slug from the camera at what is under the mouse.</summary>
        /// <returns>The slug's body.</returns>
        public Rigidbody Fire() => Fire(View.ScreenPointToRay(DemoInput.MousePosition));

        /// <summary>Fires one slug from the camera at a point.</summary>
        /// <param name="target">The point to fire at, world space.</param>
        /// <returns>The slug's body.</returns>
        public Rigidbody FireAt(Vector3 target) => Fire(new Ray(View.transform.position, target - View.transform.position));

        Rigidbody Fire(Ray ray)
        {
            var slug = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            slug.name = "Slug";
            slug.transform.localScale = Vector3.one * 0.35f;
            slug.transform.position = ray.origin + ray.direction * 2f;
            if (slugMaterial) slug.GetComponent<Renderer>().sharedMaterial = slugMaterial;
            var body = slug.AddComponent<Rigidbody>();
            body.mass = slugMass;
            body.linearVelocity = ray.direction * slugSpeed;
            slug.AddComponent<RuptureProjectile>();   // what it strikes breaks before it arrives, then it meets the pieces
            Destroy(slug, 8f);
            return body;
        }

        /// <summary>The point of the scene under the mouse, or the point the camera circles if the mouse is over nothing.</summary>
        /// <returns>A point in the world.</returns>
        public Vector3 UnderMouse() => Physics.Raycast(View.ScreenPointToRay(DemoInput.MousePosition), out var hit, 500f) ? hit.point : lookAt;

        /// <summary>What the mouse points at, if anything.</summary>
        /// <param name="hit">Where the mouse's ray met something.</param>
        /// <returns>True if it met something.</returns>
        public bool UnderMouse(out RaycastHit hit) => Physics.Raycast(View.ScreenPointToRay(DemoInput.MousePosition), out hit, 500f);

        /// <summary>Loads the scene again, whole.</summary>
        public void Restart()
        {
    #if UNITY_EDITOR
            // A sample scene is not in the build's scene list, so in the Editor it is loaded by its path.
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(gameObject.scene.path, new LoadSceneParameters(LoadSceneMode.Single));
    #else
            SceneManager.LoadScene(gameObject.scene.name);
    #endif
        }

        /// <summary>Moves the camera, each frame: here round the scene with the arrow keys. A scene that is walked through has a camera of its own.</summary>
        protected virtual void MoveCamera()
        {
            if (!View) return;
            Vector2 move = DemoInput.Arrows;
            yaw += move.x * 60f * Time.deltaTime;
            pitch = Mathf.Clamp(pitch - move.y * 40f * Time.deltaTime, 2f, 70f);
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            View.transform.SetPositionAndRotation(lookAt - rotation * Vector3.forward * distance, rotation);
        }

        /// <summary>Draws the box of keys. An override calls this first.</summary>
        protected virtual void OnGUI()
        {
            if (!showKeys) return;
            style ??= new GUIStyle(GUI.skin.box) { alignment = TextAnchor.UpperLeft, fontSize = 15, richText = true, wordWrap = true, padding = new RectOffset(12, 12, 10, 10) };
            string status = Status;
            string text = $"<b>{title}</b>\n{Keys}\nR  Load the scene again\n{CameraKeys}\nH  Hide these keys" + (hasMenu ? "\nEsc  Back to the list of demos" : "") + (status.Length > 0 ? "\n\n" + status : "") + $"\n{frame * 1000f:0.0} ms a frame";
            var content = new GUIContent(text);
            const float width = 400f;
            GUI.Box(new Rect(12, 12, width, style.CalcHeight(content, width)), content, style);
        }
    }
}
