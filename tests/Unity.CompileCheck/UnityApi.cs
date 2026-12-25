// Firmas mínimas de la API pública de Unity que usa game/. Sin implementación.
// Deben copiar las firmas reales de Unity 6: una firma inventada daría una comprobación falsa.
using System;
using System.Collections.Generic;

namespace UnityEngine
{
    public class Object
    {
        public string name { get; set; }
        public static void Destroy(Object o) { }
        public static void DontDestroyOnLoad(Object o) { }
        public static void DestroyImmediate(Object o) { }
        public static T FindFirstObjectByType<T>() where T : Object { return null; } public static T[] FindObjectsByType<T>(FindObjectsSortMode sortMode) where T : Object { return null; }
        public static T Instantiate<T>(T original) where T : Object { return original; }
        public static T Instantiate<T>(T original, Transform parent) where T : Object { return original; }
        public static implicit operator bool(Object o) { return o != null; }
    }
    public enum FindObjectsSortMode { None, InstanceID }
    [AttributeUsage(AttributeTargets.Class)]
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) { } }
    public abstract class YieldInstruction { }
    public class WaitForSeconds : YieldInstruction { public WaitForSeconds(float s) { } } public sealed class WaitForEndOfFrame : YieldInstruction { }
    public class Coroutine : YieldInstruction { }
    public struct FrameTiming
    {
        public double cpuFrameTime, cpuRenderThreadFrameTime, gpuFrameTime;
    }
    public static class FrameTimingManager
    {
        public static void CaptureFrameTimings() { }
        public static uint GetLatestTimings(uint numFrames, FrameTiming[] timings) { return 0; }
    }
    public class Component : Object
    {
        public GameObject gameObject { get { return null; } }
        public Transform transform { get { return null; } }
        public T GetComponent<T>() { return default(T); }
        public T[] GetComponentsInChildren<T>(bool includeInactive) { return null; }
        public T[] GetComponentsInChildren<T>() { return null; }
    }
    public class Behaviour : Component { public bool enabled { get; set; } }
    public class MonoBehaviour : Behaviour { public Coroutine StartCoroutine(System.Collections.IEnumerator routine) { return null; } }
    public struct Vector4 { public float x, y, z, w; public static Vector4 zero { get { return default(Vector4); } } public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static Vector4 operator *(Vector4 a, float d) { return a; } }
    public struct Vector3Int { public int x, y, z; public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; } public static Vector3Int RoundToInt(Vector3 v) { return default(Vector3Int); } }
    public struct BoneWeight { public int boneIndex0, boneIndex1, boneIndex2, boneIndex3; public float weight0, weight1, weight2, weight3; }
    public enum SkinWeights { OneBone = 1, TwoBones = 2, FourBones = 4, Unlimited = 255 }
    public sealed class GameObject : Object
    {
        public GameObject() { }
        public GameObject(string name) { }
        public static GameObject Find(string name) { return null; }
        public Transform transform { get { return null; } }
        public string tag { get; set; }
        public int layer { get; set; }
        public bool activeSelf { get { return true; } }
        public bool activeInHierarchy { get { return true; } }
        public void SetActive(bool value) { }
        public T AddComponent<T>() where T : Component { return null; }
        public T GetComponent<T>() { return default(T); }
        public T GetComponentInChildren<T>() { return default(T); }
        public T GetComponentInChildren<T>(bool includeInactive) { return default(T); }
        public T[] GetComponentsInChildren<T>(bool includeInactive) { return null; }
        public T[] GetComponentsInChildren<T>() { return null; }
        public static GameObject CreatePrimitive(PrimitiveType type) { return null; }
    }
    public static class Resources
    {
        public static T Load<T>(string path) where T : Object { return null; }
        public static T[] LoadAll<T>(string path) where T : Object { return null; }
    }
    public sealed class TextAsset : Object { public byte[] bytes { get; } public string text { get { return null; } } }
    public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad }
    public class Transform : Component
    {
        public void SetPositionAndRotation(Vector3 position, Quaternion rotation) { }
        public Vector3 position { get; set; }
        public Vector3 TransformPoint(Vector3 point) { return point; }
        public Vector3 InverseTransformPoint(Vector3 position) { return position; }
        public Vector3 TransformDirection(Vector3 v) { return v; }
        public Vector3 InverseTransformDirection(Vector3 v) { return v; }
        public Vector3 InverseTransformVector(Vector3 v) { return v; }
        public Vector3 lossyScale { get { return default(Vector3); } }
        public void LookAt(Vector3 worldPosition) { }
        public bool IsChildOf(Transform parent) { return false; }
        public Transform Find(string name) { return null; }
        public Matrix4x4 localToWorldMatrix { get { return default(Matrix4x4); } }
        public Matrix4x4 worldToLocalMatrix { get { return default(Matrix4x4); } }
        public Vector3 localPosition { get; set; }
        public Vector3 localScale { get; set; }
        public Vector3 eulerAngles { get; set; }
        public Vector3 up { get { return default(Vector3); } }
        public Vector3 right { get { return default(Vector3); } }
        public Vector3 forward { get { return default(Vector3); } }
        public Quaternion rotation { get; set; }
        public Quaternion localRotation { get; set; }
        public void SetParent(Transform p) { }
        public void SetParent(Transform p, bool worldPositionStays) { }
        public Transform parent { get; set; }
        public Vector3 localEulerAngles { get; set; }
        public int childCount { get { return 0; } }
        public Transform GetChild(int index) { return null; }
    }
    public class Collider : Component { public bool enabled { get; set; } }
    public class Shader : Object { public static void EnableKeyword(string name) { } public static void DisableKeyword(string name) { } public bool isSupported { get { return true; } } public static Shader Find(string name) { return null; } public static void SetGlobalFloat(string name, float value) { } public static void SetGlobalTexture(string name, Texture value) { } public static void SetGlobalVector(string name, Vector4 value) { } public static Vector4 GetGlobalVector(string name) { return default(Vector4); } }
    public class Material : Object
    {
        public Vector2 mainTextureScale { get; set; }
        public Vector2 mainTextureOffset { get; set; }
        public bool IsKeywordEnabled(string keyword) { return false; }
        public Shader shader { get; set; }
        public Material(Material source) { }
        public void SetShaderPassEnabled(string passName, bool enabled) { }
        public Material(Shader shader) { }
        public Color color { get; set; }
        public Texture mainTexture { get; set; }
        public bool enableInstancing { get; set; }
        public int renderQueue { get; set; }
        public void SetFloat(string name, float value) { }
        public void SetColor(string name, Color value) { }
        public void SetTexture(string name, Texture value) { }
        public Texture GetTexture(string name) { return null; }
        public void SetVector(string name, Vector4 value) { }
        public void EnableKeyword(string keyword) { }
        public bool HasProperty(string name) { return false; }
    }
    public class Renderer : Component
    {
        public bool forceRenderingOff { get; set; }
        public bool enabled { get; set; }
        public Material[] sharedMaterials { get; set; }
        public Material sharedMaterial { get; set; }
        public Rendering.ShadowCastingMode shadowCastingMode { get; set; }
        public bool receiveShadows { get; set; }
        public bool isVisible { get { return false; } }
        public Bounds bounds { get { return default(Bounds); } }
        public void SetPropertyBlock(MaterialPropertyBlock properties) { }
        public void GetPropertyBlock(MaterialPropertyBlock properties) { }
    }
    public sealed class MeshRenderer : Renderer { }
    public sealed class MeshFilter : Component { public Mesh sharedMesh { get; set; } }
    public sealed class MeshCollider : Component { public Mesh sharedMesh { get; set; } }
    public sealed class Mesh : Object
    {
        public Vector3[] vertices { get; set; }
        public Bounds bounds { get; set; }
        public Vector3[] normals { get; set; }
        public Vector4[] tangents { get; set; }
        public Color[] colors { get; set; }
        public Vector2[] uv { get; set; }
        public Vector2[] uv2 { get; set; }
        public void UploadMeshData(bool markNoLongerReadable) { }
        public int[] triangles { get; set; }
        public Rendering.IndexFormat indexFormat { get; set; }
        public void SetVertexBufferParams(int vertexCount, params Rendering.VertexAttributeDescriptor[] attributes) { }
        public void SetVertexBufferData<T>(T[] data, int dataStart, int meshBufferStart, int count, int stream) where T : struct { }
        public void RecalculateNormals() { }
        public void RecalculateBounds() { }
        public void CombineMeshes(CombineInstance[] combine, bool mergeSubMeshes, bool useMatrices) { }
        public bool isReadable { get { return true; } }
        public int subMeshCount { get; set; }
        public int[] GetTriangles(int submesh) { return null; }
        public uint GetIndexCount(int submesh) { return 0; }
        public void SetTriangles(System.Collections.Generic.List<int> triangles, int submesh) { }
        public BoneWeight[] boneWeights { get; set; }
        public Matrix4x4[] bindposes { get; set; }
        public Color32[] colors32 { get; set; }
        public void SetVertices(System.Collections.Generic.List<Vector3> v) { }
        public void SetNormals(System.Collections.Generic.List<Vector3> v) { }
        public void SetTangents(System.Collections.Generic.List<Vector4> v) { }
        public void SetUVs(int channel, System.Collections.Generic.List<Vector2> v) { }
        public void SetColors(System.Collections.Generic.List<Color32> v) { }
        public void SetColors(System.Collections.Generic.List<Color> v) { }
        public void RecalculateTangents() { }
    }
    public struct CombineInstance
    {
        public Mesh mesh { get; set; }
        public Matrix4x4 transform { get; set; }
    }
    public enum LightType { Spot, Directional, Point }
    public enum LightShadows { None, Hard, Soft }
    public sealed class Light : Behaviour
    {
        public LightType type { get; set; }
        public Color color { get; set; }
        public float intensity { get; set; }
        public LightShadows shadows { get; set; }
        public float shadowStrength { get; set; }
        public int shadowCustomResolution { get; set; }
        public float range { get; set; }
    }
    public enum FogMode { Linear = 1, Exponential, ExponentialSquared }
    public sealed class ReflectionProbe : Behaviour
    {
        public Rendering.ReflectionProbeMode mode { get; set; } public Rendering.ReflectionProbeRefreshMode refreshMode { get; set; }
        public Rendering.ReflectionProbeTimeSlicingMode timeSlicingMode { get; set; } public Rendering.ReflectionProbeClearFlags clearFlags { get; set; }
        public int cullingMask { get; set; } public int resolution { get; set; } public bool hdr { get; set; } public Vector3 size { get; set; }
        public int RenderProbe() { return 0; }
    }
    public sealed class RenderSettings : Object
    {
        public static Color ambientLight { get; set; }
        public static Rendering.AmbientMode ambientMode { get; set; }
        public static Color ambientSkyColor { get; set; }
        public static Color ambientEquatorColor { get; set; }
        public static Color ambientGroundColor { get; set; }
        public static Material skybox { get; set; }
        public static Light sun { get; set; }
        public static bool fog { get; set; }
        public static Color fogColor { get; set; }
        public static FogMode fogMode { get; set; }
        public static float fogStartDistance { get; set; }
        public static float fogEndDistance { get; set; }
    }
    public enum CameraClearFlags { Skybox = 1, SolidColor = 2 }
    public sealed class Camera : Behaviour
    {
        public bool orthographic { get; set; }
        public float orthographicSize { get; set; }
        public int cullingMask { get; set; }
        public float depth { get; set; }
        public static Camera[] allCameras { get { return new Camera[0]; } }
        public static Camera main { get { return null; } }
        public float nearClipPlane { get; set; }
        public float farClipPlane { get; set; }
        public float fieldOfView { get; set; }
        public Vector3 WorldToScreenPoint(Vector3 p) { return p; }
        public Vector3 WorldToViewportPoint(Vector3 p) { return p; }
        public RenderTexture targetTexture { get; set; }
        public void Render() { }
        public CameraClearFlags clearFlags { get; set; }
        public bool allowHDR { get; set; }
        public float[] layerCullDistances { get; set; }
        public bool layerCullSpherical { get; set; }
        public DepthTextureMode depthTextureMode { get; set; }
        public int pixelWidth { get { return 0; } }
        public int pixelHeight { get { return 0; } }
        public bool allowMSAA { get; set; }
        public delegate void CameraCallback(Camera cam);
        public static CameraCallback onPreCull;
        public Color backgroundColor { get; set; }
    }
    public sealed class RenderTexture : Texture
    {
        public bool Create() { return true; } public RenderTexture(int width, int height, int depth) { }
        public RenderTexture(int width, int height, int depth, RenderTextureFormat format) { }
        public bool useMipMap { get; set; }
        public bool autoGenerateMips { get; set; }
        public RenderBuffer colorBuffer { get { return default(RenderBuffer); } }
        public RenderBuffer depthBuffer { get { return default(RenderBuffer); } }
        public bool IsCreated() { return true; }
        public void GenerateMips() { }
        public int antiAliasing { get; set; }
        public static RenderTexture active { get; set; }
        public static RenderTexture GetTemporary(int width, int height, int depth, RenderTextureFormat format) { return null; }
        public static void ReleaseTemporary(RenderTexture temp) { }
        public void Release() { }
    }
    [System.Flags] public enum DepthTextureMode { None = 0, Depth = 1, DepthNormals = 2 }
    public struct RenderBuffer { }
    public struct LOD { public LOD(float screenRelativeTransitionHeight, Renderer[] renderers) { } }
    public sealed class LODGroup : Component { public void SetLODs(LOD[] lods) { } public void RecalculateBounds() { } }
    public enum RenderTextureFormat { ARGB32 = 0, ARGBHalf = 2, DefaultHDR = 9, RGHalf = 13 }
    public class MaterialPropertyBlock { public void SetFloat(string name, float value) { } public void SetVector(string name, Vector4 value) { } }
    public struct Plane { }
    public static class GeometryUtility
    {
        public static void CalculateFrustumPlanes(Camera camera, Plane[] planes) { }
        public static bool TestPlanesAABB(Plane[] planes, Bounds bounds) { return true; }
    }
    public static class Graphics
    {
        public static void DrawMeshInstanced(Mesh mesh, int submeshIndex, Material material, Matrix4x4[] matrices, int count, MaterialPropertyBlock properties, Rendering.ShadowCastingMode castShadows, bool receiveShadows, int layer, Camera camera) { }
        public static void Blit(Texture source, RenderTexture dest) { }
        public static void ExecuteCommandBuffer(Rendering.CommandBuffer buffer) { }
        public static void Blit(Texture source, RenderTexture dest, Material mat) { }
        public static void Blit(Texture source, RenderTexture dest, Material mat, int pass) { }
    }
    public static class ScreenCapture { public static void CaptureScreenshot(string filename) { } }
    public sealed class SkinnedMeshRenderer : Renderer { public Transform[] bones; public Transform rootBone { get; set; } public Bounds localBounds { get; set; } public Mesh sharedMesh { get; set; } }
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
        public bool loop { get; set; }
        public float spatialBlend { get; set; }
        public AudioRolloffMode rolloffMode { get; set; }
        public float minDistance { get; set; }
        public float maxDistance { get; set; }
        public float dopplerLevel { get; set; }
        public float pitch { get; set; }
        public float volume { get; set; }
        public bool isPlaying { get { return false; } }
        public void Play() { }
        public void Stop() { }
        public void PlayOneShot(AudioClip clip) { }
        public void PlayOneShot(AudioClip clip, float volumeScale) { }
    }
    public enum AudioReverbPreset { Off, User = 27 }
    public sealed class AudioReverbFilter : Behaviour
    {
        public AudioReverbPreset reverbPreset { get; set; }
        public float dryLevel { get; set; } public float room { get; set; } public float roomHF { get; set; } public float decayTime { get; set; } public float decayHFRatio { get; set; }
        public float reflectionsLevel { get; set; } public float reflectionsDelay { get; set; } public float reverbLevel { get; set; } public float reverbDelay { get; set; }
        public float diffusion { get; set; } public float density { get; set; }
    }
    public sealed class AudioLowPassFilter : Behaviour { public float cutoffFrequency { get; set; } }
    public enum TextureWrapMode { Repeat, Clamp }
    public enum FilterMode { Point, Bilinear, Trilinear }
    public enum TextureFormat { RGFloat, RGB24 = 3, RGBA32 = 4 }
    public class Texture : Object
    {
        public TextureWrapMode wrapMode { get; set; }
        public FilterMode filterMode { get; set; }
        public int anisoLevel { get; set; }
        public int width { get { return 0; } }
        public int height { get { return 0; } }
    }
    public sealed class Texture2D : Texture
    {
        public Color GetPixelBilinear(float u, float v) { return default(Color); }
        public Texture2D(int width, int height) { }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain) { }
        public Texture2D(int width, int height, TextureFormat format, bool mipChain, bool linear) { }
        public void SetPixels32(Color32[] colors) { }
        public void Apply(bool updateMipmaps, bool makeNoLongerReadable) { }
        public static Texture2D whiteTexture { get { return null; } }
        public void SetPixel(int x, int y, Color c) { }
        public void SetPixels(Color[] colors) { }
        public void SetPixelData<T>(T[] data, int mipLevel) { }
        public void SetPixels(int x, int y, int blockWidth, int blockHeight, Color[] colors) { }
        public Color[] GetPixels() { return null; }
        public Color32[] GetPixels32() { return null; }
        public void ReadPixels(Rect source, int destX, int destY) { }
        public byte[] EncodeToPNG() { return null; }
        public byte[] EncodeToJPG(int quality) { return null; }
        public void Apply() { }
        public void Apply(bool updateMipmaps) { }
    }
    public static class ImageConversion { public static bool LoadImage(this Texture2D tex, byte[] data) { return true; } }
    public sealed class Font : Object
    {
        public static Font CreateDynamicFontFromOSFont(string fontname, int size) { return null; }
        public static Font CreateDynamicFontFromOSFont(string[] fontnames, int size) { return null; }
        public static string[] GetOSInstalledFontNames() { return null; }
    }
    public static class PlayerPrefs
    {
        public static float GetFloat(string key, float defaultValue) { return defaultValue; }
        public static void SetFloat(string key, float value) { }
        public static int GetInt(string key, int defaultValue) { return defaultValue; }
        public static void SetInt(string key, int value) { }
        public static string GetString(string key, string defaultValue) { return defaultValue; }
        public static void SetString(string key, string value) { }
        public static bool HasKey(string key) { return false; }
        public static void Save() { }
    }
    public enum ShadowQuality { Disable, HardOnly, All }
    public enum ShadowResolution { Low, Medium, High, VeryHigh }
    public enum AnisotropicFiltering { Disable, Enable, ForceEnable }
    namespace Rendering
    {
        public enum BuiltinShaderType { ScreenSpaceShadows = 5 }
        public enum BuiltinShaderMode { Disabled, UseBuiltin, UseCustom }
        public static class GraphicsSettings
        {
            public static void SetShaderMode(BuiltinShaderType type, BuiltinShaderMode mode) { }
            public static void SetCustomShader(BuiltinShaderType type, Shader shader) { }
        }
    }
    public static class QualitySettings
    {
        public static int vSyncCount { get; set; }
        public static int antiAliasing { get; set; }
        public static AnisotropicFiltering anisotropicFiltering { get; set; }
        public static ShadowQuality shadows { get; set; }
        public static ShadowResolution shadowResolution { get; set; }
        public static float shadowDistance { get; set; }
        public static int shadowCascades { get; set; }
        public static Vector3 shadowCascade4Split { get; set; }
        public static SkinWeights skinWeights { get; set; }
        public static float lodBias { get; set; }
    }
    public static class SystemInfo
    {
        public static int supportedRenderTargetCount { get { return 8; } }
        public static string graphicsDeviceName { get { return ""; } }
        public static string processorType { get { return ""; } }
    }
    public struct Vector3
    {
        public static Vector3 Min(Vector3 a, Vector3 b) { return a; }
        public static Vector3 Max(Vector3 a, Vector3 b) { return a; }
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero { get { return default(Vector3); } }
        public static Vector3 one { get { return default(Vector3); } }
        public static Vector3 up { get { return default(Vector3); } }
        public static Vector3 down { get { return default(Vector3); } }
        public static Vector3 right { get { return default(Vector3); } }
        public static Vector3 left { get { return default(Vector3); } }
        public static Vector3 forward { get { return default(Vector3); } }
        public float sqrMagnitude { get { return 0f; } }
        public float magnitude { get { return 0f; } }
        public Vector3 normalized { get { return this; } }
        public static float Distance(Vector3 a, Vector3 b) { return 0f; }
        public static float Dot(Vector3 a, Vector3 b) { return 0f; }
        public static Vector3 Cross(Vector3 a, Vector3 b) { return a; }
        public static Vector3 Scale(Vector3 a, Vector3 b) { return a; }
        public static Vector3 Slerp(Vector3 a, Vector3 b, float t) { return a; } public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { return v; } public static Vector3 Lerp(Vector3 a, Vector3 b, float t) { return a; }
        public static Vector3 Normalize(Vector3 v) { return v; }
        public static float Angle(Vector3 from, Vector3 to) { return 0f; }
        public static Vector3 ClampMagnitude(Vector3 vector, float maxLength) { return vector; }
        public static Vector3 back { get { return default(Vector3); } }
        public float this[int index] { get { return 0f; } set { } }
        public static Vector3 Reflect(Vector3 inDirection, Vector3 inNormal) { return inDirection; }
        public static Vector3 operator +(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator -(Vector3 a, Vector3 b) { return a; }
        public static Vector3 operator -(Vector3 a) { return a; }
        public static Vector3 operator *(Vector3 a, float d) { return a; }
        public static Vector3 operator *(float d, Vector3 a) { return a; }
        public static Vector3 operator /(Vector3 a, float d) { return a; }
        public static bool operator ==(Vector3 a, Vector3 b) { return false; }
        public static bool operator !=(Vector3 a, Vector3 b) { return true; }
        public override bool Equals(object other) { return false; }
        public override int GetHashCode() { return 0; }
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
        public static Vector2 zero { get { return default(Vector2); } }
        public static Vector2 operator -(Vector2 a) { return a; }
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { return a; }
        public static float Distance(Vector2 a, Vector2 b) { return 0f; }
        public static Vector2 operator +(Vector2 a, Vector2 b) { return a; }
        public static Vector2 operator -(Vector2 a, Vector2 b) { return a; }
        public static Vector2 right { get { return default(Vector2); } }
        public float magnitude { get { return 0f; } }
        public float sqrMagnitude { get { return 0f; } }
        public Vector2 normalized { get { return this; } }
        public static float Dot(Vector2 a, Vector2 b) { return 0f; }
        public static Vector2 operator *(Vector2 a, float d) { return a; }
        public static Vector2 operator /(Vector2 a, float d) { return a; }
        public static bool operator ==(Vector2 a, Vector2 b) { return false; }
        public static bool operator !=(Vector2 a, Vector2 b) { return true; }
        public override bool Equals(object other) { return false; }
        public override int GetHashCode() { return 0; }
    }
    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public static Vector2Int zero { get { return default(Vector2Int); } }
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public int x { get; set; }
        public int y { get; set; }
        public bool Equals(Vector2Int o) { return true; }
    }
    public struct Quaternion
    {
        public static Quaternion identity { get { return default(Quaternion); } }
        public Vector3 eulerAngles { get { return default(Vector3); } }
        public static Quaternion Euler(float x, float y, float z) { return default(Quaternion); }
        public static Quaternion Euler(Vector3 e) { return default(Quaternion); }
        public static float Angle(Quaternion a, Quaternion b) { return 0f; }
        public static Quaternion LookRotation(Vector3 f) { return default(Quaternion); }
        public static Quaternion FromToRotation(Vector3 a, Vector3 b) { return default(Quaternion); }
        public static Quaternion Inverse(Quaternion q) { return q; }
        public static Quaternion AngleAxis(float angle, Vector3 axis) { return default(Quaternion); }
        public static Quaternion LookRotation(Vector3 f, Vector3 up) { return default(Quaternion); }
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) { return a; }
        public static Vector3 operator *(Quaternion q, Vector3 v) { return v; }
        public static Quaternion operator *(Quaternion a, Quaternion b) { return a; }
    }
    public struct Matrix4x4
    { public Vector3 lossyScale { get { return default(Vector3); } } 
        public static Matrix4x4 Translate(Vector3 v) { return default(Matrix4x4); }
        public static Matrix4x4 identity { get { return default(Matrix4x4); } }
        public static Matrix4x4 Scale(Vector3 v) { return default(Matrix4x4); }
        public static Matrix4x4 TRS(Vector3 pos, Quaternion q, Vector3 s) { return default(Matrix4x4); }
        public static Matrix4x4 operator *(Matrix4x4 left, Matrix4x4 right) { return default(Matrix4x4); }
        public Matrix4x4 inverse { get { return default(Matrix4x4); } }
        public Quaternion rotation { get { return default(Quaternion); } }
        public Vector3 GetColumn(int index) { return default(Vector3); }
        public Vector3 MultiplyPoint3x4(Vector3 point) { return point; }
        public Vector3 MultiplyVector(Vector3 vector) { return vector; }
    }
    public struct Color32 { public byte r, g, b, a; public Color32(byte r, byte g, byte b, byte a) { this.r = r; this.g = g; this.b = b; this.a = a; } public static implicit operator Color32(Color c) { return default(Color32); } }
    public static class ColorUtility { public static string ToHtmlStringRGB(Color color) { return ""; } }
    public struct Color : IEquatable<Color>
    {
        public float maxColorComponent { get { return Math.Max(Math.Max(r, g), b); } }
        public float grayscale { get { return 0f; } }
        public float r, g, b, a;
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; a = 1f; }
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white { get { return default(Color); } }
        public static bool operator ==(Color a, Color b) { return a.Equals(b); }
        public static bool operator !=(Color a, Color b) { return !a.Equals(b); }
        public override bool Equals(object other) { return other is Color && Equals((Color)other); }
        public override int GetHashCode() { return 0; }
        public static Color black { get { return default(Color); } }
        public static Color clear { get { return default(Color); } }
        public static Color yellow { get { return default(Color); } }
        public static Color Lerp(Color a, Color b, float t) { return a; }
        public static Color operator *(Color c, float d) { return c; }
        public static Color operator *(Color a, Color b) { return a; }
        public static Color operator +(Color a, Color b) { return a; }
        public bool Equals(Color o) { return true; }
    }
    public struct Rect
    {
        public Rect(float x, float y, float width, float height) { this.x = x; this.y = y; this.width = width; this.height = height; }
        public float x { get; set; }
        public float y { get; set; }
        public float width { get; set; }
        public float height { get; set; }
        public float xMin { get { return x; } }
        public float yMin { get { return y; } }
        public float xMax { get { return x; } }
        public float yMax { get { return y; } }
        public Vector2 center { get { return default(Vector2); } }
        public Vector2 position { get { return default(Vector2); } }
        public Vector2 size { get { return default(Vector2); } }
        public bool Contains(Vector2 point) { return false; }
    }
    public sealed class RectOffset
    {
        public RectOffset() { }
        public RectOffset(int left, int right, int top, int bottom) { }
        public int left { get; set; }
        public int right { get; set; }
        public int top { get; set; }
        public int bottom { get; set; }
    }
    public static class Mathf
    {
        public static ushort FloatToHalf(float val) { return 0; }
        public static bool Approximately(float a, float b) { return a == b; }
        public const float PI = 3.14159274f;
        public const float Deg2Rad = 0.0174532924f;
        public const float Rad2Deg = 57.29578f;
        public static float Max(params float[] values) { return 0f; }
        public static float Min(float a, float b) { return a; }
        public static int Min(int a, int b) { return a; }
        public static float Max(float a, float b) { return a; }
        public static int Max(int a, int b) { return a; }
        public static float Tan(float f) { return 0f; }
        public static float Sin(float f) { return f; }
        public static float Cos(float f) { return f; }
        public static float Exp(float f) { return f; }
        public static float Acos(float f) { return f; }
        public static float Asin(float f) { return f; }
        public static float Abs(float f) { return f; }
        public static float Sign(float f) { return f; }
        public static int Abs(int f) { return f; }
        public static float Sqrt(float f) { return f; }
        public static float Pow(float f, float p) { return f; }
        public static float Round(float f) { return f; }
        public static int RoundToInt(float f) { return 0; }
        public static float Floor(float f) { return (float)System.Math.Floor(f); }
        public static int FloorToInt(float f) { return 0; }
        public static int CeilToInt(float f) { return 0; }
        public static float Repeat(float t, float length) { return t; }
        public static float PingPong(float t, float length) { return t; }
        public static float SmoothStep(float from, float to, float t) { return from; }
        public static float DeltaAngle(float a, float b) { return a; }
        public static float LerpAngle(float a, float b, float t) { return a; }
        public static float Atan(float f) { return f; }
        public static float Atan2(float y, float x) { return y; }
        public static float Lerp(float a, float b, float t) { return a; }
        public static float InverseLerp(float a, float b, float v) { return a; }
        public static float MoveTowards(float c, float t, float d) { return c; }
        public static float Clamp(float v, float a, float b) { return v; }
        public static int Clamp(int v, int a, int b) { return v; }
        public static float Clamp01(float v) { return v; }
        public static float PerlinNoise(float x, float y) { return 0f; }
    }
    public sealed class WaitForSecondsRealtime { public WaitForSecondsRealtime(float seconds) { } }
    public static class Random
    {
        public static float value { get { return 0f; } }
        public static Vector3 insideUnitSphere { get { return default(Vector3); } }
        public static float Range(float a, float b) { return a; }
        public static int Range(int a, int b) { return a; }
    }
    public static class Time
    {
        public static float time { get { return 0f; } }
        public static float deltaTime { get { return 0f; } }
        public static float unscaledTime { get { return 0f; } }
        public static float unscaledDeltaTime { get { return 0f; } }
        public static float timeScale { get; set; }
        public static int frameCount { get { return 0; } }
    }
    public enum FullScreenMode { ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed }
    public struct RefreshRate { public double value { get { return 0; } } }
    public struct Resolution
    {
        public int width { get; set; }
        public int height { get; set; }
        public RefreshRate refreshRateRatio { get { return default(RefreshRate); } }
    }
    public static class Screen
    {
        public static int width { get { return 1; } }
        public static int height { get { return 1; } }
        public static Resolution[] resolutions { get { return null; } }
        public static Resolution currentResolution { get { return default(Resolution); } }
        public static FullScreenMode fullScreenMode { get; set; }
        public static bool fullScreen { get; set; }
        public static void SetResolution(int width, int height, FullScreenMode mode) { }
    }
    public static class Debug { public static void Log(object o) { } public static void LogError(object o) { } public static void LogWarning(object o) { } public static void LogException(System.Exception e) { } }
    public static class Application
    {
        public static void Quit() { }
        public static void Quit(int code) { }
        public static string dataPath { get { return ""; } }
        public static bool isEditor { get { return false; } }
        public static int targetFrameRate { get; set; }
        public static string version { get { return ""; } }
        public static string streamingAssetsPath { get { return ""; } }
        public static string persistentDataPath { get { return ""; } }
        public static string unityVersion { get { return ""; } }
        public static void OpenURL(string url) { }
    }
    public enum CursorLockMode { None, Locked, Confined }
    public static class Cursor
    {
        public static CursorLockMode lockState { get; set; }
        public static bool visible { get; set; }
    }
    public enum KeyCode
    {
        None = 0, Backspace = 8, Tab = 9, Return = 13, Escape = 27, Space = 32,
        Alpha0 = 48, Alpha1, Alpha2, Alpha3, Alpha4, Alpha5, Alpha6, Alpha7, Alpha8, Alpha9,
        A = 97, B, C, D, E, F, G, H, I, J, K, L, M, N, O, P, Q, R, S, T, U, V, W, X, Y, Z,
        Delete = 127,
        UpArrow = 273, DownArrow, RightArrow, LeftArrow,
        F1 = 282, F2, F3, F4, F5, F6, F7, F8, F9, F10, F11, F12, F13, F14, F15,
        RightShift = 303, LeftShift, RightControl, LeftControl, RightAlt, LeftAlt,
        Mouse0 = 323, Mouse1, Mouse2, Mouse3, Mouse4
    }
    public static class Input
    {
        public static bool GetKey(KeyCode k) { return false; }
        public static bool GetKeyDown(KeyCode k) { return false; }
        public static bool GetKeyUp(KeyCode k) { return false; }
        public static bool GetMouseButton(int b) { return false; }
        public static bool GetMouseButtonDown(int b) { return false; }
        public static Vector2 mouseScrollDelta { get { return Vector2.zero; } }
        public static float GetAxis(string n) { return 0f; }
        public static float GetAxisRaw(string n) { return 0f; }
        public static Vector3 mousePosition { get { return default(Vector3); } }
        public static bool anyKeyDown { get { return false; } }
    }
    // Galería: animación Legacy, CharacterController, rayos y límites.
    public enum WrapMode { Once = 1, Loop = 2, PingPong = 4, Default = 0, ClampForever = 8, Clamp = 1 }
    public enum PlayMode { StopSameLayer = 0, StopAll = 4 }
    public enum AnimationCullingType { AlwaysAnimate = 0, BasedOnRenderers = 1 }
    public sealed class AnimationClip : Object
    {
        public bool legacy { get; set; }
        public void SampleAnimation(GameObject go, float time) { }
        public float length { get { return 0f; } }
        public float frameRate { get; set; }
        public WrapMode wrapMode { get; set; }
    }
    public sealed class AnimationState
    {
        public bool enabled { get; set; }
        public float weight { get; set; }
        public WrapMode wrapMode { get; set; }
        public float time { get; set; }
        public float normalizedTime { get; set; }
        public float speed { get; set; }
        public float length { get { return 0f; } }
        public int layer { get; set; }
        public AnimationClip clip { get { return null; } }
        public string name { get; set; }
        public void AddMixingTransform(Transform mix, bool recursive) { }
    }
    public sealed class Animation : Behaviour
    {
        public bool playAutomatically { get; set; }
        public AnimationCullingType cullingType { get; set; }
        public AnimationState this[string name] { get { return null; } }
        public void AddClip(AnimationClip clip, string newName) { }
        public bool Play(string animation) { return true; }
        public void CrossFade(string animation, float fadeLength, PlayMode mode) { }
        public void Blend(string animation, float targetWeight, float fadeLength) { }
        public void Stop() { }
        public void Stop(string name) { }
        public bool IsPlaying(string name) { return false; }
        public void Sample() { }
    }
    [Flags] public enum CollisionFlags { None = 0, Sides = 1, Above = 2, Below = 4 }
    public sealed class CharacterController : Collider
    {
        public CollisionFlags Move(Vector3 motion) { return CollisionFlags.None; }
        public bool isGrounded { get { return false; } }
        public float height { get; set; }
        public float radius { get; set; }
        public Vector3 center { get; set; }
        public float stepOffset { get; set; }
        public float slopeLimit { get; set; }
    }
    public struct RaycastHit
    {
        public Vector3 point { get { return default(Vector3); } }
        public Vector3 normal { get { return default(Vector3); } }
        public float distance { get { return 0f; } }
        public Collider collider { get { return null; } }
    }
    public static class Physics
    {
        public static bool Raycast(Vector3 origin, Vector3 direction, out RaycastHit hitInfo, float maxDistance) { hitInfo = default(RaycastHit); return false; }
    }
    public struct Bounds
    {
        public Bounds(Vector3 center, Vector3 size) { }
        public bool Intersects(Bounds bounds) { return false; }
        public void Expand(float amount) { }
        public Vector3 center { get { return default(Vector3); } }
        public Vector3 size { get { return default(Vector3); } }
        public Vector3 extents { get { return default(Vector3); } }
        public Vector3 min { get { return default(Vector3); } }
        public Vector3 max { get { return default(Vector3); } }
        public void Encapsulate(Bounds bounds) { }
        public float SqrDistance(Vector3 point) { return 0f; }
        public void Encapsulate(Vector3 point) { }
        public void SetMinMax(Vector3 min, Vector3 max) { }
        public bool Contains(Vector3 point) { return false; }
    }
    public enum RuntimeInitializeLoadType { AfterSceneLoad, BeforeSceneLoad }
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { }
    }
    public enum FontStyle { Normal, Bold, Italic, BoldAndItalic }
    public enum TextAnchor { UpperLeft, UpperCenter, UpperRight, MiddleLeft, MiddleCenter, MiddleRight, LowerLeft, LowerCenter, LowerRight }
    public enum TextClipping { Overflow, Clip }
    public sealed class GUIStyleState
    {
        public Texture2D background { get; set; }
        public Color textColor { get; set; }
    }
    public sealed class GUIStyle
    {
        public GUIStyle() { }
        public GUIStyle(GUIStyle other) { }
        public static GUIStyle none { get { return null; } }
        public GUIStyleState normal { get; set; }
        public GUIStyleState hover { get; set; }
        public GUIStyleState active { get; set; }
        public GUIStyleState focused { get; set; }
        public GUIStyleState onNormal { get; set; }
        public Font font { get; set; }
        public int fontSize { get; set; }
        public FontStyle fontStyle { get; set; }
        public bool wordWrap { get; set; }
        public bool richText { get; set; }
        public TextAnchor alignment { get; set; }
        public TextClipping clipping { get; set; }
        public RectOffset padding { get; set; }
        public RectOffset margin { get; set; }
        public RectOffset border { get; set; }
        public Vector2 CalcSize(GUIContent content) { return default(Vector2); }
        public float CalcHeight(GUIContent content, float width) { return 0f; }
    }
    public sealed class GUIContent
    {
        public GUIContent() { }
        public GUIContent(string text) { }
    }
    public sealed class GUISkin : Object
    {
        public GUIStyle label { get { return null; } }
        public GUIStyle button { get { return null; } }
        public GUIStyle box { get { return null; } }
        public GUIStyle textField { get { return null; } }
    }
    public enum EventType { MouseDown = 0, MouseUp = 1, MouseMove = 2, MouseDrag = 3, KeyDown = 4, KeyUp = 5, ScrollWheel = 6, Repaint = 7, Layout = 8, Used = 12 }
    public sealed class Event
    {
        public static Event current { get { return null; } }
        public EventType type { get; set; }
        public EventType rawType { get { return type; } }
        public Vector2 mousePosition { get; set; }
        public Vector2 delta { get; set; }
        public KeyCode keyCode { get; set; }
        public char character { get; set; }
        public int button { get; set; }
        public bool isKey { get { return false; } }
        public bool isMouse { get { return false; } }
        public void Use() { }
    }
    public static class GUIUtility
    {
        public static int hotControl { get; set; }
        public static int keyboardControl { get; set; }
        public static void RotateAroundPivot(float angle, Vector2 pivotPoint) { }
    }
    public enum ScaleMode { StretchToFill, ScaleAndCrop, ScaleToFit }
    public static class GUI
    {
        public static GUISkin skin { get { return null; } }
        public static Matrix4x4 matrix { get; set; }
        public static Color color { get; set; }
        public static Color contentColor { get; set; }
        public static Color backgroundColor { get; set; }
        public static bool enabled { get; set; }
        public static bool changed { get; set; }
        public static int depth { get; set; }
        public static void Box(Rect r, string t) { }
        public static void DrawTexture(Rect r, Texture t) { }
        public static void DrawTexture(Rect r, Texture t, ScaleMode m) { }
        public static void DrawTextureWithTexCoords(Rect position, Texture image, Rect texCoords) { }
        public static void Label(Rect r, string t) { }
        public static void Label(Rect r, string t, GUIStyle s) { }
        public static bool Button(Rect r, string t) { return false; }
        public static bool Button(Rect r, string t, GUIStyle s) { return false; }
        public static string TextField(Rect r, string t) { return t; }
        public static string TextField(Rect r, string t, int maxLength) { return t; }
        public static string TextField(Rect r, string t, int maxLength, GUIStyle s) { return t; }
        public static string TextField(Rect r, string t, GUIStyle s) { return t; }
        public static float HorizontalSlider(Rect r, float v, float a, float b) { return v; }
        public static bool Toggle(Rect r, bool v, string t) { return v; }
        public static void BeginGroup(Rect r) { }
        public static void EndGroup() { }
        public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect) { return scrollPosition; }
        public static Vector2 BeginScrollView(Rect position, Vector2 scrollPosition, Rect viewRect, bool alwaysShowHorizontal, bool alwaysShowVertical) { return scrollPosition; }
        public static void EndScrollView() { }
        public static void FocusControl(string name) { }
        public static void SetNextControlName(string name) { }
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
    public enum ReflectionProbeMode { Baked = 0, Realtime = 1, Custom = 2 }
    public enum ReflectionProbeRefreshMode { OnAwake, EveryFrame, ViaScripting }
    public enum ReflectionProbeTimeSlicingMode { AllFacesAtOnce, IndividualFaces, NoTimeSlicing }
    public enum ReflectionProbeClearFlags { Skybox = 1, SolidColor = 2 }
    public struct RenderTargetIdentifier { public static implicit operator RenderTargetIdentifier(RenderBuffer b) { return default(RenderTargetIdentifier); } }
    public sealed class CommandBuffer
    {
        public string name { get; set; }
        public void SetRenderTarget(RenderTargetIdentifier[] colors, RenderTargetIdentifier depth) { }
        public void ClearRenderTarget(bool clearDepth, bool clearColor, Color backgroundColor) { }
        public void DrawMesh(Mesh mesh, Matrix4x4 matrix, Material material, int submeshIndex, int shaderPass, MaterialPropertyBlock properties) { }
        public void Release() { }
    }
    public enum ShadowCastingMode { Off = 0, On = 1, TwoSided = 2, ShadowsOnly = 3 }
    public enum IndexFormat { UInt16, UInt32 }
    public enum VertexAttribute { Position, Normal, Tangent, Color, TexCoord0, TexCoord1 }
    public enum VertexAttributeFormat { Float32, Float16, UNorm8, SNorm8, UNorm16, SNorm16 }
    public struct VertexAttributeDescriptor { public VertexAttributeDescriptor(VertexAttribute attribute, VertexAttributeFormat format, int dimension, int stream) { } }
    public enum AmbientMode { Skybox = 0, Trilight = 1, Flat = 3, Custom = 4 }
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
        public static bool enableFrameTimingStats { get; set; }
        public static void SetScriptingBackend(Build.NamedBuildTarget t, ScriptingImplementation s) { }
    }
    public enum ModelImporterAnimationType { None = 0, Legacy = 1, Generic = 2, Human = 3 }
    public class AssetImporter : UnityEngine.Object
    {
        public static AssetImporter GetAtPath(string path) { return null; }
    }
    public class ModelImporter : AssetImporter
    {
        public bool preserveHierarchy { get; set; }
        public bool importCameras { get; set; }
        public bool importLights { get; set; }
        public ModelImporterAnimationType animationType { get; set; }
        public bool importAnimation { get; set; }
        public bool addCollider { get; set; }
        public bool isReadable { get; set; }
    }
    public class TextureImporter : AssetImporter
    {
        public bool mipmapEnabled { get; set; }
        public UnityEngine.FilterMode filterMode { get; set; }
        public UnityEngine.TextureWrapMode wrapMode { get; set; }
        public int anisoLevel { get; set; }
        public int maxTextureSize { get; set; }
    }
    public class AssetImportContext { public void AddObjectToAsset(string identifier, UnityEngine.Object obj) { } }
    public class AssetPostprocessor
    {
        public string assetPath { get; set; }
        public AssetImporter assetImporter { get { return null; } }
        public virtual uint GetVersion() { return 0; }
        public AssetImportContext context { get { return null; } }
    }
    [Flags] public enum ImportAssetOptions { Default = 0, ForceUpdate = 1, ForceSynchronousImport = 8, ImportRecursive = 256 }
    public static class EditorApplication
    {
        public delegate void CallbackFunction();
        public static CallbackFunction delayCall;
        public static void Exit(int returnValue) { }
    }
    public static class EditorUtility { public static void RevealInFinder(string path) { } }
    public struct EditorCurveBinding { public string path; public string propertyName; }
    public static class AnimationUtility
    {
        public static EditorCurveBinding[] GetCurveBindings(UnityEngine.AnimationClip clip) { return null; }
        public static UnityEngine.Object GetAnimatedObject(UnityEngine.GameObject root, EditorCurveBinding binding) { return null; }
    }
    public static class AssetDatabase
    {
        public static UnityEngine.Object[] LoadAllAssetsAtPath(string path) { return null; }
        public static void SaveAssets() { }
        public static void ImportAsset(string path, ImportAssetOptions options) { }
        public static void ImportAsset(string path) { }
        public static string[] FindAssets(string filter, string[] folders) { return null; }
        public static string GUIDToAssetPath(string guid) { return null; }
        public static T LoadAssetAtPath<T>(string path) where T : UnityEngine.Object { return null; }
    }
    public sealed class SerializedProperty
    {
        public int intValue { get; set; }
        public bool boolValue { get; set; }
        public int arraySize { get; set; }
        public UnityEngine.Object objectReferenceValue { get; set; }
        public SerializedProperty GetArrayElementAtIndex(int index) { return null; }
        public void InsertArrayElementAtIndex(int index) { }
    }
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

namespace Unity.Profiling
{
    [Flags]
    public enum ProfilerRecorderOptions { None = 0, Default = 24 }
    public struct ProfilerCategory
    {
        public static ProfilerCategory Render { get { return default(ProfilerCategory); } }
        public static ProfilerCategory Memory { get { return default(ProfilerCategory); } }
    }
    public struct ProfilerRecorder : IDisposable
    {
        public static ProfilerRecorder StartNew(ProfilerCategory category, string statName, int capacity = 1, ProfilerRecorderOptions options = ProfilerRecorderOptions.Default) { return default(ProfilerRecorder); }
        public bool Valid { get { return false; } }
        public long LastValue { get { return 0; } }
        public void Dispose() { }
    }
}
