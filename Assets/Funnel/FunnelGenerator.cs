using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FunnelGenerator : MonoBehaviour
{
    [Header("Funnel Shape")]
    public float topRadius = 2f;
    public float bottomRadius = 0.5f;
    public float coneHeight = 2f;
    public float tubeHeight = 3f;
    public float thickness = 0.2f;
    public int segments = 32;

    [Header("Rendering")]
    public Material material;
    public float textureScale = 1f;

    private Mesh mesh;

    void Start()
    {
        GenerateMesh();
        ApplyMaterial();
    }

    void OnValidate()
    {
        GenerateMesh();
        ApplyMaterial();
    }

    public void GenerateMesh()
    {
        mesh = new Mesh();
        mesh.name = "Thick Funnel";

        List<Vector3> verts = new List<Vector3>();
        List<int> tris = new List<int>();

        // === BUILD CONE OUTER SURFACE ===
        int coneOuterStart = verts.Count;
        BuildConeOuter(verts, tris);

        // === BUILD CONE INNER SURFACE ===
        int coneInnerStart = verts.Count;
        BuildConeInner(verts, tris);

        // === BUILD TUBE OUTER SURFACE ===
        int tubeOuterStart = verts.Count;
        BuildTubeOuter(verts, tris);

        // === BUILD TUBE INNER SURFACE ===
        int tubeInnerStart = verts.Count;
        BuildTubeInner(verts, tris);

        // === BUILD RIMS ===
        BuildTopRim(verts, tris, coneOuterStart, coneInnerStart);
        BuildMiddleRim(verts, tris, coneOuterStart, coneInnerStart, tubeOuterStart, tubeInnerStart);
        BuildBottomRim(verts, tris, tubeOuterStart, tubeInnerStart);

        // === CONNECT OUTER TO INNER SURFACES ===
        ConnectSurfaces(verts, tris, coneOuterStart, coneInnerStart);
        ConnectSurfaces(verts, tris, tubeOuterStart, tubeInnerStart);

        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().mesh = mesh;
    }

    void BuildConeOuter(List<Vector3> verts, List<int> tris)
    {
        int startIdx = verts.Count;

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            float angle = t * Mathf.PI * 2;

            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            Vector3 top = new Vector3(cos * topRadius, coneHeight, sin * topRadius);
            Vector3 bottom = new Vector3(cos * bottomRadius, 0, sin * bottomRadius);

            verts.Add(top);
            verts.Add(bottom);
        }

        // Cone outer surface - counter-clockwise from outside
        for (int i = 0; i < segments; i++)
        {
            int start = startIdx + i * 2;

            tris.Add(start);
            tris.Add(start + 1);
            tris.Add(start + 2);

            tris.Add(start + 2);
            tris.Add(start + 1);
            tris.Add(start + 3);
        }
    }

    void BuildConeInner(List<Vector3> verts, List<Vector3> normals)
    {
        int startIdx = verts.Count;
        List<Vector3> outerVerts = new List<Vector3>();
        List<Vector3> outerNormals = new List<Vector3>();

        // Retrieve the outer cone vertices we just added
        for (int i = 0; i < (segments + 1) * 2; i++)
        {
            outerVerts.Add(verts[startIdx - (segments + 1) * 2 + i]);
            outerNormals.Add(normals[normals.Count - (segments + 1) * 2 + i]);
        }

        // Create inner surface by offsetting inward
        for (int i = 0; i < outerVerts.Count; i++)
        {
            verts.Add(outerVerts[i] - outerNormals[i] * thickness);
            normals.Add(-outerNormals[i]); // Reverse normals for inner surface
        }
    }

    void BuildTubeOuter(List<Vector3> verts, List<int> tris)
    {
        int startIdx = verts.Count;

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            float angle = t * Mathf.PI * 2;

            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            Vector3 top = new Vector3(cos * bottomRadius, 0, sin * bottomRadius);
            Vector3 bottom = new Vector3(cos * bottomRadius, -tubeHeight, sin * bottomRadius);

            verts.Add(top);
            verts.Add(bottom);
        }

        // Tube outer surface - counter-clockwise from outside
        for (int i = 0; i < segments; i++)
        {
            int start = startIdx + i * 2;

            tris.Add(start);
            tris.Add(start + 2);
            tris.Add(start + 1);

            tris.Add(start + 2);
            tris.Add(start + 3);
            tris.Add(start + 1);
        }
    }

    void BuildTubeInner(List<Vector3> verts, List<int> tris)
    {
        int startIdx = verts.Count;

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            float angle = t * Mathf.PI * 2;

            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            Vector3 normal = new Vector3(cos, 0, sin);

            Vector3 top = new Vector3(cos * bottomRadius, 0, sin * bottomRadius);
            Vector3 bottom = new Vector3(cos * bottomRadius, -tubeHeight, sin * bottomRadius);

            // Offset outward
            Vector3 offsetTop = top + normal * thickness;
            Vector3 offsetBottom = bottom + normal * thickness;

            verts.Add(offsetTop);
            verts.Add(offsetBottom);
        }

        // Tube inner surface - clockwise from outside (reversed)
        for (int i = 0; i < segments; i++)
        {
            int start = startIdx + i * 2;

            tris.Add(start);
            tris.Add(start + 1);
            tris.Add(start + 2);

            tris.Add(start + 2);
            tris.Add(start + 1);
            tris.Add(start + 3);
        }
    }

    void ConnectSurfaces(List<Vector3> verts, List<int> tris, int outerStart, int innerStart)
    {
        for (int i = 0; i < segments; i++)
        {
            int o0 = outerStart + i * 2 + 1;
            int o1 = outerStart + (i + 1) * 2 + 1;
            int i0 = innerStart + i * 2 + 1;
            int i1 = innerStart + (i + 1) * 2 + 1;

            tris.Add(o0); tris.Add(i0); tris.Add(o1);
            tris.Add(o1); tris.Add(i0); tris.Add(i1);
        }
    }

    void BuildTopRim(List<Vector3> verts, List<int> tris, int outerStart, int innerStart)
    {
        for (int i = 0; i < segments; i++)
        {
            int o0 = outerStart + i * 2;
            int o1 = outerStart + (i + 1) * 2;
            int i0 = innerStart + i * 2;
            int i1 = innerStart + (i + 1) * 2;

            tris.Add(o0); tris.Add(i0); tris.Add(o1);
            tris.Add(o1); tris.Add(i0); tris.Add(i1);
        }
    }

    void BuildMiddleRim(List<Vector3> verts, List<int> tris, int coneOuterStart, int coneInnerStart, int tubeOuterStart, int tubeInnerStart)
    {
        for (int i = 0; i < segments; i++)
        {
            int co = coneOuterStart + (i + 1) * 2 - 1;
            int ci = coneInnerStart + (i + 1) * 2 - 1;
            int to = tubeOuterStart + i * 2;
            int ti = tubeInnerStart + i * 2;

            tris.Add(co); tris.Add(ci); tris.Add(to);
            tris.Add(to); tris.Add(ci); tris.Add(ti);
        }
    }

    void BuildBottomRim(List<Vector3> verts, List<int> tris, int outerStart, int innerStart)
    {
        for (int i = 0; i < segments; i++)
        {
            int o0 = outerStart + i * 2 + 1;
            int o1 = outerStart + (i + 1) * 2 + 1;
            int i0 = innerStart + i * 2 + 1;
            int i1 = innerStart + (i + 1) * 2 + 1;

            tris.Add(o0); tris.Add(o1); tris.Add(i0);
            tris.Add(o1); tris.Add(i1); tris.Add(i0);
        }
    }

    void ApplyMaterial()
    {
        if (material != null)
        {
            var renderer = GetComponent<MeshRenderer>();
            renderer.material = material;
            ApplyTextureScale();
        }
    }

    public void ApplyTextureScale()
    {
        GetComponent<MeshRenderer>().material.mainTextureScale =
            new Vector2(textureScale, textureScale);
    }

    void Update()
    {
        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            textureScale *= 1.25f;
            ApplyTextureScale();
        }
    }

    [System.Serializable]
    public class FunnelData
    {
        public float topRadius;
        public float bottomRadius;
        public float coneHeight;
        public float tubeHeight;
        public float thickness;
        public float segments;
    }

    public void Save(string path)
    {
        FunnelData data = new FunnelData()
        {
            topRadius = topRadius,
            bottomRadius = bottomRadius,
            coneHeight = coneHeight,
            tubeHeight = tubeHeight,
            thickness = thickness,
            segments = segments
        };

        File.WriteAllText(path, JsonUtility.ToJson(data, true));
    }

    public void Load(string path)
    {
        if (!File.Exists(path)) return;

        FunnelData data = JsonUtility.FromJson<FunnelData>(File.ReadAllText(path));

        topRadius = data.topRadius;
        bottomRadius = data.bottomRadius;
        coneHeight = data.coneHeight;
        tubeHeight = data.tubeHeight;
        thickness = data.thickness;
        segments = (int)data.segments;

        GenerateMesh();
    }
}