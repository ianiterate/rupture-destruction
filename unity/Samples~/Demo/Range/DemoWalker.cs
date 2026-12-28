using UnityEngine;

namespace Rupture.Samples
{
    /// <summary>
    /// Walks through a demo scene in the first person: keys to walk, the mouse to look round. The camera is a child of it.
    /// A click takes hold of the mouse; it is let go when the scene is left or the window loses it.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class DemoWalker : MonoBehaviour
    {
        /// <summary>The camera, a child of this object at eye height.</summary>
        [Tooltip("The camera, a child of this object at eye height.")]
        public Transform eyes;
        /// <summary>How fast it walks, m/s.</summary>
        [Tooltip("How fast it walks, m/s.")]
        public float walk = 3.6f;
        /// <summary>How fast it runs, with Shift held, m/s.</summary>
        [Tooltip("How fast it runs, with Shift held, m/s.")]
        public float run = 7f;
        /// <summary>How high it jumps, m.</summary>
        [Tooltip("How high it jumps, m.")]
        public float jump = 1f;
        /// <summary>How far it turns when the mouse moves, degrees a pixel.</summary>
        [Tooltip("How far it turns when the mouse moves, degrees a pixel.")]
        public float turn = 0.09f;

        /// <summary>Whether the mouse turns it now: after a click, until it is let go.</summary>
        public static bool HasMouse => Cursor.lockState == CursorLockMode.Locked;

        /// <summary>How fast it goes over the ground, m/s.</summary>
        public float Speed { get; private set; }

        CharacterController body;
        float around, up;       // degrees
        Vector2 kick;           // what a gun's recoil still has to give back, degrees
        Vector3 pace;           // m/s

        void Awake()
        {
            body = GetComponent<CharacterController>();
            around = transform.eulerAngles.y;
        }

        void OnDisable() => LetGo();

        /// <summary>Takes hold of the mouse.</summary>
        public static void TakeMouse()
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        static void LetGo()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void Update()
        {
            if (DemoInput.Back) LetGo();
            if (HasMouse) Look(DemoInput.MouseMove * turn);
            Walk(Vector2.ClampMagnitude(DemoInput.Steps + DemoInput.Arrows, 1f), DemoInput.Run, DemoInput.Jump);
        }

        void LateUpdate()
        {
            kick = Vector2.Lerp(kick, Vector2.zero, 1f - Mathf.Exp(-9f * Time.deltaTime));
            transform.rotation = Quaternion.Euler(0f, around, 0f);
            if (eyes) eyes.localRotation = Quaternion.Euler(-up - kick.y, kick.x, 0f);
        }

        /// <summary>Turns the head.</summary>
        /// <param name="degrees">x to the right, y up.</param>
        public void Look(Vector2 degrees)
        {
            around += degrees.x;
            up = Mathf.Clamp(up + degrees.y, -80f, 80f);
        }

        /// <summary>Turns the head to a point.</summary>
        /// <param name="point">Where it looks, world space.</param>
        public void LookAt(Vector3 point)
        {
            Vector3 way = point - eyes.position;
            around = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
            up = Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg;
        }

        /// <summary>Throws the head up a little, as a gun does; it comes down again by itself.</summary>
        /// <param name="degrees">x to the right, y up.</param>
        public void Kick(Vector2 degrees) => kick += degrees;

        /// <summary>Walks for one frame.</summary>
        /// <param name="way">x to the right, y ahead, at most 1 long.</param>
        /// <param name="running">Whether it runs.</param>
        /// <param name="jumping">Whether it jumps, if it stands.</param>
        public void Walk(Vector2 way, bool running, bool jumping)
        {
            var wanted = Quaternion.Euler(0f, around, 0f) * new Vector3(way.x, 0f, way.y) * (running ? run : walk);
            var level = Vector3.MoveTowards(new Vector3(pace.x, 0f, pace.z), wanted, 40f * Time.deltaTime);
            float fall = body.isGrounded ? -2f : pace.y + Physics.gravity.y * Time.deltaTime;
            if (jumping && body.isGrounded) fall = Mathf.Sqrt(-2f * Physics.gravity.y * jump);
            pace = new Vector3(level.x, fall, level.z);
            body.Move(pace * Time.deltaTime);
            Speed = level.magnitude;
        }
    }
}
