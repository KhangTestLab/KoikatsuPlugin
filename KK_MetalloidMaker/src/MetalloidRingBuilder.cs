using System;
using System.Collections.Generic;
using UnityEngine;

namespace KK_MetalloidMaker
{
    /// <summary>
    /// Builds and manages the signature glowing cyan chest rings (torus + bottom bead)
    /// seen across Marble_Dragon's Metal Sun Metalloids, anchored to Koikatsu's nipple accessory bones
    /// so they move naturally with bust physics, poses, and animations.
    /// </summary>
    public class MetalloidRingBuilder
    {
        private const string LeftRingName = "KK_Metalloid_ChestRing_L";
        private const string RightRingName = "KK_Metalloid_ChestRing_R";

        private static Mesh _sharedRingMesh;

        private GameObject _leftRing;
        private GameObject _rightRing;
        private Material _ringMat;

        public void UpdateRings(ChaControl chaControl, MetalloidData data, bool showLeft, bool showRight)
        {
            if (chaControl == null || data == null || !data.Enabled || !data.GlowingChestRings || (!showLeft && !showRight))
            {
                DestroyRings();
                return;
            }

            // Skip male characters if bones don't exist
            Transform leftBone = showLeft ? FindAnchorBone(chaControl, true) : null;
            Transform rightBone = showRight ? FindAnchorBone(chaControl, false) : null;

            if (leftBone == null && rightBone == null)
            {
                DestroyRings();
                return;
            }

            EnsureMaterial();
            UpdateMaterialProperties(data);

            if (leftBone != null)
            {
                _leftRing = EnsureRingObject(_leftRing, LeftRingName, leftBone);
                ApplyRingTransform(_leftRing, data);
            }
            else if (_leftRing != null)
            {
                UnityEngine.Object.Destroy(_leftRing);
                _leftRing = null;
            }

            if (rightBone != null)
            {
                _rightRing = EnsureRingObject(_rightRing, RightRingName, rightBone);
                ApplyRingTransform(_rightRing, data);
            }
            else if (_rightRing != null)
            {
                UnityEngine.Object.Destroy(_rightRing);
                _rightRing = null;
            }
        }

        public void DestroyRings()
        {
            if (_leftRing != null)
            {
                UnityEngine.Object.Destroy(_leftRing);
                _leftRing = null;
            }
            if (_rightRing != null)
            {
                UnityEngine.Object.Destroy(_rightRing);
                _rightRing = null;
            }
            if (_ringMat != null)
            {
                UnityEngine.Object.Destroy(_ringMat);
                _ringMat = null;
            }
        }

        private GameObject EnsureRingObject(GameObject existing, string objName, Transform parentBone)
        {
            if (existing != null)
            {
                if (existing.transform.parent != parentBone)
                    existing.transform.SetParent(parentBone, false);
                existing.SetActive(true);
                return existing;
            }

            // Clean any orphaned ring with same name
            Transform prev = parentBone.Find(objName);
            if (prev != null)
                UnityEngine.Object.Destroy(prev.gameObject);

            GameObject go = new GameObject(objName);
            go.layer = parentBone.gameObject.layer;
            go.transform.SetParent(parentBone, false);

            MeshFilter mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = GetOrCreateRingMesh();

            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _ringMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            return go;
        }

        private static void ApplyRingTransform(GameObject ring, MetalloidData data)
        {
            if (ring == null)
                return;

            // Default torus sits slightly below the nipple center (pendant ring style matching TMSR screenshots)
            float scale = Mathf.Clamp(data.ChestRingScale, 0.3f, 2.5f);
            ring.transform.localPosition = new Vector3(0f, -0.008f * scale, 0.004f + data.ChestRingOffsetZ);
            ring.transform.localRotation = Quaternion.identity;
            ring.transform.localScale = new Vector3(scale, scale, scale);
        }

        private void EnsureMaterial()
        {
            if (_ringMat != null)
                return;

            Shader std = Shader.Find("Standard");
            _ringMat = new Material(std != null ? std : Shader.Find("Unlit/Color"));
            _ringMat.name = "KK_Metalloid_CyanRingMat";
        }

        private void UpdateMaterialProperties(MetalloidData data)
        {
            if (_ringMat == null)
                return;

            Color glowCol = data.EyeGlowColor;
            glowCol.a = 1f;
            float intensity = Mathf.Max(0.4f, data.EyeGlowIntensity * 1.15f);

            if (_ringMat.HasProperty("_Color"))
                _ringMat.SetColor("_Color", glowCol);
            if (_ringMat.HasProperty("_Metallic"))
                _ringMat.SetFloat("_Metallic", 0.25f);
            if (_ringMat.HasProperty("_Glossiness"))
                _ringMat.SetFloat("_Glossiness", 0.9f);

            _ringMat.EnableKeyword("_EMISSION");
            if (_ringMat.HasProperty("_EmissionColor"))
            {
                Color hdr = glowCol * intensity;
                hdr.a = 1f;
                _ringMat.SetColor("_EmissionColor", hdr);
            }
        }

        private static Transform FindAnchorBone(ChaControl chaControl, bool left)
        {
            if (chaControl == null || chaControl.objBodyBone == null)
                return null;

            string suffix = left ? "_L" : "_R";
            string[] candidates = new string[]
            {
                "cf_s_bnipacc" + suffix,
                "cf_s_bnip02" + suffix,
                "cf_s_bnip01" + suffix,
                "cf_s_bust03" + suffix
            };

            Transform root = chaControl.objBodyBone.transform;
            for (int i = 0; i < candidates.Length; i++)
            {
                Transform found = FindDeepChild(root, candidates[i]);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            if (parent == null)
                return null;
            if (parent.name == name)
                return parent;

            int count = parent.childCount;
            for (int i = 0; i < count; i++)
            {
                Transform res = FindDeepChild(parent.GetChild(i), name);
                if (res != null)
                    return res;
            }
            return null;
        }

        /// <summary>
        /// Generates a smooth torus ring + tiny bottom bead mesh (XY plane, radius ~1.6cm).
        /// </summary>
        private static Mesh GetOrCreateRingMesh()
        {
            if (_sharedRingMesh != null)
                return _sharedRingMesh;

            const float majorR = 0.016f;
            const float minorR = 0.0017f;
            const int mainSegs = 28;
            const int tubeSegs = 10;

            List<Vector3> verts = new List<Vector3>();
            List<Vector3> normals = new List<Vector3>();
            List<int> tris = new List<int>();

            // 1. Torus in XY plane
            for (int i = 0; i <= mainSegs; i++)
            {
                float theta = (i % mainSegs) * Mathf.PI * 2f / mainSegs;
                float cosT = Mathf.Cos(theta);
                float sinT = Mathf.Sin(theta);
                Vector3 center = new Vector3(cosT * majorR, sinT * majorR, 0f);

                for (int j = 0; j <= tubeSegs; j++)
                {
                    float phi = (j % tubeSegs) * Mathf.PI * 2f / tubeSegs;
                    float cosP = Mathf.Cos(phi);
                    float sinP = Mathf.Sin(phi);

                    Vector3 n = new Vector3(cosT * cosP, sinT * cosP, sinP);
                    verts.Add(center + n * minorR);
                    normals.Add(n);
                }
            }

            int stride = tubeSegs + 1;
            for (int i = 0; i < mainSegs; i++)
            {
                for (int j = 0; j < tubeSegs; j++)
                {
                    int a = i * stride + j;
                    int b = (i + 1) * stride + j;
                    int c = (i + 1) * stride + (j + 1);
                    int d = i * stride + (j + 1);

                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(a); tris.Add(c); tris.Add(d);
                }
            }

            // 2. Small bead at bottom of ring (0, -majorR, 0) matching the signature TMSR ring bead
            int beadStart = verts.Count;
            const float beadR = 0.0033f;
            const int latSegs = 8;
            const int lonSegs = 12;
            Vector3 beadCenter = new Vector3(0f, -majorR, 0f);

            for (int lat = 0; lat <= latSegs; lat++)
            {
                float a1 = Mathf.PI * lat / latSegs;
                float sin1 = Mathf.Sin(a1);
                float cos1 = Mathf.Cos(a1);

                for (int lon = 0; lon <= lonSegs; lon++)
                {
                    float a2 = 2f * Mathf.PI * lon / lonSegs;
                    Vector3 n = new Vector3(sin1 * Mathf.Cos(a2), cos1, sin1 * Mathf.Sin(a2));
                    verts.Add(beadCenter + n * beadR);
                    normals.Add(n);
                }
            }

            int bStride = lonSegs + 1;
            for (int lat = 0; lat < latSegs; lat++)
            {
                for (int lon = 0; lon < lonSegs; lon++)
                {
                    int a = beadStart + lat * bStride + lon;
                    int b = beadStart + (lat + 1) * bStride + lon;
                    int c = beadStart + (lat + 1) * bStride + (lon + 1);
                    int d = beadStart + lat * bStride + (lon + 1);

                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(a); tris.Add(d); tris.Add(c);
                }
            }

            Mesh mesh = new Mesh();
            mesh.name = "KK_Metalloid_CyanRingMesh";
            mesh.vertices = verts.ToArray();
            mesh.normals = normals.ToArray();
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();

            _sharedRingMesh = mesh;
            return _sharedRingMesh;
        }
    }
}
