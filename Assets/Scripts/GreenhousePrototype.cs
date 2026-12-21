using UnityEngine;

namespace EggRun.UnityPrototype
{
    public sealed class GreenhousePrototype : MonoBehaviour
    {
        private enum Phase { Explore, Chase, Escaped, Caught }

        private const float ReferenceWidth = 1280;
        private const float ReferenceHeight = 720;
        private const float ChaseSeconds = 24;
        private static readonly Vector2 Stick = new Vector2(125, 595);
        private static readonly Rect TakeRect = new Rect(1017, 495, 228, 54);
        private static readonly Rect DashRect = new Rect(1004, 572, 112, 69);
        private static readonly Rect JumpRect = new Rect(1134, 572, 111, 69);
        private static readonly Rect RestartRect = new Rect(529, 428, 222, 55);
        private static readonly Color Ink = new Color32(19, 44, 44, 234);
        private static readonly Color WarmWhite = new Color32(255, 244, 214, 255);
        private static readonly Color Gold = new Color32(255, 194, 110, 255);
        private static readonly Color Mint = new Color32(166, 222, 192, 255);

        private GreenhouseArt art;
        private CharacterController player;
        private Transform costume;
        private Transform[] boots;
        private Transform egg;
        private Transform carriedEgg;
        private Transform guardian;
        private Renderer guardEye;
        private Camera mainCamera;
        private Camera rearCamera;
        private RenderTexture rearFrame;
        private Font korean;
        private Texture2D rounded;
        private Texture2D disc;
        private GUIStyle heading;
        private GUIStyle body;
        private GUIStyle small;
        private Phase phase;
        private Vector3 guardTarget;
        private float orbitYaw;
        private float forwardSpeed;
        private float stride;
        private float dashTime;
        private float dashWait;
        private float remaining;
        private float waking;
        private float rearDelay;
        private float eggBob;
        private int touchId = int.MinValue;
        private Vector2 pointerAxis;
        private bool nearEgg;
        private bool jump;

        private void Awake()
        {
            Screen.orientation = ScreenOrientation.LandscapeLeft;
            Input.simulateMouseWithTouches = false;
            korean = Resources.Load<Font>("Korean");
            rounded = MakeMask(96, false);
            disc = MakeMask(96, true);

            art = new GreenhouseArt(new GameObject("Greenhouse courtyard").transform);
            art.BuildGround();
            CreateLighting();
            CreateActors();
            CreateCameras();
            Physics.SyncTransforms();
            ResetRun();
        }

        private void CreateLighting()
        {
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(163, 184, 205, 255);
            RenderSettings.ambientEquatorColor = new Color32(134, 136, 117, 255);
            RenderSettings.ambientGroundColor = new Color32(68, 62, 51, 255);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color32(194, 164, 145, 255);
            RenderSettings.fogStartDistance = 25;
            RenderSettings.fogEndDistance = 62;
            var sun = new GameObject("Amber sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color32(255, 216, 172, 255);
            sun.intensity = 1.05f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(36, -38, 0);
            QualitySettings.shadowDistance = 37;
        }

        private void CreateActors()
        {
            var courier = new GameObject("Courier");
            player = courier.AddComponent<CharacterController>();
            player.center = new Vector3(0, 0.87f, 0);
            player.height = 1.74f;
            player.radius = 0.35f;
            player.stepOffset = 0.22f;
            player.minMoveDistance = 0;
            costume = art.BuildCourier(courier.transform, out boots);
            egg = art.BuildEgg(transform, GreenhouseArt.Position(GreenhouseLayout.Egg) + Vector3.up * 1.44f, 1);
            carriedEgg = art.BuildEgg(costume, new Vector3(0.39f, 1.06f, 0.33f), 0.64f);
            guardian = art.BuildGuardian(out guardEye);
        }

        private void CreateCameras()
        {
            mainCamera = new GameObject("Courtyard camera").AddComponent<Camera>();
            mainCamera.tag = "MainCamera";
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
            mainCamera.backgroundColor = RenderSettings.fogColor;
            mainCamera.fieldOfView = 63;
            mainCamera.nearClipPlane = 0.12f;
            mainCamera.farClipPlane = 80;

            rearFrame = new RenderTexture(320, 180, 16) { name = "Rear view" };
            rearCamera = new GameObject("Pursuit camera").AddComponent<Camera>();
            rearCamera.clearFlags = CameraClearFlags.SolidColor;
            rearCamera.backgroundColor = RenderSettings.fogColor;
            rearCamera.fieldOfView = 72;
            rearCamera.nearClipPlane = 0.15f;
            rearCamera.farClipPlane = 34;
            rearCamera.targetTexture = rearFrame;
            rearCamera.enabled = false;
        }

        private void ResetRun()
        {
            phase = Phase.Explore;
            player.enabled = false;
            player.transform.position = GreenhouseArt.Position(GreenhouseLayout.Home) + Vector3.up * 0.04f;
            player.enabled = true;
            costume.rotation = Quaternion.LookRotation(Vector3.back);
            guardian.position = GreenhouseArt.Position(GreenhouseLayout.Guardian);
            guardian.rotation = Quaternion.identity;
            guardEye.transform.localScale = new Vector3(0.52f, 0.12f, 0.06f);
            guardTarget = guardian.position;
            egg.gameObject.SetActive(true);
            carriedEgg.gameObject.SetActive(false);
            remaining = ChaseSeconds;
            forwardSpeed = 0;
            dashTime = 0;
            dashWait = 0;
            rearDelay = 0;
            nearEgg = false;
            orbitYaw = 180;
            pointerAxis = Vector2.zero;
            touchId = int.MinValue;
            jump = false;
            UpdateCamera(1);
        }

        private void Update()
        {
            PollControls();
            if (phase == Phase.Escaped || phase == Phase.Caught)
                return;

            float delta = Time.deltaTime;
            dashTime = Mathf.Max(0, dashTime - delta);
            dashWait = Mathf.Max(0, dashWait - delta);
            Walk(delta);
            if (phase == Phase.Explore)
            {
                nearEgg = FlatDistance(player.transform.position, egg.position) < 2.12f;
                eggBob += delta;
                Vector3 nest = GreenhouseArt.Position(GreenhouseLayout.Egg);
                egg.position = nest + Vector3.up * (1.44f + Mathf.Sin(eggBob * 2.5f) * 0.10f);
                egg.Rotate(Vector3.up, delta * 24, Space.World);
            }
            else
            {
                TickChase(delta);
            }
        }

        private void LateUpdate()
        {
            UpdateCamera(Time.deltaTime);
            if (phase == Phase.Chase)
                UpdateRearCamera(Time.deltaTime);
        }

        private void Walk(float delta)
        {
            Vector2 keys = new Vector2(
                (Held(KeyCode.D, KeyCode.RightArrow) ? 1 : 0) - (Held(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0),
                (Held(KeyCode.W, KeyCode.UpArrow) ? 1 : 0) - (Held(KeyCode.S, KeyCode.DownArrow) ? 1 : 0));
            Vector2 axes = Vector2.ClampMagnitude(keys.sqrMagnitude > 0 ? keys : pointerAxis, 1);
            float side = phase == Phase.Chase ? 1 : -1;
            Vector3 move = new Vector3(side * axes.x, 0, side * axes.y);
            float speed = dashTime > 0 ? 9.2f : 5.95f;
            if (player.isGrounded)
                forwardSpeed = jump ? 5.35f : -1.25f;
            else
                forwardSpeed -= 16.5f * delta;
            jump = false;
            player.Move((move * speed + Vector3.up * forwardSpeed) * delta);

            if (move.sqrMagnitude > 0.025f)
            {
                costume.rotation = Quaternion.Slerp(costume.rotation, Quaternion.LookRotation(move), 1 - Mathf.Exp(-15 * delta));
                stride += delta * (dashTime > 0 ? 22 : 15);
            }
            for (int i = 0; i < boots.Length; i++)
            {
                Vector3 foot = boots[i].localPosition;
                float target = move.sqrMagnitude > 0.025f ? Mathf.Sin(stride + i * Mathf.PI) * 0.16f : 0.06f;
                foot.z = Mathf.MoveTowards(foot.z, target, delta * 5);
                boots[i].localPosition = foot;
            }
        }

        private void TakeEgg()
        {
            if (phase != Phase.Explore || FlatDistance(player.transform.position, egg.position) >= 2.12f)
                return;

            phase = Phase.Chase;
            nearEgg = false;
            egg.gameObject.SetActive(false);
            carriedEgg.gameObject.SetActive(true);
            guardEye.transform.localScale = new Vector3(0.59f, 0.31f, 0.06f);
            waking = 0.65f;
            rearDelay = 0;
            guardTarget = guardian.position;
            remaining = ChaseSeconds;
            pointerAxis = Vector2.zero;
            touchId = int.MinValue;
        }

        private void TickChase(float delta)
        {
            Vector3 at = player.transform.position;
            if (FlatDistance(at, GreenhouseArt.Position(GreenhouseLayout.Home)) < 1.35f)
            {
                phase = Phase.Escaped;
                return;
            }

            remaining -= delta;
            if (remaining <= 0)
            {
                phase = Phase.Caught;
                return;
            }

            waking -= delta;
            if (waking > 0)
                return;

            Vector3 guardGround = new Vector3(guardian.position.x, 0, guardian.position.z);
            Vector3 playerGround = new Vector3(at.x, 0, at.z);
            if (Vector3.Distance(guardGround, playerGround) < 1.08f && at.y < 0.87f)
            {
                phase = Phase.Caught;
                return;
            }

            if ((guardGround - guardTarget).sqrMagnitude < 0.014f)
            {
                int from = CellAt(guardGround);
                int destination = CellAt(playerGround);
                int next = GreenhouseLayout.NextStep(from, destination);
                guardTarget = next == destination && next == from ? playerGround : GreenhouseArt.Position(next);
            }

            Vector3 difference = guardTarget - guardGround;
            Vector3 position = Vector3.MoveTowards(guardGround, guardTarget, 6.15f * delta);
            guardian.position = position + Vector3.up * (0.075f + Mathf.Sin(Time.time * 15) * 0.065f);
            if (difference.sqrMagnitude > 0.014f)
                guardian.rotation = Quaternion.Slerp(guardian.rotation, Quaternion.LookRotation(difference), 1 - Mathf.Exp(-11 * delta));
        }

        private void UpdateCamera(float delta)
        {
            float targetYaw = phase == Phase.Explore ? 180 : 0;
            orbitYaw = Mathf.LerpAngle(orbitYaw, targetYaw, 1 - Mathf.Exp(-5 * delta));
            Vector3 heading = Quaternion.Euler(0, orbitYaw, 0) * Vector3.forward;
            Vector3 focal = player.transform.position + Vector3.up * 1.25f;
            Vector3 target = focal - heading * 6.1f + Vector3.up * 3.35f;
            if (Physics.Linecast(focal, target, out RaycastHit hit, 1 << 8))
                target = hit.point + Vector3.up * 0.83f + heading * 0.25f;
            mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, target, 1 - Mathf.Exp(-11 * delta));
            mainCamera.transform.LookAt(focal + heading * 2.2f);
        }

        private void UpdateRearCamera(float delta)
        {
            rearDelay -= delta;
            if (rearDelay > 0)
                return;
            rearDelay = 0.125f;
            Vector3 at = player.transform.position;
            Vector3 direction = guardian.position - at;
            direction.y = 0;
            Vector3 offset = direction.normalized * Mathf.Min(1.05f, direction.magnitude * 0.32f);
            rearCamera.transform.position = at + offset + Vector3.up * 2.06f;
            rearCamera.transform.LookAt(guardian.position + Vector3.up * 1.44f);
            rearCamera.Render();
        }

        private static bool Held(KeyCode first, KeyCode second) => Input.GetKey(first) || Input.GetKey(second);

        private static int CellAt(Vector3 position)
        {
            int x = Mathf.Clamp(Mathf.RoundToInt(position.x / GreenhouseLayout.CellSize + (GreenhouseLayout.Width - 1) * 0.5f), 0, GreenhouseLayout.Width - 1);
            int z = Mathf.Clamp(Mathf.RoundToInt(position.z / GreenhouseLayout.CellSize + (GreenhouseLayout.Height - 1) * 0.5f), 0, GreenhouseLayout.Height - 1);
            return GreenhouseLayout.Index(x, z);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = b.y;
            return Vector3.Distance(a, b);
        }

        private static Vector2 InputPosition(Vector2 pixels) =>
            new Vector2(pixels.x * ReferenceWidth / Screen.width, (Screen.height - pixels.y) * ReferenceHeight / Screen.height);

        private void PollControls()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                ResetRun();
                return;
            }

            if (phase == Phase.Explore || phase == Phase.Chase)
            {
                if (Input.GetKeyDown(KeyCode.E))
                    TakeEgg();
                if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift))
                    Dash();
                if (Input.GetKeyDown(KeyCode.Space))
                    jump = true;
            }

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch touch = Input.GetTouch(i);
                Vector2 point = InputPosition(touch.position);
                if (touch.phase == TouchPhase.Began)
                    Press(touch.fingerId, point);
                else if (touch.fingerId == touchId)
                {
                    if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                        ReleasePointer();
                    else
                        Drag(point);
                }
            }

            Vector2 mouse = InputPosition(Input.mousePosition);
            if (Input.GetMouseButtonDown(0))
                Press(-1, mouse);
            else if (touchId == -1)
            {
                if (Input.GetMouseButton(0))
                    Drag(mouse);
                else
                    ReleasePointer();
            }
        }

        private void Press(int id, Vector2 point)
        {
            if (phase == Phase.Escaped || phase == Phase.Caught)
            {
                if (RestartRect.Contains(point))
                    ResetRun();
                return;
            }

            if (nearEgg && TakeRect.Contains(point))
                TakeEgg();
            else if (DashRect.Contains(point))
                Dash();
            else if (JumpRect.Contains(point))
                jump = true;
            else if (touchId == int.MinValue && Vector2.Distance(point, Stick) < 91)
            {
                touchId = id;
                Drag(point);
            }
        }

        private void Drag(Vector2 point)
        {
            Vector2 delta = point - Stick;
            pointerAxis = Vector2.ClampMagnitude(new Vector2(delta.x, -delta.y) / 58f, 1);
        }

        private void ReleasePointer()
        {
            touchId = int.MinValue;
            pointerAxis = Vector2.zero;
        }

        private void Dash()
        {
            if (dashWait > 0)
                return;
            dashTime = 0.66f;
            dashWait = 2.05f;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused)
                ReleasePointer();
        }

        private void OnGUI()
        {
            if (heading == null)
            {
                heading = Style(25);
                body = Style(21);
                small = Style(16);
            }
            Matrix4x4 previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(Screen.width / ReferenceWidth, Screen.height / ReferenceHeight, 1));
            Panel(new Rect(25, 21, 254, 77), Ink);
            Label(new Rect(43, 29, 219, 33), "알 들고 튀어!", heading, Gold);
            Label(new Rect(43, 66, 219, 23), "온실 탐험", small, Mint);

            Rect goal = new Rect(434, 23, 412, 57);
            Panel(goal, Ink);
            string objective = phase == Phase.Chase ? $"기지로 도망쳐요  ·  {Mathf.CeilToInt(remaining)}초" :
                nearEgg ? "물빛 알을 찾았어요" : "온실에서 물빛 알을 찾아요";
            Label(goal, objective, body, WarmWhite, true);

            if (phase == Phase.Chase)
            {
                Panel(new Rect(979, 22, 275, 181), Ink);
                Label(new Rect(992, 27, 246, 25), "후방  ·  수호자", small, Gold);
                GUI.DrawTexture(new Rect(988, 55, 256, 140), rearFrame, ScaleMode.StretchToFill);
            }

            if (phase == Phase.Explore || phase == Phase.Chase)
            {
                Disc(new Rect(Stick.x - 68, Stick.y - 68, 136, 136), new Color32(26, 51, 48, 190));
                Vector2 thumb = Stick + new Vector2(pointerAxis.x, -pointerAxis.y) * 36;
                Disc(new Rect(thumb.x - 25, thumb.y - 25, 50, 50), Mint);
                Label(new Rect(22, 667, 415, 30), "방향키 또는 손가락으로 이동", small, WarmWhite);
                if (nearEgg)
                    Action(TakeRect, "알 집기", Gold, Ink);
                Action(DashRect, dashWait > 0 ? $"질주 {dashWait:0.0}" : "질주", Ink, WarmWhite);
                Action(JumpRect, "점프", new Color32(66, 113, 93, 250), WarmWhite);
            }
            else
            {
                Panel(new Rect(404, 264, 472, 239), Ink);
                Label(new Rect(426, 291, 428, 48),
                    phase == Phase.Escaped ? "물빛 알을 지켰어요!" : "이번에는 놓쳤어요", heading, Gold, true);
                Label(new Rect(426, 350, 428, 31),
                    phase == Phase.Escaped ? "수호자를 따돌리고 기지로 돌아왔어요." : "갈림길에서 질주와 점프를 써 보세요.", small, WarmWhite, true);
                Action(RestartRect, "다시 달리기", Gold, Ink);
            }

            GUI.matrix = previous;
        }

        private GUIStyle Style(int size)
        {
            var style = new GUIStyle(GUI.skin.label) { fontSize = size };
            if (korean != null)
                style.font = korean;
            return style;
        }

        private static void Label(Rect area, string value, GUIStyle style, Color color, bool center = false)
        {
            style.normal.textColor = color;
            style.alignment = center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            GUI.Label(area, value, style);
        }

        private void Action(Rect area, string name, Color fill, Color text)
        {
            Panel(area, fill);
            Label(area, name, body, text, true);
        }

        private void Panel(Rect area, Color color) => Tint(area, rounded, color);
        private void Disc(Rect area, Color color) => Tint(area, disc, color);

        private static void Tint(Rect area, Texture2D mask, Color color)
        {
            Color previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(area, mask, ScaleMode.StretchToFill);
            GUI.color = previous;
        }

        private static Texture2D MakeMask(int size, bool circle)
        {
            var texture = new Texture2D(size, size, TextureFormat.ARGB32, false);
            var pixels = new Color32[size * size];
            float radius = circle ? size / 2f : 14;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0, Mathf.Abs(x + 0.5f - size / 2f) - (size / 2f - radius));
                    float dy = Mathf.Max(0, Mathf.Abs(y + 0.5f - size / 2f) - (size / 2f - radius));
                    byte alpha = (byte)(255 * Mathf.Clamp01(radius - Mathf.Sqrt(dx * dx + dy * dy)));
                    pixels[y * size + x] = new Color32(255, 255, 255, alpha);
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        private void OnDestroy()
        {
            if (rearFrame != null)
            {
                rearFrame.Release();
                Destroy(rearFrame);
            }
            if (disc != null)
                Destroy(disc);
            if (rounded != null)
                Destroy(rounded);
            art?.Release();
        }
    }
}
