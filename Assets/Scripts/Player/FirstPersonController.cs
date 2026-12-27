using UnityEngine;

namespace ArtOfDeduction
{
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [SerializeField] Camera viewCamera;
        [SerializeField] float walkSpeed = 2.1f;
        [SerializeField] float runSpeed = 3.9f;
        [SerializeField] float acceleration = 12f;
        [SerializeField] float gravity = 18f;
        [SerializeField] float lookScale = 0.085f;
        [SerializeField] float eyeHeight = 1.64f;

        CharacterController body;
        Vector3 planar;
        float vertical, pitch, yaw, stride, bob;

        public Camera ViewCamera => viewCamera;
        public bool ControlEnabled { get; set; }
        public float Yaw => yaw;

        void Awake()
        {
            body = GetComponent<CharacterController>();
            yaw = transform.eulerAngles.y;
        }

        void Update()
        {
            if (ControlEnabled) Look();
            Walk();
        }

        void Look()
        {
            // Mouse delta is already per frame, so it is not multiplied by delta time.
            Vector2 d = GameInput.Shared.Look * (lookScale * GameSettings.MouseSensitivity);
            yaw += d.x;
            pitch = Mathf.Clamp(pitch - d.y, -82f, 82f);
            ApplyView();
        }

        void ApplyView()
        {
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            viewCamera.transform.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        void Walk()
        {
            Vector2 input = ControlEnabled ? GameInput.Shared.Move : Vector2.zero;
            bool running = ControlEnabled && GameInput.Shared.Run && input.y > 0.1f;
            Vector3 wish = Vector3.ClampMagnitude(transform.right * input.x + transform.forward * input.y, 1f) * (running ? runSpeed : walkSpeed);
            planar = Vector3.MoveTowards(planar, wish, acceleration * Time.deltaTime);
            vertical = body.isGrounded ? -2f : vertical - gravity * Time.deltaTime;
            body.Move((planar + Vector3.up * vertical) * Time.deltaTime);

            Vector3 v = body.velocity; v.y = 0f;
            float speed = v.magnitude;
            if (body.isGrounded && speed > 0.4f)
            {
                stride += speed * Time.deltaTime;
                if (stride > (running ? 1.35f : 0.85f)) { stride = 0f; AudioManager.Footstep(running); }
                bob += speed * Time.deltaTime * 3.6f;
            }
            float lift = Mathf.Sin(bob) * 0.012f * Mathf.Clamp01(speed / walkSpeed);
            var cam = viewCamera.transform;
            cam.localPosition = Vector3.Lerp(cam.localPosition, new Vector3(0f, eyeHeight + lift, 0f), 12f * Time.deltaTime);
        }

        /// <summary>Turns the view toward a point, used when a conversation starts.</summary>
        public void FaceToward(Vector3 point)
        {
            Vector3 d = point - viewCamera.transform.position;
            StopAllCoroutines();
            StartCoroutine(TurnTo(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg));
        }

        System.Collections.IEnumerator TurnTo(float targetYaw, float targetPitch)
        {
            float y0 = yaw, p0 = pitch;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.45f)
            {
                float k = Mathf.SmoothStep(0f, 1f, t);
                yaw = Mathf.LerpAngle(y0, targetYaw, k);
                pitch = Mathf.Lerp(p0, targetPitch, k);
                ApplyView();
                yield return null;
            }
        }

        public void Teleport(Vector3 position, float newYaw, float newPitch = 0f)
        {
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
            planar = Vector3.zero;
            vertical = 0f;
            yaw = newYaw;
            pitch = newPitch;
            ApplyView();
        }
    }
}
