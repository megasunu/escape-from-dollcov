// 인형 미리 보기(doll_view.sh)에만 쓰는 작은 엔진 흉내. 게임의 인형 코드(DollVisual*.cs, DollMesh.cs, MeshKit.cs …)를 고치지 않고 그대로 컴파일해
// 유니티 없이 짓고 자세를 잡아 보려고, 그 코드가 쓰는 만큼만 만들었다. 셈(왼손 좌표, 회전 순서 z→x→y)은 유니티와 같다.
using System;
using System.Collections.Generic;
using System.Linq;

namespace UnityEngine
{
    public static class Mathf
    {
        public const float PI = (float)Math.PI, Deg2Rad = PI / 180f, Rad2Deg = 180f / PI, Epsilon = 1.4e-45f;
        public static float Sin(float a) => (float)Math.Sin(a); public static float Cos(float a) => (float)Math.Cos(a); public static float Tan(float a) => (float)Math.Tan(a);
        public static float Asin(float a) => (float)Math.Asin(a); public static float Acos(float a) => (float)Math.Acos(a); public static float Atan2(float y, float x) => (float)Math.Atan2(y, x);
        public static float Sqrt(float a) => (float)Math.Sqrt(a); public static float Abs(float a) => Math.Abs(a); public static int Abs(int a) => Math.Abs(a);
        public static float Exp(float a) => (float)Math.Exp(a); public static float Pow(float a, float b) => (float)Math.Pow(a, b); public static float Log(float a) => (float)Math.Log(a);
        public static float Min(float a, float b) => a < b ? a : b; public static float Max(float a, float b) => a > b ? a : b; public static int Min(int a, int b) => Math.Min(a, b); public static int Max(int a, int b) => Math.Max(a, b);
        public static float Max(params float[] a) => a.Max(); public static float Min(params float[] a) => a.Min();
        public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static float InverseLerp(float a, float b, float v) => a == b ? 0f : Clamp01((v - a) / (b - a));
        public static float SmoothStep(float a, float b, float t) { t = Clamp01(t); t = t * t * (3f - 2f * t); return b * t + a * (1f - t); }
        public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d;
        public static float Sign(float a) => a >= 0f ? 1f : -1f; public static float Floor(float a) => (float)Math.Floor(a); public static float Ceil(float a) => (float)Math.Ceiling(a);
        public static int FloorToInt(float a) => (int)Math.Floor(a); public static int CeilToInt(float a) => (int)Math.Ceiling(a); public static int RoundToInt(float a) => (int)Math.Round(a); public static float Round(float a) => (float)Math.Round(a);
        public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0f, l);
        public static float DeltaAngle(float a, float b) { float d = Repeat(b - a, 360f); return d > 180f ? d - 360f : d; }
        public static float LerpAngle(float a, float b, float t) => a + DeltaAngle(a, b) * Clamp01(t);
        public static bool Approximately(float a, float b) => Abs(b - a) < Max(1e-6f * Max(Abs(a), Abs(b)), 1e-37f);
    }

    public struct Vector2
    { public Vector2 normalized { get { float l = (float)Math.Sqrt(x * x + y * y); return l < 1e-5f ? new Vector2(0f, 0f) : new Vector2(x / l, y / l); } }
        public static Vector2 operator /(Vector2 a, float k) => new Vector2(a.x / k, a.y / k);
        public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; }
        public float magnitude => Mathf.Sqrt(x * x + y * y); public float sqrMagnitude => x * x + y * y;
        public static Vector2 operator *(Vector2 a, float k) => new Vector2(a.x * k, a.y * k); public static Vector2 operator *(float k, Vector2 a) => a * k;
        public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y);
        public static Vector2 Lerp(Vector2 a, Vector2 b, float t) { t = Mathf.Clamp01(t); return a + (b - a) * t; }
        public static Vector2 zero => default; public static Vector2 one => new Vector2(1, 1);
    }

    public struct Vector3 : IEquatable<Vector3>
    {
        public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } public Vector3(float x, float y) : this(x, y, 0) { }
        public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 down => new Vector3(0, -1, 0);
        public static Vector3 left => new Vector3(-1, 0, 0); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1);
        public float magnitude => Mathf.Sqrt(sqrMagnitude); public float sqrMagnitude => x * x + y * y + z * z;
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } } public void Normalize() { this = normalized; }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float k) => new Vector3(a.x * k, a.y * k, a.z * k); public static Vector3 operator *(float k, Vector3 a) => a * k; public static Vector3 operator /(Vector3 a, float k) => new Vector3(a.x / k, a.y / k, a.z / k);
        public static bool operator ==(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 9.99999944e-11f; public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public bool Equals(Vector3 o) => x == o.x && y == o.y && z == o.z; public override bool Equals(object o) => o is Vector3 v && Equals(v); public override int GetHashCode() => HashCode.Combine(x, y, z);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z; public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z); public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static float Angle(Vector3 a, Vector3 b) { float d = Mathf.Sqrt(a.sqrMagnitude * b.sqrMagnitude); return d < 1e-15f ? 0f : Mathf.Acos(Mathf.Clamp(Dot(a, b) / d, -1f, 1f)) * Mathf.Rad2Deg; }
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude; public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { float q = Dot(n, n); return q < 1e-15f ? v : v - n * (Dot(v, n) / q); }
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z)); public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y), Mathf.Max(a.z, b.z));
    }

    public struct Vector3Int : IEquatable<Vector3Int> { public int x, y, z; public Vector3Int(int x, int y, int z) { this.x = x; this.y = y; this.z = z; } public bool Equals(Vector3Int o) => x == o.x && y == o.y && z == o.z; public override bool Equals(object o) => o is Vector3Int v && Equals(v); public override int GetHashCode() => HashCode.Combine(x, y, z); }

    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z); public static implicit operator Vector4(Vector3 v) => new Vector4(v.x, v.y, v.z, 0); public float magnitude => Mathf.Sqrt(x * x + y * y + z * z + w * w); }

    public struct Quaternion
    {
        public float x, y, z, w; public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0, 0, 0, 1);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); var t = Vector3.Cross(u, v) * 2f; return v + t * q.w + Vector3.Cross(u, t); }
        public static Quaternion AngleAxis(float deg, Vector3 axis) { axis = axis.normalized; float h = deg * Mathf.Deg2Rad * 0.5f, s = Mathf.Sin(h); return new Quaternion(axis.x * s, axis.y * s, axis.z * s, Mathf.Cos(h)); }
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward); public static Quaternion Euler(Vector3 e) => Euler(e.x, e.y, e.z);
        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);
        public static float Dot(Quaternion a, Quaternion b) => a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w;
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t); float d = Dot(a, b); if (d < 0) { b = new Quaternion(-b.x, -b.y, -b.z, -b.w); d = -d; }
            float p = 1 - t, q = t; if (d < 0.9995f) { float th = Mathf.Acos(d), s = Mathf.Sin(th); p = Mathf.Sin((1 - t) * th) / s; q = Mathf.Sin(t * th) / s; }
            return Norm(new Quaternion(a.x * p + b.x * q, a.y * p + b.y * q, a.z * p + b.z * q, a.w * p + b.w * q));
        }
        static Quaternion Norm(Quaternion q) { float m = Mathf.Sqrt(Dot(q, q)); return new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m); }
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized; var r = Vector3.Cross(up, f); if (r.sqrMagnitude < 1e-12f) return FromToRotation(Vector3.forward, f); r = r.normalized; var u = Vector3.Cross(f, r);
            float a = r.x, b = u.y, c = f.z, tr = a + b + c;
            if (tr > 0) { float s = Mathf.Sqrt(tr + 1f) * 2f; return new Quaternion((u.z - f.y) / s, (f.x - r.z) / s, (r.y - u.x) / s, s * 0.25f); }
            if (a > b && a > c) { float s = Mathf.Sqrt(1f + a - b - c) * 2f; return new Quaternion(s * 0.25f, (r.y + u.x) / s, (r.z + f.x) / s, (u.z - f.y) / s); }
            if (b > c) { float s = Mathf.Sqrt(1f + b - a - c) * 2f; return new Quaternion((r.y + u.x) / s, s * 0.25f, (u.z + f.y) / s, (f.x - r.z) / s); }
            { float s = Mathf.Sqrt(1f + c - a - b) * 2f; return new Quaternion((r.z + f.x) / s, (u.z + f.y) / s, s * 0.25f, (r.y - u.x) / s); }
        }
        public static Quaternion LookRotation(Vector3 f) => LookRotation(f, Vector3.up);
        public static Quaternion FromToRotation(Vector3 a, Vector3 b)
        {
            a = a.normalized; b = b.normalized; float d = Vector3.Dot(a, b);
            if (d > 0.999999f) return identity;
            if (d < -0.999999f) { var ax = Vector3.Cross(Vector3.right, a); if (ax.sqrMagnitude < 1e-6f) ax = Vector3.Cross(Vector3.up, a); return AngleAxis(180f, ax); }
            return AngleAxis(Mathf.Acos(d) * Mathf.Rad2Deg, Vector3.Cross(a, b));
        }
        public Vector3 eulerAngles { get { var f = this * Vector3.forward; float p = Mathf.Asin(Mathf.Clamp(-f.y, -1f, 1f)), yw = Mathf.Atan2(f.x, f.z); var r = Inverse(Euler(p * Mathf.Rad2Deg, yw * Mathf.Rad2Deg, 0)) * (this * Vector3.right); return new Vector3(p * Mathf.Rad2Deg, yw * Mathf.Rad2Deg, Mathf.Atan2(r.y, r.x) * Mathf.Rad2Deg); } }
    }

    public struct Matrix4x4
    {
        public static Matrix4x4 Translate(Vector3 v) => TRS(v, Quaternion.identity, Vector3.one);
        System.Numerics.Matrix4x4 m; // 행 벡터 꼴로 담는다 (전치)
        static Matrix4x4 Of(System.Numerics.Matrix4x4 m) => new Matrix4x4 { m = m };
        public static Matrix4x4 identity => Of(System.Numerics.Matrix4x4.Identity);
        public float this[int r, int c] => (c * 4 + r) switch { 0 => m.M11, 1 => m.M12, 2 => m.M13, 3 => m.M14, 4 => m.M21, 5 => m.M22, 6 => m.M23, 7 => m.M24, 8 => m.M31, 9 => m.M32, 10 => m.M33, 11 => m.M34, 12 => m.M41, 13 => m.M42, 14 => m.M43, _ => m.M44 };
        public static Matrix4x4 TRS(Vector3 t, Quaternion q, Vector3 s)
        {
            Vector3 a = q * new Vector3(s.x, 0, 0), b = q * new Vector3(0, s.y, 0), c = q * new Vector3(0, 0, s.z);
            return Of(new System.Numerics.Matrix4x4(a.x, a.y, a.z, 0, b.x, b.y, b.z, 0, c.x, c.y, c.z, 0, t.x, t.y, t.z, 1));
        }
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => Of(b.m * a.m);
        public Matrix4x4 inverse { get { System.Numerics.Matrix4x4.Invert(m, out var r); return Of(r); } }
        public Matrix4x4 transpose => Of(System.Numerics.Matrix4x4.Transpose(m)); public float determinant => m.GetDeterminant();
        public Vector4 GetColumn(int c) => new Vector4(this[0, c], this[1, c], this[2, c], this[3, c]);
        public Vector3 MultiplyVector(Vector3 v) => new Vector3(m.M11 * v.x + m.M21 * v.y + m.M31 * v.z, m.M12 * v.x + m.M22 * v.y + m.M32 * v.z, m.M13 * v.x + m.M23 * v.y + m.M33 * v.z);
        public Vector3 MultiplyPoint3x4(Vector3 v) => MultiplyVector(v) + new Vector3(m.M41, m.M42, m.M43); public Vector3 MultiplyPoint(Vector3 v) => MultiplyPoint3x4(v);
    }

    public struct Color
    {
        public float r, g, b, a; public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color white => new Color(1, 1, 1); public static Color black => new Color(0, 0, 0); public static Color clear => default;
        public float grayscale => 0.299f * r + 0.587f * g + 0.114f * b;
        static float Lin(float c) => c <= 0.04045f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f); public Color linear => new Color(Lin(r), Lin(g), Lin(b), a);
        public static Color operator *(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a * k); public static Color operator *(Color a, Color b) => new Color(a.r * b.r, a.g * b.g, a.b * b.b, a.a * b.a); public static Color operator +(Color a, Color b) => new Color(a.r + b.r, a.g + b.g, a.b + b.b, a.a + b.a);
        public static Color Lerp(Color x, Color y, float t) { t = Mathf.Clamp01(t); return new Color(x.r + (y.r - x.r) * t, x.g + (y.g - x.g) * t, x.b + (y.b - x.b) * t, x.a + (y.a - x.a) * t); }
        public static Color HSVToRGB(float h, float s, float v) { float f(float n) { float k = (n + h * 6f) % 6f; return v - v * s * Mathf.Max(0f, Mathf.Min(k, 4f - k, 1f)); } return new Color(f(5), f(3), f(1)); }
    }
    public struct Color32 { public byte r, g, b, a; static byte B(float f) => (byte)Math.Round(Mathf.Clamp01(f) * 255f); public static implicit operator Color32(Color c) => new Color32 { r = B(c.r), g = B(c.g), b = B(c.b), a = B(c.a) }; public static implicit operator Color(Color32 c) => new Color(c.r / 255f, c.g / 255f, c.b / 255f, c.a / 255f); public override string ToString() => $"RGBA({r}, {g}, {b}, {a})"; }
    public static class ColorUtility { public static string ToHtmlStringRGB(Color c) { Color32 k = c; return $"{k.r:X2}{k.g:X2}{k.b:X2}"; } }

    public struct Bounds { public Vector3 min, max; public Bounds(Vector3 c, Vector3 s) { min = c - s * 0.5f; max = c + s * 0.5f; } public void Encapsulate(Vector3 p) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); } public Vector3 center => (min + max) * 0.5f; public Vector3 size => max - min; }
    public struct BoneWeight { public int boneIndex0, boneIndex1, boneIndex2, boneIndex3; public float weight0, weight1, weight2, weight3; }

    public class Object
    {
        static int s_Id; readonly int m_Id = ++s_Id; public bool Gone; public string name = "";
        public int GetInstanceID() => m_Id; public override int GetHashCode() => m_Id; public override bool Equals(object o) => ReferenceEquals(this, o) || (o == null && Gone);
        public static bool operator ==(Object a, Object b) => (a is null || a.Gone) ? (b is null || b.Gone) : ReferenceEquals(a, b); public static bool operator !=(Object a, Object b) => !(a == b); public static implicit operator bool(Object o) => o != null;
        public static void Destroy(Object o) { if (o is GameObject g) { g.transform.SetParent(null, false); g.Kill(); } else if (o is Component c) { c.Gone = true; c.gameObject?.Drop(c); } else if (!(o is null)) o.Gone = true; }
        public static Mesh Instantiate(Mesh m) { var c = new Mesh { name = m.name, V = m.V.ToList(), N = m.N.ToList(), C = m.C.ToList(), Uv2 = m.Uv2, boneWeights = m.boneWeights, bindposes = m.bindposes }; c.Subs.Clear(); foreach (var t in m.Subs) c.Subs.Add(t); return c; }
        public static void DestroyImmediate(Object o) => Destroy(o);
    }

    public class Component : Object
    {
        public GameObject gameObject; public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>(); public T[] GetComponents<T>() where T : class => gameObject.All.OfType<T>().ToArray(); public bool TryGetComponent<T>(out T c) where T : class => (c = GetComponent<T>()) != null;
        public T[] GetComponentsInChildren<T>(bool all = false) where T : class { var l = new List<T>(); GetComponentsInChildren(all, l); return l.ToArray(); }
        public void GetComponentsInChildren<T>(bool all, List<T> into) where T : class { into.Clear(); void Go(Transform t) { if (!all && !t.gameObject.activeSelf) return; into.AddRange(t.gameObject.All.OfType<T>()); foreach (Transform c in t) Go(c); } Go(transform); }
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class MonoBehaviour : Behaviour { }

    public class GameObject : Object
    {
        public readonly List<Component> All = new List<Component>(); public Transform transform; public bool activeSelf = true; public int layer;
        public GameObject(string n = "") { name = n; transform = new Transform { gameObject = this, name = n }; All.Add(transform); }
        public void SetActive(bool on) => activeSelf = on; public void Drop(Component c) => All.Remove(c);
        public void Kill() { Gone = true; foreach (var c in All) c.Gone = true; foreach (var k in transform.Kids) k.gameObject.Kill(); }
        public T AddComponent<T>() where T : Component, new() { var c = new T { gameObject = this }; All.Add(c); return c; }
        public T GetComponent<T>() where T : class => All.OfType<T>().FirstOrDefault();
        public static GameObject CreatePrimitive(PrimitiveType t) { var g = new GameObject(t.ToString()); g.AddComponent<MeshFilter>().sharedMesh = Mesh.Basic(t); g.AddComponent<MeshRenderer>().sharedMaterial = new Material(Shader.Find("Standard")); g.AddComponent<Collider>(); return g; }
    }

    public class Transform : Component, System.Collections.IEnumerable
    {
        public readonly List<Transform> Kids = new List<Transform>(); Transform m_Parent; public Vector3 localPosition, localScale = Vector3.one; public Quaternion localRotation = Quaternion.identity;
        public new string name { get => gameObject != null ? gameObject.name : base.name; set { if (gameObject is null) base.name = value; else gameObject.name = value; } }
        public int childCount => Kids.Count; public Transform GetChild(int i) => Kids[i]; public System.Collections.IEnumerator GetEnumerator() => Kids.ToArray().GetEnumerator(); public Transform root => m_Parent == null ? this : m_Parent.root;
        public Transform parent { get => m_Parent; set => SetParent(value, true); }
        public void SetParent(Transform p, bool stay = true) { Vector3 at = position; var r = rotation; m_Parent?.Kids.Remove(this); m_Parent = p; if (!(p is null)) p.Kids.Add(this); if (stay) { position = at; rotation = r; } }
        public Matrix4x4 localToWorldMatrix { get { var m = Matrix4x4.TRS(localPosition, localRotation, localScale); return m_Parent is null ? m : m_Parent.localToWorldMatrix * m; } } public Matrix4x4 worldToLocalMatrix => localToWorldMatrix.inverse;
        public Vector3 position { get => m_Parent is null ? localPosition : m_Parent.TransformPoint(localPosition); set => localPosition = m_Parent is null ? value : m_Parent.InverseTransformPoint(value); }
        public Quaternion rotation { get => m_Parent is null ? localRotation : m_Parent.rotation * localRotation; set => localRotation = m_Parent is null ? value : Quaternion.Inverse(m_Parent.rotation) * value; }
        public Vector3 lossyScale => m_Parent is null ? localScale : Vector3.Scale(m_Parent.lossyScale, localScale); public Vector3 eulerAngles => rotation.eulerAngles;
        public Vector3 forward => rotation * Vector3.forward; public Vector3 up => rotation * Vector3.up; public Vector3 right => rotation * Vector3.right;
        public Vector3 TransformPoint(Vector3 p) => localToWorldMatrix.MultiplyPoint3x4(p); public Vector3 InverseTransformPoint(Vector3 p) => worldToLocalMatrix.MultiplyPoint3x4(p); public Vector3 TransformVector(Vector3 v) => localToWorldMatrix.MultiplyVector(v);
        public Vector3 TransformDirection(Vector3 v) => rotation * v; public Vector3 InverseTransformDirection(Vector3 v) => Quaternion.Inverse(rotation) * v;
        public void Rotate(Vector3 e, Space s) => rotation = Quaternion.Euler(e) * rotation; public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
    }

    public enum Space { World, Self } public enum PrimitiveType { Sphere, Capsule, Cylinder, Cube, Plane, Quad } public enum SkinQuality { Auto = 0, Bone1 = 1, Bone2 = 2, Bone4 = 4 } public enum ColorSpace { Gamma, Linear }
    public enum TextureFormat { RGBA32 } public enum TextureWrapMode { Clamp } public enum FilterMode { Bilinear, Trilinear }
    public class Collider : Component { public bool enabled = true, isTrigger; }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class Renderer : Component
    {
        public Material[] sharedMaterials = new Material[0]; public Material sharedMaterial { get => sharedMaterials.Length > 0 ? sharedMaterials[0] : null; set => sharedMaterials = new[] { value }; }
        public void GetSharedMaterials(List<Material> l) { l.Clear(); l.AddRange(sharedMaterials); } public bool enabled = true, receiveShadows, forceRenderingOff, isVisible = true;
        public Rendering.ShadowCastingMode shadowCastingMode; public Rendering.LightProbeUsage lightProbeUsage; public Rendering.ReflectionProbeUsage reflectionProbeUsage;
    }
    public class MeshRenderer : Renderer { }
    public class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh; public Transform[] bones; public SkinQuality quality; public bool skinnedMotionVectors; public Bounds localBounds; public void SetBlendShapeWeight(int i, float w) { } }
    public class Camera : Behaviour { public static Camera main => null; public float fieldOfView = 60f; }
    public static class Screen { public static int width = 1600, height = 1200; } public static class QualitySettings { public static ColorSpace activeColorSpace = ColorSpace.Gamma; }
    public static class Time { public static float time = 10f, deltaTime = 0.02f; public static float unscaledTime => time; }
    public static class Random { public static System.Random R = new System.Random(1); public static float value => (float)R.NextDouble(); public static float Range(float a, float b) => a + (b - a) * value; public static int Range(int a, int b) => R.Next(a, b); }

    public class Shader : Object
    {
        static readonly Dictionary<string, int> s_Ids = new Dictionary<string, int>(); public static int PropertyToID(string n) { if (!s_Ids.TryGetValue(n, out int i)) s_Ids[n] = i = s_Ids.Count; return i; }
        static readonly Dictionary<string, Shader> s_All = new Dictionary<string, Shader>(); public static Shader Find(string n) { if (!s_All.TryGetValue(n, out var s)) s_All[n] = s = new Shader { name = n }; return s; }
    }
    public class Material : Object
    {
        readonly Dictionary<int, Color> m_C = new Dictionary<int, Color>(); readonly Dictionary<int, float> m_F = new Dictionary<int, float>(); public Shader shader; public Texture2D mainTexture;
        public Material(Shader s) { shader = s; } public Material(Material m) { shader = m.shader; foreach (var k in m.m_C) m_C[k.Key] = k.Value; foreach (var k in m.m_F) m_F[k.Key] = k.Value; }
        public Color color { get => GetColor("_Color"); set => SetColor("_Color", value); } public bool HasProperty(string n) => true;
        public void SetColor(string n, Color c) => m_C[Shader.PropertyToID(n)] = c; public void SetTexture(string n, Texture2D t) { } public void SetFloat(string n, float f) => m_F[Shader.PropertyToID(n)] = f;
        public Color GetColor(string n) => GetColor(Shader.PropertyToID(n)); public Color GetColor(int i) => m_C.TryGetValue(i, out var c) ? c : Color.white; public float GetFloat(int i) => m_F.TryGetValue(i, out var f) ? f : 0f;
    }
    public class Texture2D : Object { public int width, height; public Color[] Pixels; public TextureWrapMode wrapMode; public FilterMode filterMode; public int anisoLevel; public Texture2D(int w, int h, TextureFormat f, bool mips) { width = w; height = h; } public void SetPixels(Color[] c) => Pixels = (Color[])c.Clone(); public void Apply(bool a, bool b) { } public Texture2D(int w, int h, TextureFormat f, bool mips, bool linear) : this(w, h, f, mips) { } public bool LoadImage(byte[] d, bool x) => true; }

    public class Mesh : Object
    {
        public List<Vector3> V = new List<Vector3>(), N = new List<Vector3>(); public List<Color> C = new List<Color>(); public readonly List<Vector4>[] Uv4 = new List<Vector4>[4]; public List<Vector2> Uv2; public List<List<int>> Subs = new List<List<int>> { new List<int>() };
        public BoneWeight[] boneWeights = new BoneWeight[0]; public Matrix4x4[] bindposes; public Bounds bounds; public Rendering.IndexFormat indexFormat;
        static readonly Dictionary<PrimitiveType, Mesh> s_Basic = new Dictionary<PrimitiveType, Mesh>();
        public static Mesh Basic(PrimitiveType t)
        {
            if (s_Basic.TryGetValue(t, out var m)) return m; m = new Mesh { name = t.ToString() };
            if (t == PrimitiveType.Quad) { m.V = new List<Vector3> { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0) }; m.N = Enumerable.Repeat(Vector3.back, 4).ToList(); m.Uv2 = new List<Vector2> { new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 1), new Vector2(1, 1) }; m.Subs[0] = new List<int> { 0, 3, 1, 3, 0, 2 }; }
            return s_Basic[t] = m;
        }
        public Vector3[] vertices { get => V.ToArray(); set => V = value.ToList(); } public Vector2[] uv { set => Uv2 = value.ToList(); } public void AddBlendShapeFrame(string n, float w, Vector3[] v, Vector3[] a, Vector3[] b) { } public Vector3[] normals { get => N.ToArray(); set => N = value.ToList(); } public int vertexCount => V.Count;
        public int subMeshCount { get => Subs.Count; set { while (Subs.Count < value) Subs.Add(new List<int>()); while (Subs.Count > value) Subs.RemoveAt(Subs.Count - 1); } }
        public void SetVertices(IList<Vector3> v) => V = v.ToList(); public void SetNormals(IList<Vector3> v) => N = v.ToList(); public void SetVertices(Vector3[] v, int a, int n, Rendering.MeshUpdateFlags f) => V = v.ToList(); public void SetNormals(Vector3[] v, int a, int n, Rendering.MeshUpdateFlags f) => N = v.ToList();
        public void SetColors(IList<Color> c) => C = c.ToList(); public void SetUVs(int i, IList<Vector4> u) => Uv4[i] = u.ToList(); public void SetUVs(int i, IList<Vector2> u) => Uv2 = u.ToList(); public void SetTriangles(IList<int> t, int s, bool b) => SetTriangles(t, s); public void SetTriangles(IList<int> t, int s) { while (Subs.Count <= s) Subs.Add(new List<int>()); Subs[s] = t.ToList(); }
        public void GetVertices(List<Vector3> l) { l.Clear(); l.AddRange(V); } public void GetNormals(List<Vector3> l) { l.Clear(); l.AddRange(N); } public void GetColors(List<Color> l) { l.Clear(); l.AddRange(C); } public void GetTriangles(List<int> l, int s) { l.Clear(); l.AddRange(Subs[s]); }
        public void RecalculateBounds() { if (V.Count == 0) return; bounds = new Bounds(V[0], Vector3.zero); foreach (var p in V) bounds.Encapsulate(p); } public void MarkDynamic() { }
        public void RecalculateNormals() { var n = new Vector3[V.Count]; foreach (var t in Subs) for (int i = 0; i < t.Count; i += 3) { var f = Vector3.Cross(V[t[i + 1]] - V[t[i]], V[t[i + 2]] - V[t[i]]); n[t[i]] += f; n[t[i + 1]] += f; n[t[i + 2]] += f; } for (int i = 0; i < n.Length; i++) { float m = n[i].magnitude; n[i] = m > 1e-12f ? n[i] / m : Vector3.zero; } N = n.ToList(); }
    }
}

namespace UnityEngine.Rendering { public enum ShadowCastingMode { Off, On } public enum LightProbeUsage { Off } public enum ReflectionProbeUsage { Off } public enum IndexFormat { UInt16, UInt32 } [Flags] public enum MeshUpdateFlags { Default = 0, DontValidateIndices = 1, DontRecalculateBounds = 8 } }

namespace Dollcov.Game
{
    using UnityEngine; using Dollcov.Core.Health;
    /// <summary>게임의 나머지 부분 가운데 인형 코드가 이름을 부르는 것들 (빈 껍데기).</summary>
    public class Actor : MonoBehaviour { public HealthModel Health; public bool IsTreating => false; public bool IsReloadingGun => false; }
    public class AnatomyTag : MonoBehaviour { public string[] SubParts; }
    public static class Anatomy { public static void Show(Transform t, bool on, Dictionary<Renderer, Material[]> saved) { } }
    public static class Fx { public static void Dust(Vector3 p, float k, Color c) { } }
    public class Gun { public bool IsUnder, IsReloading; public float ReloadProgress; public Dollcov.Core.Items.ItemInstance Item; public Dollcov.Core.Items.WeaponStats Stats; }
}
