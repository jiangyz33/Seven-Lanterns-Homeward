// Deliberately limited headless substitutes. These are not Unity, Udon, ClientSim,
// VR tracking, physics, transport, or VRChat persistence validation.
// Network events invoke the ACTUAL runtime methods, changing the local execution
// context to the registered owner and preserving the original calling player.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using VRC.SDKBase;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.Field)] public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string text) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string text) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class SerializeField : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class AddComponentMenu : Attribute { public AddComponentMenu(string text) { } }
    public class Object { public string name; }
    public class Component : Object
    {
        internal GameObject attached;
        public GameObject gameObject { get { if (attached == null) attached = new GameObject(GetType().Name); return attached; } }
        public Transform transform { get { return gameObject.transform; } }
        public T GetComponent<T>() where T : Component { return gameObject.GetComponent<T>(); }
        public T GetComponentInParent<T>() where T : Component { return gameObject.GetComponent<T>(); }
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }
    public class GameObject : Object
    {
        private readonly Dictionary<Type, Component> components = new Dictionary<Type, Component>();
        public bool activeSelf = true;
        public bool activeInHierarchy { get { return activeSelf; } }
        public readonly Transform transform;
        public GameObject(string value = "GameObject") { name = value; transform = new Transform(); transform.attached = this; }
        public void SetActive(bool value) { activeSelf = value; }
        public T AddComponent<T>() where T : Component, new() { var component = new T(); component.attached = this; components[typeof(T)] = component; return component; }
        public T GetComponent<T>() where T : Component { return components.TryGetValue(typeof(T), out Component value) ? (T)value : null; }
    }
    public class Transform : Component
    {
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public Vector3 localScale = Vector3.one;
        public Transform parent;
        public Vector3 forward { get { return rotation * Vector3.forward; } }
        public Vector3 right { get { return rotation * Vector3.right; } }
        public Vector3 up { get { return rotation * Vector3.up; } }
        // A transform that belongs to no object yet stands for a fresh one, as a scene transform would.
        public GameObject gameObject { get { if (attached == null) { attached = new GameObject("Transform"); } return attached; } }
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
        // The test objects keep no children: nothing is found by name, as the runtime must stand when a part is missing.
        public Transform Find(string name) { return null; }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero { get { return new Vector3(0, 0, 0); } }
        public static Vector3 one { get { return new Vector3(1, 1, 1); } }
        public static Vector3 forward { get { return new Vector3(0, 0, 1); } }
        public static Vector3 back { get { return new Vector3(0, 0, -1); } }
        public static Vector3 right { get { return new Vector3(1, 0, 0); } }
        public static Vector3 up { get { return new Vector3(0, 1, 0); } }
        public float sqrMagnitude { get { return x * x + y * y + z * z; } }
        public float magnitude { get { return (float)Math.Sqrt(sqrMagnitude); } }
        public Vector3 normalized { get { float length = magnitude; return length > 0.000001f ? this / length : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); }
        public static Vector3 operator -(Vector3 a) { return new Vector3(-a.x, -a.y, -a.z); }
        public static Vector3 operator *(Vector3 a, float b) { return new Vector3(a.x * b, a.y * b, a.z * b); }
        public static Vector3 operator *(float b, Vector3 a) { return a * b; }
        public static Vector3 operator /(Vector3 a, float b) { return new Vector3(a.x / b, a.y / b, a.z / b); }
        public static float Distance(Vector3 a, Vector3 b) { return (a - b).magnitude; }
        public static float Dot(Vector3 a, Vector3 b) { return a.x * b.x + a.y * b.y + a.z * b.z; }
        public static float Angle(Vector3 a, Vector3 b) { double denominator = a.magnitude * b.magnitude; return denominator < 1e-12 ? 0 : (float)(Math.Acos(Math.Clamp(Dot(a, b) / denominator, -1, 1)) * 180 / Math.PI); }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a + (b - a) * Mathf.Clamp01(t); }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x); }
        public static Vector3 MoveTowards(Vector3 a, Vector3 b, float delta) { Vector3 d = b - a; return d.magnitude <= delta ? b : a + d.normalized * delta; }
        public override string ToString() { return "(" + x + "," + y + "," + z + ")"; }
        public string ToString(string format) { return "(" + x.ToString(format) + "," + y.ToString(format) + "," + z.ToString(format) + ")"; }
    }
    public struct Quaternion
    {
        private System.Numerics.Quaternion value;
        private Quaternion(System.Numerics.Quaternion q) { value = q; }
        public static Quaternion identity { get { return new Quaternion(System.Numerics.Quaternion.Identity); } }
        public static Quaternion Euler(float x, float y, float z) { return new Quaternion(System.Numerics.Quaternion.CreateFromYawPitchRoll(y * Mathf.Deg2Rad, x * Mathf.Deg2Rad, z * Mathf.Deg2Rad)); }
        // As Unity's: the turn that carries +Z onto `forward`, by yaw and pitch and no roll. A forward that tips
        // makes a turn that tips, so a test can tell a line that turns only about the upright from one that does not.
        public static Quaternion LookRotation(Vector3 forward)
        {
            if (forward.sqrMagnitude < 0.000001f) return identity;
            Vector3 f = forward.normalized;
            return Euler(-(float)Math.Asin(Math.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg, (float)Math.Atan2(f.x, f.z) * Mathf.Rad2Deg, 0f);
        }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return new Quaternion(System.Numerics.Quaternion.Slerp(a.value, b.value, Mathf.Clamp01(t))); }
        public static Quaternion operator *(Quaternion a, Quaternion b) { return new Quaternion(a.value * b.value); }
        public static Vector3 operator *(Quaternion q, Vector3 v) { var p = System.Numerics.Vector3.Transform(new System.Numerics.Vector3(v.x, v.y, v.z), q.value); return new Vector3(p.X, p.Y, p.Z); }
    }
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI;
        public static float Clamp(float x, float min, float max) { return Math.Clamp(x, min, max); }
        public static int Clamp(int x, int min, int max) { return Math.Clamp(x, min, max); }
        public static float Clamp01(float x) { return Clamp(x, 0, 1); }
        public static float Min(float a, float b) { return Math.Min(a, b); }
        public static int Min(int a, int b) { return Math.Min(a, b); }
        public static float Max(float a, float b) { return Math.Max(a, b); }
        public static int Max(int a, int b) { return Math.Max(a, b); }
        public static float Abs(float x) { return Math.Abs(x); }
        public static int Abs(int x) { return Math.Abs(x); }
        public static float Sin(float x) { return (float)Math.Sin(x); }
        public static float Cos(float x) { return (float)Math.Cos(x); }
        public static float Tan(float x) { return (float)Math.Tan(x); }
        public static float Sqrt(float x) { return (float)Math.Sqrt(x); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * Clamp01(t); }
        public static int CeilToInt(float x) { return (int)Math.Ceiling(x); }
        public static int FloorToInt(float x) { return (int)Math.Floor(x); }
        public static int RoundToInt(float x) { return (int)Math.Round(x); }
    }
    public static class Time { public static float time; public static float deltaTime; }
    public static class Random
    {
        private static System.Random random = new System.Random(8719);
        public static int Range(int min, int max) { return random.Next(min, max); }
        public static float Range(float min, float max) { return min + (float)random.NextDouble() * (max - min); }
    }
    public static class Debug
    {
        public static void Log(object text) { HeadlessWorld.Logs.Add(Convert.ToString(text)); }
        public static void LogWarning(object text) { HeadlessWorld.Logs.Add("Warning: " + text); }
        public static void LogError(object text) { HeadlessWorld.Logs.Add("Error: " + text); }
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return new Color(1, 1, 1); } }
        public static Color red { get { return new Color(1, 0, 0); } }
        public static Color yellow { get { return new Color(1, 1, 0); } }
        public static Color green { get { return new Color(0, 1, 0); } }
        public static Color cyan { get { return new Color(0, 1, 1); } }
        public static Color Lerp(Color a, Color b, float t) { t = Mathf.Clamp01(t); return new Color(a.r + (b.r-a.r)*t, a.g+(b.g-a.g)*t, a.b+(b.b-a.b)*t, a.a+(b.a-a.a)*t); }
    }
    public class Material : Object { public Color color; public float emission; public readonly System.Collections.Generic.Dictionary<string, float> floats = new System.Collections.Generic.Dictionary<string, float>(); public void SetColor(string property, Color value) { color = value; } public void SetFloat(string property, float value) { floats[property] = value; emission = value; } public float GetFloat(string property) { return floats.TryGetValue(property, out float value) ? value : 0f; } }
    public class Light : Behaviour { public Color color; public float intensity; public float range; }
    public static class RenderSettings { public static Color fogColor, ambientSkyColor, ambientEquatorColor, ambientGroundColor; public static float fogDensity; }
    public class Renderer : Component { public bool enabled; public Material material = new Material(); public Material sharedMaterial = new Material(); }
    public class Mesh : Object { public Mesh(string value = "mesh") { name = value; } }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class MeshRenderer : Renderer { }
    public class LineRenderer : Renderer { public int positionCount; public float widthMultiplier; public float startWidth, endWidth; public Color startColor, endColor; public Vector3[] positions = new Vector3[16]; public void SetPosition(int index, Vector3 position) { if (index >= 0 && index < positions.Length) positions[index] = position; } public Vector3 GetPosition(int index) { return index >= 0 && index < positions.Length ? positions[index] : Vector3.zero; } }
    public class Collider : Component { public bool enabled = true; public bool isTrigger; public Bounds bounds; }
    // A box in the world as Unity reports a collider's: its centre and size, and how far a point lies off it (0 within).
    public struct Bounds
    {
        public Vector3 center, size;
        public float SqrDistance(Vector3 point)
        {
            Vector3 half = size * 0.5f, off = point - center;
            float x = Mathf.Max(Mathf.Abs(off.x) - half.x, 0f), y = Mathf.Max(Mathf.Abs(off.y) - half.y, 0f), z = Mathf.Max(Mathf.Abs(off.z) - half.z, 0f);
            return x * x + y * y + z * z;
        }
    }
    public class ParticleSystem : Component
    {
        public bool isPlaying; public int emitted;
        public bool isEmitting { get { return isPlaying; } }
        public void Play() { isPlaying = true; }
        public void Stop() { isPlaying = false; }
        public void Emit(int count) { emitted += count; }
        public struct MainModule { public MinMaxGradient startColor; }
        public struct MinMaxGradient { public Color color; public MinMaxGradient(Color value) { color = value; } public static implicit operator MinMaxGradient(Color value) { return new MinMaxGradient(value); } }
        public MainModule main;
    }
    public class Rigidbody : Component { public Vector3 velocity; public Vector3 angularVelocity; }
    public class AudioClip : Object { public AudioClip(string value = "clip") { name = value; } }
    // Records what a behaviour asks the player to hear; no audio exists here.
    public class AudioSource : Behaviour
    {
        public readonly List<string> Played = new List<string>();
        public void Play() { Played.Add("Play"); }
        public void Stop() { Played.Add("Stop"); }
        public void PlayOneShot(AudioClip clip, float volume = 1f) { Played.Add((clip != null ? clip.name : "null") + "@" + volume.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture)); }
    }
    public class Animator : Behaviour { public void SetBool(string key, bool value) { } public void SetInteger(string key, int value) { } public void SetTrigger(string key) { } }
    public enum KeyCode { None, E, Q, R, F, G, H, J, K, L, B, V, C, Tab, Alpha1, Alpha2, Alpha3, Space, LeftShift, Mouse0, Mouse1 }
    public static class Input
    {
        // A test presses a key by adding it here; it is reported once, as Unity reports an edge.
        public static readonly System.Collections.Generic.HashSet<KeyCode> KeysDown = new System.Collections.Generic.HashSet<KeyCode>();
        public static bool GetKeyDown(KeyCode key) { return KeysDown.Remove(key); }
        public static bool GetKeyUp(KeyCode key) { return false; }
        public static bool GetKey(KeyCode key) { return false; }
        // A test presses the left button directly by setting these; each is reported once, as Unity reports an edge.
        public static bool MouseDownQueued, MouseUpQueued;
        public static bool GetMouseButtonDown(int button) { bool value = MouseDownQueued; MouseDownQueued = false; return value; }
        public static bool GetMouseButtonUp(int button) { bool value = MouseUpQueued; MouseUpQueued = false; return value; }
        // The right button as a test holds it; read like a held key, not an edge.
        public static bool RightHeld;
        public static bool GetMouseButton(int button) { return button == 1 && RightHeld; }
    }
    public enum QueryTriggerInteraction { UseGlobal, Ignore, Collide }
    public struct RaycastHit { public Collider collider; public float distance; public Vector3 point; public Transform transform { get { return collider?.transform; } } }
    public struct LayerMask { public int value; public static implicit operator LayerMask(int value) { return new LayerMask { value = value }; } public static implicit operator int(LayerMask value) { return value.value; } }
    public static class Physics
    {
        public static Func<Vector3, Vector3, bool> LinecastResult;
        public static bool Linecast(Vector3 a, Vector3 b, int mask, QueryTriggerInteraction trigger) { return LinecastResult?.Invoke(a, b) ?? false; }
        // No real collisions are simulated. A test must explicitly provide hits.
        public static Func<Vector3, Vector3, float, RaycastHit?> RaycastResult;
        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hit, float maxDistance) { var value = RaycastResult?.Invoke(origin, direction, maxDistance); hit = value ?? default; return value.HasValue; }
        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hit, float maxDistance, int mask, QueryTriggerInteraction trigger) { return Raycast(origin, direction, out hit, maxDistance); }
        // Several hits at once, nearest or not, as a test lays them out; one of them may name a collider that is gone.
        public static Func<Vector3, Vector3, float, RaycastHit[]> RaycastAllResult;
        public static RaycastHit[] RaycastAll(Vector3 origin, Vector3 direction, float maxDistance, int mask, QueryTriggerInteraction trigger)
        {
            RaycastHit[] laid = RaycastAllResult?.Invoke(origin, direction, maxDistance);
            if (laid != null) return laid;
            RaycastHit? value = RaycastResult?.Invoke(origin, direction, maxDistance);
            return value.HasValue ? new[] { value.Value } : new RaycastHit[0];
        }
        // What a thin capsule from one point to another lies in, as a test lays it out; one of them may be gone.
        public static Func<Vector3, Vector3, float, Collider[]> OverlapResult;
        public static int OverlapCapsuleNonAlloc(Vector3 point0, Vector3 point1, float radius, Collider[] results, int mask, QueryTriggerInteraction trigger)
        {
            Collider[] met = OverlapResult?.Invoke(point0, point1, radius);
            return Lay(met, results);
        }
        // What a sphere about a point takes in, as a test lays it out.
        public static Func<Vector3, float, Collider[]> OverlapSphereResult;
        public static int OverlapSphereNonAlloc(Vector3 centre, float radius, Collider[] results, int mask, QueryTriggerInteraction trigger)
        {
            Collider[] met = OverlapSphereResult?.Invoke(centre, radius);
            return Lay(met, results);
        }
        private static int Lay(Collider[] met, Collider[] results)
        {
            if (met == null) return 0;
            int count = Math.Min(met.Length, results.Length);
            for (int i = 0; i < count; i++) results[i] = met[i];
            return count;
        }
    }
}
namespace UnityEngine
{
    public class Sprite : Object { public Sprite(string value = "sprite") { name = value; } }
}
namespace UnityEngine.UI
{
    // What Text and Image share: the colour, and the material, which when null is the default one of the kind.
    public class Graphic : UnityEngine.Behaviour { public UnityEngine.Color color; public UnityEngine.Material material; }
    public class Text : Graphic { public string text = ""; }
    public class Image : Graphic { public float fillAmount; public UnityEngine.Sprite sprite; }
}
namespace VRC.Udon.Common.Interfaces { public enum NetworkEventTarget { All, Owner, Others, Self } }
namespace VRC.Udon.Common
{
    public struct SerializationResult { public bool success; public int byteCount; public SerializationResult(bool success, int byteCount) { this.success = success; this.byteCount = byteCount; } }
    public enum HandType { LEFT, RIGHT }
    // What an input event carries: the new value and the controller that sent it.
    public struct UdonInputEventArgs
    {
        public bool value;
        // An axis reports a float, as a stick does: the whole of it is kept, and `value` is whether it is off its rest.
        public float axis;
        public HandType handType;
        public UdonInputEventArgs(bool value, HandType handType) { this.value = value; this.axis = value ? 1f : 0f; this.handType = handType; }
        public UdonInputEventArgs(float value, HandType handType) { this.axis = value; this.value = value != 0f; this.handType = handType; }
    }
}
namespace UdonSharp
{
    public enum BehaviourSyncMode { None, Manual, Continuous, NoVariableSync, Any }
    [AttributeUsage(AttributeTargets.Class)] public sealed class UdonBehaviourSyncModeAttribute : Attribute { public UdonBehaviourSyncModeAttribute(BehaviourSyncMode mode) { } }
    [AttributeUsage(AttributeTargets.Field)] public sealed class UdonSyncedAttribute : Attribute { }
    public class UdonSharpBehaviour : UnityEngine.MonoBehaviour
    {
        public virtual void Interact() { }
        public virtual void OnPlayerTriggerEnter(VRCPlayerApi player) { }
        public virtual void OnPlayerJoined(VRCPlayerApi player) { }
        public virtual void OnPlayerLeft(VRCPlayerApi player) { }
        public virtual void OnPlayerRestored(VRCPlayerApi player) { }
        public virtual void OnPlayerRespawn(VRCPlayerApi player) { }
        public virtual void OnOwnershipTransferred(VRCPlayerApi player) { }
        public virtual void OnDeserialization() { }
        public virtual void OnPreSerialization() { }
        public virtual void OnPostSerialization(VRC.Udon.Common.SerializationResult result) { }
        public virtual void OnPickup() { }
        public virtual void OnDrop() { }
        public virtual void OnPickupUseDown() { }
        public virtual void OnPickupUseUp() { }
        public virtual void InputUse(bool value, VRC.Udon.Common.UdonInputEventArgs args) { }
        public virtual void InputDrop(bool value, VRC.Udon.Common.UdonInputEventArgs args) { }
        public virtual void InputJump(bool value, VRC.Udon.Common.UdonInputEventArgs args) { }
        public virtual void InputMoveHorizontal(float value, VRC.Udon.Common.UdonInputEventArgs args) { }
        public virtual void InputMoveVertical(float value, VRC.Udon.Common.UdonInputEventArgs args) { }
        public virtual void InputLookHorizontal(float value, VRC.Udon.Common.UdonInputEventArgs args) { }
        public virtual void InputLookVertical(float value, VRC.Udon.Common.UdonInputEventArgs args) { }
        public void RequestSerialization()
        {
            if (!Networking.IsOwner(gameObject)) { HeadlessWorld.RejectedSerializations++; return; }
            HeadlessWorld.SerializationRequests++;
            OnPreSerialization();
            bool success = !HeadlessWorld.FailNextSerialization;
            HeadlessWorld.FailNextSerialization = false;
            OnPostSerialization(new VRC.Udon.Common.SerializationResult(success, success ? 1 : 0));
        }
        public void SendCustomEvent(string name) { HeadlessWorld.Invoke(this, name); }
        public void SendCustomEventDelayedSeconds(string name, float seconds) { HeadlessWorld.Schedule(this, name, seconds); }
        public void SendCustomEventDelayedFrames(string name, int frames) { HeadlessWorld.Schedule(this, name, frames / 60d); }
        public void SendCustomNetworkEvent(VRC.Udon.Common.Interfaces.NetworkEventTarget target, string name) { VRC.SDK3.UdonNetworkCalling.NetworkCalling.SendCustomNetworkEvent(this, target, name); }
    }
}
namespace VRC.SDKBase
{
    public class VRCPlayerApi
    {
        public int playerId;
        public string displayName;
        public bool isMaster;
        public bool isLocal { get { return ReferenceEquals(this, Networking.LocalPlayer); } }
        public bool valid = true;
        public bool inVR;
        public Vector3 Position;
        public Quaternion Rotation = Quaternion.identity;
        public int TeleportCount;
        public enum TrackingDataType { Head, LeftHand, RightHand, Origin, AvatarRoot }
        public struct TrackingData { public Vector3 position; public Quaternion rotation; }
        public TrackingData[] Tracking = new TrackingData[5];
        public bool[] HasTracking = new bool[5];
        public Vector3 GetPosition() { return Position; }
        public Quaternion GetRotation() { return Rotation; }
        public TrackingData GetTrackingData(TrackingDataType type)
        { return HasTracking[(int)type] ? Tracking[(int)type] : new TrackingData { position = Position + Vector3.up * 1.6f, rotation = Rotation }; }
        public void SetTrackingData(TrackingDataType type, Vector3 position, Quaternion rotation)
        { Tracking[(int)type] = new TrackingData { position = position, rotation = rotation }; HasTracking[(int)type] = true; }
        public void ClearTrackingData(TrackingDataType type) { HasTracking[(int)type] = false; }
        public bool IsUserInVR() { return inVR; }
        public void TeleportTo(Vector3 p, Quaternion q) { if (!isLocal) throw new InvalidOperationException("Runtime attempted to teleport remote player"); Position = p; Rotation = q; TeleportCount++; }
        public Vector3 GetVelocity() { return Vector3.zero; }
        // How far the player is carried by a velocity set on them: one physics step of a fiftieth of a second, as
        // ClientSim carries it. Nothing else here simulates locomotion.
        public int VelocitySets;
        public void SetVelocity(Vector3 velocity)
        {
            if (!isLocal) throw new InvalidOperationException("Runtime set velocity on a remote player");
            Position = Position + velocity * .02f; VelocitySets++;
        }
        // VRChat's own defaults: a walk of 2 m/s, a strafe of 2 and a run of 4. A world may raise or lower them for the
        // local player only.
        public float WalkSpeed = 2f, RunSpeed = 4f, StrafeSpeed = 2f;
        public float GetWalkSpeed() { return WalkSpeed; }
        public float GetRunSpeed() { return RunSpeed; }
        public float GetStrafeSpeed() { return StrafeSpeed; }
        public void SetWalkSpeed(float speed) { if (!isLocal) throw new InvalidOperationException("Runtime set walk speed of a remote player"); WalkSpeed = speed; }
        public void SetRunSpeed(float speed) { if (!isLocal) throw new InvalidOperationException("Runtime set run speed of a remote player"); RunSpeed = speed; }
        public void SetStrafeSpeed(float speed) { if (!isLocal) throw new InvalidOperationException("Runtime set strafe speed of a remote player"); StrafeSpeed = speed; }
        // Records controller pulses instead of playing them: who, which hand, how long, how strong.
        public void PlayHapticEventInHand(VRC_Pickup.PickupHand hand, float duration, float amplitude, float frequency)
        {
            HeadlessWorld.Pulses.Add(playerId.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + hand + " " + duration.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " " + amplitude.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture));
        }
        public static VRCPlayerApi GetPlayerById(int id) { return HeadlessWorld.Players.TryGetValue(id, out VRCPlayerApi player) && player.valid ? player : null; }
        public static int GetPlayerCount() { return HeadlessWorld.Players.Values.Count(p => p.valid); }
        public static void GetPlayers(VRCPlayerApi[] players) { var all = HeadlessWorld.Players.Values.Where(p => p.valid).ToArray(); Array.Copy(all, players, Math.Min(all.Length, players.Length)); }
    }
    public class VRC_Pickup : UnityEngine.Behaviour
    {
        public enum PickupOrientation { Any, Grip, Gun }
        public enum AutoHoldMode { AutoDetect, Sometimes, Yes, No }
        public enum PickupHand { None, Left, Right }
        public bool pickupable;
        public bool IsHeld; public VRCPlayerApi currentPlayer; public PickupHand currentHand; public void Drop() { IsHeld = false; currentPlayer = null; currentHand = PickupHand.None; }
    }
    public static class Utilities { public static bool IsValid(object value) { return value != null && (!(value is VRCPlayerApi player) || player.valid); } }
    public static class Networking
    {
        public static VRCPlayerApi LocalPlayer;
        public static bool IsClogged;
        public static bool IsMaster { get { return LocalPlayer != null && LocalPlayer.isMaster; } }
        public static bool IsOwner(GameObject value) { return ReferenceEquals(LocalPlayer, GetOwner(value)); }
        public static bool IsOwner(VRCPlayerApi player, GameObject value) { return ReferenceEquals(player, GetOwner(value)); }
        public static VRCPlayerApi GetOwner(GameObject value) { return HeadlessWorld.Owners.TryGetValue(value, out VRCPlayerApi owner) ? owner : HeadlessWorld.Players.Values.FirstOrDefault(p => p.valid); }
        public static void SetOwner(VRCPlayerApi player, GameObject value) { HeadlessWorld.Owners[value] = player; }
        // Like the client hands it out: a signed 32-bit counter of milliseconds, in seconds. It is negative for weeks
        // at a time and wraps from its largest value to its smallest; HeadlessWorld.Now is the true elapsed time.
        public static double GetServerTimeInSeconds()
        {
            long elapsed = (long)System.Math.Round(HeadlessWorld.Now * 1000.0);
            unchecked { int milliseconds = (int)(uint)elapsed; return milliseconds / 1000.0; }
        }
    }
}
namespace VRC.SDK3.Components
{
    public class VRCPickup : VRC.SDKBase.VRC_Pickup { }
    public class VRCStation : UnityEngine.Behaviour { public void UseStation(VRCPlayerApi player) { } public void ExitStation(VRCPlayerApi player) { } }
}
namespace VRC.SDK3.UdonNetworkCalling
{
    [AttributeUsage(AttributeTargets.Method)] public sealed class NetworkCallableAttribute : Attribute { public NetworkCallableAttribute(int maxEventsPerSecond = 5) { } }
    public static class NetworkCalling
    {
        public static VRCPlayerApi CallingPlayer { get; internal set; }
        public static bool InNetworkCall { get; internal set; }
        public static void SendCustomNetworkEvent(UdonSharp.UdonSharpBehaviour behaviour, VRC.Udon.Common.Interfaces.NetworkEventTarget target, string name, params object[] arguments)
        {
            if (target != VRC.Udon.Common.Interfaces.NetworkEventTarget.Owner) throw new NotSupportedException("Headless transport models only Owner-target RPCs; add explicit behavior before using another target.");
            VRCPlayerApi sender = Networking.LocalPlayer;
            VRCPlayerApi owner = Networking.GetOwner(behaviour.gameObject);
            HeadlessWorld.Deliver(behaviour, sender, owner, name, arguments);
        }
    }
}
namespace VRC.SDK3.Persistence
{
    public static class PlayerData
    {
        public static readonly Dictionary<(int, string), string> Strings = new Dictionary<(int, string), string>();
        public static bool TryGetString(VRCPlayerApi player, string key, out string value)
        {
            RequireRestored(player);
            HeadlessWorld.PersistenceReads++;
            return Strings.TryGetValue((player.playerId, key), out value);
        }
        public static void SetString(string key, string value)
        {
            RequireRestored(Networking.LocalPlayer);
            HeadlessWorld.PersistenceWrites++;
            Strings[(Networking.LocalPlayer.playerId, key)] = value;
        }
        public static bool TryGetInt(VRCPlayerApi player, string key, out int value)
        {
            RequireRestored(player);
            HeadlessWorld.PersistenceReads++;
            return HeadlessWorld.Data.TryGetValue((player.playerId, key), out value);
        }
        public static void SetInt(string key, int value)
        {
            RequireRestored(Networking.LocalPlayer);
            HeadlessWorld.PersistenceWrites++;
            HeadlessWorld.Data[(Networking.LocalPlayer.playerId, key)] = value;
        }
        private static void RequireRestored(VRCPlayerApi player)
        {
            if (!Utilities.IsValid(player) || !HeadlessWorld.Restored.Contains(player.playerId))
                throw new InvalidOperationException("PlayerData access before the local OnPlayerRestored boundary");
        }
    }
}
internal static class HeadlessWorld
{
    public static readonly Dictionary<int, VRCPlayerApi> Players = new Dictionary<int, VRCPlayerApi>();
    public static readonly Dictionary<GameObject, VRCPlayerApi> Owners = new Dictionary<GameObject, VRCPlayerApi>();
    public static readonly Dictionary<(int, string), int> Data = new Dictionary<(int, string), int>();
    public static readonly HashSet<int> Restored = new HashSet<int>();
    public static readonly List<string> Logs = new List<string>();
    public static readonly List<string> Pulses = new List<string>();
    private static readonly List<(double due, UdonSharp.UdonSharpBehaviour target, string method, VRCPlayerApi client)> Scheduled = new List<(double, UdonSharp.UdonSharpBehaviour, string, VRCPlayerApi)>();
    public static double Now = 100;
    // Unity's own clock, kept apart from the server counter so that a negative or huge counter cannot blur it.
    public static double Utime = 100;
    public static int PersistenceReads, PersistenceWrites, SerializationRequests, RejectedSerializations, DeliveredCalls;
    public static bool FailNextSerialization;
    public static void Reset()
    {
        Players.Clear(); Owners.Clear(); Data.Clear(); Restored.Clear(); Logs.Clear(); Pulses.Clear(); Scheduled.Clear();
        Now = 100; Utime = 100; Time.time = 100; Time.deltaTime = 0;
        PersistenceReads = PersistenceWrites = SerializationRequests = RejectedSerializations = DeliveredCalls = 0;
        FailNextSerialization = false; Networking.LocalPlayer = null; Networking.IsClogged = false;
        VRC.SDK3.UdonNetworkCalling.NetworkCalling.CallingPlayer = null;
        VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall = false;
        Physics.RaycastResult = null; Physics.RaycastAllResult = null; Physics.LinecastResult = null; Physics.OverlapResult = null; Physics.OverlapSphereResult = null;
        Input.MouseDownQueued = false; Input.MouseUpQueued = false; Input.RightHeld = false; Input.KeysDown.Clear();
        VRC.SDK3.Persistence.PlayerData.Strings.Clear();
    }
    public static VRCPlayerApi AddPlayer(int id)
    {
        var player = new VRCPlayerApi { playerId = id, displayName = "Verifier " + id, isMaster = Players.Count == 0 };
        Players.Add(id, player); if (Networking.LocalPlayer == null) Networking.LocalPlayer = player; return player;
    }
    public static void Invoke(object target, string method, params object[] arguments)
    {
        MethodInfo member = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (member == null) return; // Unity silently ignores absent lifecycle messages.
        try { member.Invoke(target, arguments); }
        catch (TargetInvocationException error) { throw error.InnerException ?? error; }
    }
    public static void Deliver(UdonSharp.UdonSharpBehaviour target, VRCPlayerApi sender, VRCPlayerApi owner, string method, params object[] arguments)
    {
        MethodInfo member = target.GetType().GetMethod(method, BindingFlags.Public | BindingFlags.Instance);
        if (member == null || member.GetCustomAttribute<VRC.SDK3.UdonNetworkCalling.NetworkCallableAttribute>() == null)
            throw new InvalidOperationException("RPC is not marked NetworkCallable: " + method);
        var originalLocal = Networking.LocalPlayer;
        var originalCaller = VRC.SDK3.UdonNetworkCalling.NetworkCalling.CallingPlayer;
        bool originalInCall = VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall;
        Networking.LocalPlayer = owner;
        VRC.SDK3.UdonNetworkCalling.NetworkCalling.CallingPlayer = sender;
        VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall = true;
        DeliveredCalls++;
        try { Invoke(target, method, arguments); }
        finally
        {
            Networking.LocalPlayer = originalLocal;
            VRC.SDK3.UdonNetworkCalling.NetworkCalling.CallingPlayer = originalCaller;
            VRC.SDK3.UdonNetworkCalling.NetworkCalling.InNetworkCall = originalInCall;
        }
    }
    public static void Schedule(UdonSharp.UdonSharpBehaviour target, string name, double seconds) { Scheduled.Add((Utime + Math.Max(seconds, 1d / 120), target, name, Networking.LocalPlayer)); }
    public static void Advance(double seconds)
    {
        Now += seconds; Utime += seconds; Time.time = (float)Utime; Time.deltaTime = (float)seconds;
        var due = Scheduled.Where(item => item.due <= Utime).ToArray();
        foreach (var item in due)
        {
            Scheduled.Remove(item); var original = Networking.LocalPlayer;
            Networking.LocalPlayer = item.client;
            try { Invoke(item.target, item.method); } finally { Networking.LocalPlayer = original; }
        }
    }
    public static void CopySyncedFields(object source, object target)
    {
        foreach (FieldInfo field in source.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))
        {
            if (field.GetCustomAttribute<UdonSharp.UdonSyncedAttribute>() == null) continue;
            object value = field.GetValue(source); field.SetValue(target, value is Array array ? array.Clone() : value);
        }
    }
}
