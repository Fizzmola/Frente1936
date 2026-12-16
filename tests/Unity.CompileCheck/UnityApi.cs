// Firmas mínimas de la API pública de Unity que usa game/. Sin implementación.
using System;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object o) { }
        public static implicit operator bool(Object o) { return o != null; }
    }
    public class Component : Object
    {
        public GameObject gameObject { get { return null; } }
        public Transform transform { get { return null; } }
        public T GetComponent<T>() { return default(T); }
    }
    public class Behaviour : Component { public bool enabled { get; set; } }
    public class MonoBehaviour : Behaviour { }
    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public Transform transform { get { return null; } }
        public string tag { get; set; }
        public bool activeSelf { get { return true; } }
        public void SetActive(bool value) { }
        public T AddComponent<T>() where T : Component { return null; }
        public T GetComponent<T>() { return default(T); }
        public T[] GetComponentsInChildren<T>(bool includeInactive) { return null; }
        public static GameObject CreatePrimitive(PrimitiveType type) { return null; }
    }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public class Transform : Component
    {
        public Vector3 position { get; set; }
        public Vector3 localPosition { get; set; }
        public Vector3 localScale { get; set; }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public void SetParent(Transform p) { }
        public void SetParent(Transform p, bool worldPositionStays) { }
    }
    public class Collider : Component { }
    public class Material : Object
    {
        public Material(Material source) { }
        public Color color { get; set; }
        public bool enableInstancing { get; set; }
    }
    public class Renderer : Component
    {
        public bool enabled { get; set; }
        public Material sharedMaterial { get; set; }
        public Rendering.ShadowCastingMode shadowCastingMode { get; set; }
    }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public sealed class Light : Behaviour
    {
        public LightType type { get; set; }
        public Color color { get; set; }
        public float intensity { get; set; }
        public LightShadows shadows { get; set; }
    }
    public enum FogMode { Linear = 1, Exponential }
    public sealed class RenderSettings : Object
    {
        public static Color ambientLight { get; set; }
        public static bool fog { get; set; }
        public static Color fogColor { get; set; }
        public static FogMode fogMode { get; set; }
        public static float fogStartDistance { get; set; }
        public static float fogEndDistance { get; set; }
    }
    public enum CameraClearFlags { Skybox = 1, SolidColor = 2 }
    public sealed class Camera : Behaviour
    {
        public static Camera main { get { return null; } }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public float fieldOfView { get; set; }
        public Vector3 WorldToScreenPoint(Vector3 p) { return p; }
        public CameraClearFlags clearFlags { get; set; }
        public Color backgroundColor { get; set; }
    }
    public sealed class AudioListener : Behaviour { public static float volume { get; set; } }
    public enum AudioRolloffMode { Logarithmic, Linear, Custom }
    public sealed class AudioClip : Object
    {
        public static AudioClip Create(string name, int lengthSamples, int channels, int frequency, bool stream) { return null; }
        public bool SetData(float[] data, int offsetSamples) { return true; }
    }
    public sealed class AudioSource : Behaviour
    {
        public AudioClip clip { get; set; }
        public bool playOnAwake { get; set; }
        public float spatialBlend { get; set; }
        public AudioRolloffMode rolloffMode { get; set; }
        public float minDistance { get; set; }
        public float maxDistance { get; set; }
        public float dopplerLevel { get; set; }
        public float pitch { get; set; }
        public float volume { get; set; }
        public void Play() { }
        public void PlayOneShot(AudioClip clip, float volumeScale) { }
    }
    public class Texture : Object { }
    public sealed class Texture2D : Texture { public static Texture2D whiteTexture { get { return null; } } }
    public static class PlayerPrefs
    {
        public static float GetFloat(string key, float defaultValue) { return defaultValue; }
        public static void SetFloat(string key, float value) { }
    }
    public static class QualitySettings { public static int vSyncCount { get; set; } }
    public static class SystemInfo
    {
        public static string graphicsDeviceName { get { return ""; } }
        public static string processorType { get { return ""; } }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 up { get { return default(Vector3); } }
        public static Vector3 forward { get { return default(Vector3); } }
        public float sqrMagnitude { get { return 0f; } }
        public Vector3 normalized { get { return this; } }
        public static float Distance(Vector3 a, Vector3 b) { return 0f; }
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator *(Vector3 a, float d) { return a; }
        public static Vector3 operator /(Vector3 a, float d) { return a; }
    }
    public struct Vector2 { public float x, y; }
    public struct Quaternion
    {
        public static Quaternion Euler(float x, float y, float z) { return default(Quaternion); }
        public static Quaternion LookRotation(Vector3 f) { return default(Quaternion); }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return a; }
        public static Vector3 operator *(Quaternion q, Vector3 v) { return v; }
    }
    public struct Matrix4x4 { public static Matrix4x4 Scale(Vector3 v) { return default(Matrix4x4); } }
    public struct Color : IEquatable<Color>
    {
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1f; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return default(Color); } }
        public static Color yellow { get { return default(Color); } }
        public static Color operator *(Color c, float d) { return c; }
        public bool Equals(Color o) { return true; }
    }
    public struct Rect { public Rect(float x, float y, float w, float h) { } }
    public static class Mathf
    {
        public const float PI = 3.14159274f;
        public static float Min(float a, float b) { return a; }
        public static float Max(float a, float b) { return a; }
        public static float Sin(float f) { return f; }
        public static float Cos(float f) { return f; }
        public static float Exp(float f) { return f; }
        public static float Abs(float f) { return f; }
        public static float DeltaAngle(float a, float b) { return a; }
        public static float Atan2(float y, float x) { return y; }
        public static float Lerp(float a, float b, float t) { return a; }
        public static float Clamp(float v, float a, float b) { return v; }
    }
    public static class Time
    {
        public static float time { get { return 0f; } }
        public static float deltaTime { get { return 0f; } }
        public static float unscaledTime { get { return 0f; } }
        public static float unscaledDeltaTime { get { return 0f; } }
    }
    public static class Screen
    {
        public static int width { get { return 1; } }
        public static int height { get { return 1; } }
    }
    public static class Debug { public static void Log(object o) { } public static void LogError(object o) { } public static void LogWarning(object o) { } }
    public static class Application
    {
        public static void Quit() { }
        public static void Quit(int code) { }
        public static int targetFrameRate { get; set; }
        public static string streamingAssetsPath { get { return ""; } }
        public static string persistentDataPath { get { return ""; } }
        public static string unityVersion { get { return ""; } }
    }
    public enum CursorLockMode { None, Locked, Confined }
    public static class Cursor
    {
        public static CursorLockMode lockState { get; set; }
        public static bool visible { get; set; }
    }
    public enum KeyCode { Tab, Escape, C, E, F, P, Q, R, V, M, G, B, T, Y, H, Space, Alpha1, Alpha2, Alpha3, F1, F5, F9, LeftShift, LeftControl }
    public static class Input
    {
        public static bool GetKey(KeyCode k) { return false; }
        public static bool GetKeyDown(KeyCode k) { return false; }
        public static bool GetMouseButton(int b) { return false; }
        public static bool GetMouseButtonDown(int b) { return false; }
        public static float GetAxis(string n) { return 0f; }
        public static float GetAxisRaw(string n) { return 0f; }
    }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { }
    }
    public enum FontStyle { Normal, Bold }
    public sealed class GUIStyle
    {
        public GUIStyle(GUIStyle other) { }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public bool wordWrap { get; set; }
    }
    public sealed class GUISkin : Object
    {
        public GUIStyle label { get { return null; } }
        public GUIStyle button { get { return null; } }
        public GUIStyle box { get { return null; } }
    }
    public static class GUIUtility { public static int hotControl { get; set; } }
    public static class GUI
    {
        public static GUISkin skin { get { return null; } }
        public static Matrix4x4 matrix { get; set; }
        public static Color color { get; set; }
        public static void Box(Rect r, string t) { }
        public static void DrawTexture(Rect r, Texture t) { }
        public static void Label(Rect r, string t, GUIStyle s) { }
    }
    public sealed class GUILayoutOption { }
    public static class GUILayout
    {
        public static void BeginArea(Rect r, GUIStyle s) { }
        public static void EndArea() { }
        public static void BeginHorizontal(params GUILayoutOption[] o) { }
        public static void EndHorizontal() { }
        public static void Label(string t, GUIStyle s, params GUILayoutOption[] o) { }
        public static bool Button(string t, GUIStyle s, params GUILayoutOption[] o) { return false; }
        public static string TextField(string t, int max, params GUILayoutOption[] o) { return t; }
        public static void Space(float p) { }
        public static void BeginVertical(params GUILayoutOption[] o) { }
        public static void EndVertical() { }
        public static Vector2 BeginScrollView(Vector2 p, params GUILayoutOption[] o) { return p; }
        public static void EndScrollView() { }
        public static GUILayoutOption Height(float h) { return null; }
        public static GUILayoutOption Width(float w) { return null; }
    }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off, On }
}

namespace UnityEngine.SceneManagement
{
    public struct Scene { }
}

namespace UnityEditor
{
    public sealed class MenuItem : Attribute { public MenuItem(string path) { } }
    public enum BuildTarget { StandaloneWindows64 }
    public enum ScriptingImplementation { Mono2x, IL2CPP }
    public sealed class InitializeOnLoadMethodAttribute : Attribute { }
    public static class PlayerSettings
    {
        public static string companyName { get; set; }
        public static string productName { get; set; }
        public static string bundleVersion { get; set; }
        public static bool runInBackground { get; set; }
        public static void SetScriptingBackend(Build.NamedBuildTarget t, ScriptingImplementation s) { }
    }
    public static class EditorUtility { public static void RevealInFinder(string path) { } }
    public static class AssetDatabase
    {
        public static UnityEngine.Object[] LoadAllAssetsAtPath(string path) { return null; }
        public static void SaveAssets() { }
    }
    public sealed class SerializedProperty { public int intValue { get; set; } }
    public sealed class SerializedObject
    {
        public SerializedObject(UnityEngine.Object o) { }
        public SerializedProperty FindProperty(string path) { return null; }
        public bool ApplyModifiedProperties() { return true; }
    }
    [Flags] public enum BuildOptions { None = 0 }
    public struct BuildPlayerOptions
    {
        public string[] scenes { get; set; }
        public string locationPathName { get; set; }
        public BuildTarget target { get; set; }
        public BuildOptions options { get; set; }
    }
    public static class BuildPipeline { public static Build.Reporting.BuildReport BuildPlayer(BuildPlayerOptions o) { return null; } }
}

namespace UnityEditor.Build.Reporting
{
    public enum BuildResult { Unknown, Succeeded, Failed }
    public struct BuildSummary
    {
        public BuildResult result { get { return BuildResult.Unknown; } }
        public int totalErrors { get { return 0; } }
    }
    public sealed class BuildReport : UnityEngine.Object { public BuildSummary summary { get { return default(BuildSummary); } } }
}

namespace UnityEditor.SceneManagement
{
    public enum NewSceneSetup { EmptyScene, DefaultGameObjects }
    public enum NewSceneMode { Single, Additive }
    public static class EditorSceneManager
    {
        public static UnityEngine.SceneManagement.Scene NewScene(NewSceneSetup s, NewSceneMode m) { return default(UnityEngine.SceneManagement.Scene); }
        public static bool SaveScene(UnityEngine.SceneManagement.Scene s, string path) { return true; }
    }
}

namespace UnityEditor.Build
{
    public struct NamedBuildTarget { public static NamedBuildTarget Standalone { get { return default(NamedBuildTarget); } } }
}
