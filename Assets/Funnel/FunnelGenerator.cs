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

    [Header("Debug Materials")]
    public Material redMaterial;
    public Material blueMaterial;
    public Material greenMaterial;
    public Material yellowMaterial;
    public Material cyanMaterial;
    public Material magentaMaterial;

    private Mesh mesh;

    // Edge ring tracking
    private struct EdgeRing
    {
        public string name;
        public List<int> vertexIndices;

        public EdgeRing(string name, List<int> vertexIndices)
        {
            this.name = name;
            this.vertexIndices = new List<int>(vertexIndices);
        }
    }

    private Dictionary<string, EdgeRing> edgeRings = new Dictionary<string, EdgeRing>();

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
        edgeRings.Clear();

        // === BUILD CONE OUTER SURFACE ===
        int coneOuterStart = verts.Count;
        BuildConeOuter(verts, tris);
        RegisterConeOuterEdges(verts, coneOuterStart);

        // === BUILD CONE INNER SURFACE ===
        int coneInnerStart = verts.Count;
        BuildConeInner(verts, tris);
        RegisterConeInnerEdges(verts, coneInnerStart);

        // === BUILD TUBE OUTER SURFACE ===
        int tubeOuterStart = verts.Count;
        BuildTubeOuter(verts, tris);
        RegisterTubeOuterEdges(verts, tubeOuterStart);

        // === BUILD TUBE INNER SURFACE ===
        int tubeInnerStart = verts.Count;
        BuildTubeInner(verts, tris);
        RegisterTubeInnerEdges(verts, tubeInnerStart);

        // === BUILD RIMS ===
        BuildTopRim(verts, tris, coneOuterStart, coneInnerStart);
        BuildBottomRim(verts, tris, tubeOuterStart, tubeInnerStart);

        // === CONNECT SURFACES ===
        ConnectSurfaces(verts, tris, coneOuterStart, coneInnerStart);
        ConnectSurfaces(verts, tris, tubeOuterStart, tubeInnerStart);
        ConnectEdgeRings(verts, tris, "Cone Bottom Exterior", "Tube Top Exterior");
        ConnectEdgeRings(verts, tris, "Cone Bottom Interior", "Tube Top Interior");

        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().mesh = mesh;

        // === DEBUG VISUALIZATION - Create separate debug mesh ===
        CreateDebugVisualization(verts);
    }

    void CreateDebugVisualization(List<Vector3> verts)
    {
        List<Vector3> debugVerts = new List<Vector3>();
        Dictionary<string, List<int>> ringTriangles = new Dictionary<string, List<int>>();

        string[] ringNames = { "Cone Top Exterior", "Tube Top Exterior", "Cone Bottom Exterior", "Tube Top Interior", "Cone Bottom Interior", "Cone Top Interior" };

        // Initialize ring triangle groups
        foreach (string ringName in ringNames)
        {
            ringTriangles[ringName] = new List<int>();
        }

        // Create spheres for each ring
        if (edgeRings.ContainsKey("Cone Top Exterior"))
        {
            var ring = edgeRings["Cone Top Exterior"];
            for (int i = 0; i < ring.vertexIndices.Count; i += 4)
            {
                AddDebugSphere(debugVerts, ringTriangles["Cone Top Exterior"], verts[ring.vertexIndices[i]], 0.1f);
            }
        }

        if (edgeRings.ContainsKey("Tube Top Exterior"))
        {
            var ring = edgeRings["Tube Top Exterior"];
            for (int i = 0; i < ring.vertexIndices.Count; i += 4)
            {
                AddDebugSphere(debugVerts, ringTriangles["Tube Top Exterior"], verts[ring.vertexIndices[i]], 0.1f);
            }
        }

        if (edgeRings.ContainsKey("Cone Bottom Exterior"))
        {
            var ring = edgeRings["Cone Bottom Exterior"];
            for (int i = 0; i < ring.vertexIndices.Count; i += 4)
            {
                AddDebugSphere(debugVerts, ringTriangles["Cone Bottom Exterior"], verts[ring.vertexIndices[i]], 0.1f);
            }
        }

        if (edgeRings.ContainsKey("Tube Top Interior"))
        {
            var ring = edgeRings["Tube Top Interior"];
            for (int i = 0; i < ring.vertexIndices.Count; i += 4)
            {
                AddDebugSphere(debugVerts, ringTriangles["Tube Top Interior"], verts[ring.vertexIndices[i]], 0.1f);
            }
        }

        if (edgeRings.ContainsKey("Cone Bottom Interior"))
        {
            var ring = edgeRings["Cone Bottom Interior"];
            for (int i = 0; i < ring.vertexIndices.Count; i += 4)
            {
                AddDebugSphere(debugVerts, ringTriangles["Cone Bottom Interior"], verts[ring.vertexIndices[i]], 0.1f);
            }
        }

        if (edgeRings.ContainsKey("Cone Top Interior"))
        {
            var ring = edgeRings["Cone Top Interior"];
            for (int i = 0; i < ring.vertexIndices.Count; i += 4)
            {
                AddDebugSphere(debugVerts, ringTriangles["Cone Top Interior"], verts[ring.vertexIndices[i]], 0.1f);
            }
        }

        // Create debug mesh object if it doesn't exist
        if (debugMeshObject == null)
        {
            debugMeshObject = new GameObject("DebugVisualization");
            debugMeshObject.transform.parent = transform;
            debugMeshObject.transform.localPosition = Vector3.zero;
            debugMeshObject.AddComponent<MeshFilter>();
            debugMeshObject.AddComponent<MeshRenderer>();
        }

        debugMesh = new Mesh();
        debugMesh.name = "Debug Visualization";
        debugMesh.SetVertices(debugVerts);
        debugMesh.RecalculateBounds();

        // Set up submeshes for each ring and assign materials
        int submeshIndex = 0;
        Material[] materials = new Material[ringNames.Length];

        if (ringTriangles["Cone Top Exterior"].Count > 0)
        {
            debugMesh.SetTriangles(ringTriangles["Cone Top Exterior"], submeshIndex);
            materials[submeshIndex] = redMaterial;
            submeshIndex++;
        }

        if (ringTriangles["Tube Top Exterior"].Count > 0)
        {
            debugMesh.SetTriangles(ringTriangles["Tube Top Exterior"], submeshIndex);
            materials[submeshIndex] = blueMaterial;
            submeshIndex++;
        }

        if (ringTriangles["Cone Bottom Exterior"].Count > 0)
        {
            debugMesh.SetTriangles(ringTriangles["Cone Bottom Exterior"], submeshIndex);
            materials[submeshIndex] = greenMaterial;
            submeshIndex++;
        }

        if (ringTriangles["Tube Top Interior"].Count > 0)
        {
            debugMesh.SetTriangles(ringTriangles["Tube Top Interior"], submeshIndex);
            materials[submeshIndex] = yellowMaterial;
            submeshIndex++;
        }

        if (ringTriangles["Cone Bottom Interior"].Count > 0)
        {
            debugMesh.SetTriangles(ringTriangles["Cone Bottom Interior"], submeshIndex);
            materials[submeshIndex] = cyanMaterial;
            submeshIndex++;
        }

        if (ringTriangles["Cone Top Interior"].Count > 0)
        {
            debugMesh.SetTriangles(ringTriangles["Cone Top Interior"], submeshIndex);
            materials[submeshIndex] = magentaMaterial;
            submeshIndex++;
        }

        debugMesh.RecalculateNormals();
        
        // Trim materials array to only used submeshes
        System.Array.Resize(ref materials, submeshIndex);
        debugMeshObject.GetComponent<MeshRenderer>().materials = materials;
        debugMeshObject.GetComponent<MeshFilter>().mesh = debugMesh;
    }

    Material CreateColorMaterial(Color color)
    {
        Material mat = new Material(Shader.Find("Standard"));
        mat.color = color;
        mat.SetFloat("_Glossiness", 0.8f);
        return mat;
    }

    void AddDebugSphere(List<Vector3> verts, List<int> tris, Vector3 position, float radius)
    {
        int sphereStart = verts.Count;
        int segments = 6;
        int rings = 3;

        // Create a simple UV sphere
        for (int ring = 0; ring <= rings; ring++)
        {
            float phi = Mathf.PI * ring / rings;
            for (int seg = 0; seg <= segments; seg++)
            {
                float theta = 2f * Mathf.PI * seg / segments;
                
                float x = Mathf.Sin(phi) * Mathf.Cos(theta);
                float y = Mathf.Cos(phi);
                float z = Mathf.Sin(phi) * Mathf.Sin(theta);
                
                verts.Add(position + new Vector3(x, y, z) * radius);
            }
        }

        // Create triangles for sphere
        for (int ring = 0; ring < rings; ring++)
        {
            for (int seg = 0; seg < segments; seg++)
            {
                int a = sphereStart + ring * (segments + 1) + seg;
                int b = sphereStart + ring * (segments + 1) + seg + 1;
                int c = sphereStart + (ring + 1) * (segments + 1) + seg;
                int d = sphereStart + (ring + 1) * (segments + 1) + seg + 1;

                tris.Add(a); tris.Add(b); tris.Add(c);
                tris.Add(b); tris.Add(d); tris.Add(c);
            }
        }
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

    void RegisterConeOuterEdges(List<Vector3> verts, int coneOuterStart)
    {
        // Cone Top Exterior - every 2nd vertex starting at 0
        List<int> coneTopExterior = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            coneTopExterior.Add(coneOuterStart + i * 2);
        }
        edgeRings.Add("Cone Top Exterior", new EdgeRing("Cone Top Exterior", coneTopExterior));

        // Cone Bottom Exterior - every 2nd vertex starting at 1
        List<int> coneBottomExterior = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            coneBottomExterior.Add(coneOuterStart + i * 2 + 1);
        }
        edgeRings.Add("Cone Bottom Exterior", new EdgeRing("Cone Bottom Exterior", coneBottomExterior));
    }

    void BuildConeInner(List<Vector3> verts, List<int> tris)
    {
        int startIdx = verts.Count;

        for (int i = 0; i <= segments; i++)
        {
            float t = (float)i / segments;
            float angle = t * Mathf.PI * 2;

            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);

            Vector3 normal = new Vector3(cos, 0, sin).normalized;

            Vector3 top = new Vector3(cos * topRadius, coneHeight, sin * topRadius);
            Vector3 bottom = new Vector3(cos * bottomRadius, 0, sin * bottomRadius);

            // Offset only the top inward by thickness, keep bottom at bottomRadius
            Vector3 offsetTop = top - normal * thickness;

            verts.Add(offsetTop);
            verts.Add(bottom);
        }

        // Cone inner surface - clockwise from inside (reversed winding)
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

    void RegisterConeInnerEdges(List<Vector3> verts, int coneInnerStart)
    {
        // Cone Top Interior - every 2nd vertex starting at 0
        List<int> coneTopInterior = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            coneTopInterior.Add(coneInnerStart + i * 2);
        }
        edgeRings.Add("Cone Top Interior", new EdgeRing("Cone Top Interior", coneTopInterior));

        // Cone Bottom Interior - every 2nd vertex starting at 1
        List<int> coneBottomInterior = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            coneBottomInterior.Add(coneInnerStart + i * 2 + 1);
        }
        edgeRings.Add("Cone Bottom Interior", new EdgeRing("Cone Bottom Interior", coneBottomInterior));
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

    void RegisterTubeOuterEdges(List<Vector3> verts, int tubeOuterStart)
    {
        // Tube Top Exterior - every 2nd vertex starting at 0
        List<int> tubeTopExterior = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            tubeTopExterior.Add(tubeOuterStart + i * 2);
        }
        edgeRings.Add("Tube Top Exterior", new EdgeRing("Tube Top Exterior", tubeTopExterior));

        // Tube Bottom Exterior - every 2nd vertex starting at 1
        List<int> tubeBottomExterior = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            tubeBottomExterior.Add(tubeOuterStart + i * 2 + 1);
        }
        edgeRings.Add("Tube Bottom Exterior", new EdgeRing("Tube Bottom Exterior", tubeBottomExterior));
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

    void RegisterTubeInnerEdges(List<Vector3> verts, int tubeInnerStart)
    {
        // Tube Top Interior - every 2nd vertex starting at 0
        List<int> tubeTopInterior = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            tubeTopInterior.Add(tubeInnerStart + i * 2);
        }
        edgeRings.Add("Tube Top Interior", new EdgeRing("Tube Top Interior", tubeTopInterior));

        // Tube Bottom Interior - every 2nd vertex starting at 1
        List<int> tubeBottomInterior = new List<int>();
        for (int i = 0; i <= segments; i++)
        {
            tubeBottomInterior.Add(tubeInnerStart + i * 2 + 1);
        }
        edgeRings.Add("Tube Bottom Interior", new EdgeRing("Tube Bottom Interior", tubeBottomInterior));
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

    void ConnectEdgeRings(List<Vector3> verts, List<int> tris, string ringName1, string ringName2)
    {
        if (!edgeRings.ContainsKey(ringName1) || !edgeRings.ContainsKey(ringName2))
        {
            Debug.LogError($"Edge ring not found: {ringName1} or {ringName2}");
            return;
        }

        EdgeRing ring1 = edgeRings[ringName1];
        EdgeRing ring2 = edgeRings[ringName2];

        Debug.Log($"Connecting {ringName1} ({ring1.vertexIndices.Count} verts) to {ringName2} ({ring2.vertexIndices.Count} verts)");
        
        if (ring1.vertexIndices.Count != ring2.vertexIndices.Count)
        {
            Debug.LogWarning($"Edge rings have different vertex counts! {ringName1}: {ring1.vertexIndices.Count}, {ringName2}: {ring2.vertexIndices.Count}");
            return;
        }

        // Connect the two rings with quads
        for (int i = 0; i < segments; i++)
        {
            int r1_current = ring1.vertexIndices[i];
            int r1_next = ring1.vertexIndices[i + 1];
            int r2_current = ring2.vertexIndices[segments - i];
            int r2_next = ring2.vertexIndices[segments - i - 1];

            // Create two triangles to form a quad
            // This winding creates outward-facing normals
            tris.Add(r1_current);
            tris.Add(r2_current);
            tris.Add(r1_next);

            tris.Add(r1_next);
            tris.Add(r2_current);
            tris.Add(r2_next);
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

        // Draw edge rings every frame for debugging
        if (showEdgeDebug)
        {
            DrawEdgeRingsInScene();
        }
    }

    void DrawEdgeRingsInScene()
    {
        if (!edgeRings.ContainsKey("Cone Top Exterior") || !edgeRings.ContainsKey("Tube Top Exterior"))
            return;

        var mesh = GetComponent<MeshFilter>().mesh;
        Vector3[] vertices = mesh.vertices;

        // Draw Cone Top Exterior in Red
        var coneTopExt = edgeRings["Cone Top Exterior"];
        for (int i = 0; i < coneTopExt.vertexIndices.Count - 1; i++)
        {
            Debug.DrawLine(
                vertices[coneTopExt.vertexIndices[i]],
                vertices[coneTopExt.vertexIndices[i + 1]],
                Color.red,1.0f
            );
        }

        // Draw Tube Top Exterior in Blue
        var tubeTopExt = edgeRings["Tube Top Exterior"];
        for (int i = 0; i < tubeTopExt.vertexIndices.Count - 1; i++)
        {
            Debug.DrawLine(
                vertices[tubeTopExt.vertexIndices[i]],
                vertices[tubeTopExt.vertexIndices[i + 1]],
                Color.blue,1.0f
            );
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

    void DebugDrawEdgeRings(List<Vector3> verts)
    {
        // Draw Cone Top Exterior in Red
        if (edgeRings.ContainsKey("Cone Top Exterior"))
        {
            var ring = edgeRings["Cone Top Exterior"];
            for (int i = 0; i < ring.vertexIndices.Count - 1; i++)
            {
                Debug.DrawLine(verts[ring.vertexIndices[i]], verts[ring.vertexIndices[i + 1]], Color.red, 10f);
            }
        }

        // Draw Tube Top Exterior in Blue
        if (edgeRings.ContainsKey("Tube Top Exterior"))
        {
            var ring = edgeRings["Tube Top Exterior"];
            for (int i = 0; i < ring.vertexIndices.Count - 1; i++)
            {
                Debug.DrawLine(verts[ring.vertexIndices[i]], verts[ring.vertexIndices[i + 1]], Color.blue, 10f);
            }
        }

        // Draw Cone Bottom Exterior in Green
        if (edgeRings.ContainsKey("Cone Bottom Exterior"))
        {
            var ring = edgeRings["Cone Bottom Exterior"];
            for (int i = 0; i < ring.vertexIndices.Count - 1; i++)
            {
                Debug.DrawLine(verts[ring.vertexIndices[i]], verts[ring.vertexIndices[i + 1]], Color.green, 10f);
            }
        }

        // Draw Tube Top Interior in Yellow
        if (edgeRings.ContainsKey("Tube Top Interior"))
        {
            var ring = edgeRings["Tube Top Interior"];
            for (int i = 0; i < ring.vertexIndices.Count - 1; i++)
            {
                Debug.DrawLine(verts[ring.vertexIndices[i]], verts[ring.vertexIndices[i + 1]], Color.yellow, 10f);
            }
        }

        // Draw Cone Bottom Interior in Cyan
        if (edgeRings.ContainsKey("Cone Bottom Interior"))
        {
            var ring = edgeRings["Cone Bottom Interior"];
            for (int i = 0; i < ring.vertexIndices.Count - 1; i++)
            {
                Debug.DrawLine(verts[ring.vertexIndices[i]], verts[ring.vertexIndices[i + 1]], Color.cyan, 10f);
            }
        }

        // Draw Cone Top Interior in Magenta
        if (edgeRings.ContainsKey("Cone Top Interior"))
        {
            var ring = edgeRings["Cone Top Interior"];
            for (int i = 0; i < ring.vertexIndices.Count - 1; i++)
            {
                Debug.DrawLine(verts[ring.vertexIndices[i]], verts[ring.vertexIndices[i + 1]], Color.magenta, 10f);
            }
        }
    }

    void DebugVisualizeEdgeRings(List<Vector3> verts)
    {
        // Log vertex positions for all edge rings
        Debug.Log("=== EDGE RING DEBUG INFO ===");
        
        // Cone Top Exterior - Red
        if (edgeRings.ContainsKey("Cone Top Exterior"))
        {
            var ring = edgeRings["Cone Top Exterior"];
            Debug.Log($"Cone Top Exterior ({ring.vertexIndices.Count} verts):");
            for (int i = 0; i < ring.vertexIndices.Count; i++)
            {
                Vector3 pos = verts[ring.vertexIndices[i]];
                Debug.Log($"  [{i}] = vert {ring.vertexIndices[i]} at ({pos.x:F2}, {pos.y:F2}, {pos.z:F2})");
                // Draw a small sphere at each vertex
                Debug.DrawRay(pos, Vector3.up * 0.1f, Color.red, 60f);
            }
        }

        // Tube Top Exterior - Blue
        if (edgeRings.ContainsKey("Tube Top Exterior"))
        {
            var ring = edgeRings["Tube Top Exterior"];
            Debug.Log($"Tube Top Exterior ({ring.vertexIndices.Count} verts):");
            for (int i = 0; i < ring.vertexIndices.Count; i++)
            {
                Vector3 pos = verts[ring.vertexIndices[i]];
                Debug.Log($"  [{i}] = vert {ring.vertexIndices[i]} at ({pos.x:F2}, {pos.y:F2}, {pos.z:F2})");
                Debug.DrawRay(pos, Vector3.up * 0.1f, Color.blue, 60f);
            }
        }

        // Cone Bottom Exterior - Green
        if (edgeRings.ContainsKey("Cone Bottom Exterior"))
        {
            var ring = edgeRings["Cone Bottom Exterior"];
            Debug.Log($"Cone Bottom Exterior ({ring.vertexIndices.Count} verts):");
            for (int i = 0; i < Mathf.Min(ring.vertexIndices.Count, 5); i++)
            {
                Vector3 pos = verts[ring.vertexIndices[i]];
                Debug.Log($"  [{i}] = vert {ring.vertexIndices[i]} at ({pos.x:F2}, {pos.y:F2}, {pos.z:F2})");
                Debug.DrawRay(pos, Vector3.up * 0.1f, Color.green, 60f);
            }
        }
    }

    private bool showEdgeDebug = true;
    private Mesh debugMesh;
    private GameObject debugMeshObject;
}