using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class CreateFunnel : MonoBehaviour
{
    [Header("Cylinder 1 Properties")]
    public float cy1_topDiameter = 4f;
    public float cy1_height = 3f;

    [Header("Cylinder 2 Properties")]
    public float cy2_bottomDiameter = 1f;
    public float cy2_height = 3f;

    [Header("Shared Properties")]
    public float ConnectionDiameter = 1f;
    public float thickness = 0.2f;
    public int segments = 32;

    [Header("Rendering")]
    public Material material;

    private Mesh mesh;

    /// <summary>
    /// Defines a cylinder with all its geometric properties
    /// </summary>
    public struct CylinderDefinition
    {
        public float topRadius;
        public float bottomRadius;
        public float height;
        public float thickness;
        public int segments;
        public Vector3 position;
        public string name;

        public CylinderDefinition(string name, float topDiameter, float bottomDiameter, float height, float thickness, int segments, Vector3 position)
        {
            this.name = name;
            this.topRadius = topDiameter * 0.5f;
            this.bottomRadius = bottomDiameter * 0.5f;
            this.height = height;
            this.thickness = thickness;
            this.segments = segments;
            this.position = position;
        }
    }

    /// <summary>
    /// Stores ring data for vertices and triangles
    /// </summary>
    public struct RingData
    {
        public string name;
        public List<Vector3> vertices;
        public List<int> triangles;
        public List<int> vertexIndices;

        public RingData(string name)
        {
            this.name = name;
            this.vertices = new List<Vector3>();
            this.triangles = new List<int>();
            this.vertexIndices = new List<int>();
        }
    }

    /// <summary>
    /// Stores all surfaces of a cylinder
    /// </summary>
    private struct CylinderSurfaces
    {
        public RingData outerTopRing;
        public RingData outerBottomRing;
        public RingData innerTopRing;
        public RingData innerBottomRing;
        public RingData sideOuterSurface;
        public RingData sideInnerSurface;
        public RingData topRimSurface;
        public RingData bottomRimSurface;
    }

    private Dictionary<string, RingData> rings = new Dictionary<string, RingData>();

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
        mesh.name = "Connected Cylinders";

        List<Vector3> allVerts = new List<Vector3>();
        List<int> allTris = new List<int>();
        rings.Clear();

        // Define cylinders
        CylinderDefinition cyl1 = new CylinderDefinition("Cylinder1", cy1_topDiameter, ConnectionDiameter, cy1_height, thickness, segments, Vector3.zero);
        CylinderDefinition cyl2 = new CylinderDefinition("Cylinder2", ConnectionDiameter, cy2_bottomDiameter, cy2_height, thickness, segments, new Vector3(0, -cy2_height, 0));

        // Build cylinders
        CylinderSurfaces surfaces1 = BuildCylinder(allVerts, allTris, cyl1);
        CylinderSurfaces surfaces2 = BuildCylinder(allVerts, allTris, cyl2);

        // Connect cylinders together
        ConnectCylinders(allVerts, allTris, surfaces1.outerBottomRing, surfaces2.outerTopRing);
        ConnectCylinders(allVerts, allTris, surfaces1.innerBottomRing, surfaces2.innerTopRing);

        mesh.SetVertices(allVerts);
        mesh.SetTriangles(allTris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        GetComponent<MeshFilter>().mesh = mesh;
    }

    /// <summary>
    /// Builds a complete cylinder with all its surfaces
    /// </summary>
    private CylinderSurfaces BuildCylinder(List<Vector3> allVerts, List<int> allTris, CylinderDefinition def)
    {
        CylinderSurfaces surfaces = new CylinderSurfaces();

        // Generate outer surface
        int outerTopStart = allVerts.Count;
        GenerateCircleRing(allVerts, def.topRadius, def.position.y, def.segments);
        surfaces.outerTopRing = RegisterRing(allVerts, outerTopStart, $"{def.name}_OuterTopRing");

        int outerBottomStart = allVerts.Count;
        GenerateCircleRing(allVerts, def.bottomRadius, def.position.y - def.height, def.segments);
        surfaces.outerBottomRing = RegisterRing(allVerts, outerBottomStart, $"{def.name}_OuterBottomRing");

        // Generate inner surface (offset by thickness)
        int innerTopStart = allVerts.Count;
        float innerTopRadius = Mathf.Max(def.topRadius - def.thickness, 0.01f);
        GenerateCircleRing(allVerts, innerTopRadius, def.position.y, def.segments);
        surfaces.innerTopRing = RegisterRing(allVerts, innerTopStart, $"{def.name}_InnerTopRing");

        int innerBottomStart = allVerts.Count;
        float innerBottomRadius = Mathf.Max(def.bottomRadius - def.thickness, 0.01f);
        GenerateCircleRing(allVerts, innerBottomRadius, def.position.y - def.height, def.segments);
        surfaces.innerBottomRing = RegisterRing(allVerts, innerBottomStart, $"{def.name}_InnerBottomRing");

        // Build outer side surface (connecting top to bottom outer rings)
        surfaces.sideOuterSurface = BuildSideOuterSurface(allVerts, allTris, outerTopStart, outerBottomStart, $"{def.name}_SideOuter");

        // Build inner side surface (connecting top to bottom inner rings)
        surfaces.sideInnerSurface = BuildSideInnerSurface(allVerts, allTris, innerTopStart, innerBottomStart, $"{def.name}_SideInner");

        // Build thickness sides (connecting outer to inner at top and bottom)
        surfaces.topRimSurface = BuildThicknessSide(allVerts, allTris, outerTopStart, innerTopStart, $"{def.name}_TopRim");
        surfaces.bottomRimSurface = BuildThicknessSide(allVerts, allTris, outerBottomStart, innerBottomStart, $"{def.name}_BottomRim");

        return surfaces;
    }

    /// <summary>
    /// Generates a circle ring of vertices at a specific height
    /// </summary>
    private void GenerateCircleRing(List<Vector3> verts, float radius, float y, int segmentCount)
    {
        for (int i = 0; i <= segmentCount; i++)
        {
            float t = (float)i / segmentCount;
            float angle = t * Mathf.PI * 2;
            float x = Mathf.Cos(angle) * radius;
            float z = Mathf.Sin(angle) * radius;

            verts.Add(new Vector3(x, y, z));
        }
    }

    /// <summary>
    /// Registers a ring of vertices and returns the RingData
    /// </summary>
    private RingData RegisterRing(List<Vector3> allVerts, int startIdx, string ringName)
    {
        RingData ring = new RingData(ringName);

        for (int i = 0; i <= segments; i++)
        {
            int vertIdx = startIdx + i;
            if (vertIdx < allVerts.Count)
            {
                ring.vertices.Add(allVerts[vertIdx]);
                ring.vertexIndices.Add(vertIdx);
            }
        }

        rings[ringName] = ring;
        return ring;
    }

    /// <summary>
    /// Builds the outer side surface quads (connecting top to bottom outer rings)
    /// </summary>
    private RingData BuildSideOuterSurface(List<Vector3> allVerts, List<int> allTris, int topStart, int bottomStart, string surfaceName)
    {
        RingData surface = new RingData(surfaceName);

        for (int i = 0; i < segments; i++)
        {
            int t0 = topStart + i;
            int t1 = topStart + i + 1;
            int b0 = bottomStart + i;
            int b1 = bottomStart + i + 1;

            // Create quad as two triangles
            allTris.Add(t0);
            allTris.Add(b0);
            allTris.Add(t1);

            allTris.Add(t1);
            allTris.Add(b0);
            allTris.Add(b1);

            // Store triangle indices
            surface.triangles.Add(allTris.Count - 6);
            surface.triangles.Add(allTris.Count - 5);
            surface.triangles.Add(allTris.Count - 4);
            surface.triangles.Add(allTris.Count - 3);
            surface.triangles.Add(allTris.Count - 2);
            surface.triangles.Add(allTris.Count - 1);
        }

        rings[surfaceName] = surface;
        return surface;
    }

    /// <summary>
    /// Builds the inner side surface quads (connecting top to bottom inner rings)
    /// </summary>
    private RingData BuildSideInnerSurface(List<Vector3> allVerts, List<int> allTris, int topStart, int bottomStart, string surfaceName)
    {
        RingData surface = new RingData(surfaceName);

        for (int i = 0; i < segments; i++)
        {
            int t0 = topStart + i;
            int t1 = topStart + i + 1;
            int b0 = bottomStart + i;
            int b1 = bottomStart + i + 1;

            // Create quad as two triangles (reversed winding for inner surface)
            allTris.Add(t0);
            allTris.Add(t1);
            allTris.Add(b0);

            allTris.Add(t1);
            allTris.Add(b1);
            allTris.Add(b0);

            // Store triangle indices
            surface.triangles.Add(allTris.Count - 6);
            surface.triangles.Add(allTris.Count - 5);
            surface.triangles.Add(allTris.Count - 4);
            surface.triangles.Add(allTris.Count - 3);
            surface.triangles.Add(allTris.Count - 2);
            surface.triangles.Add(allTris.Count - 1);
        }

        rings[surfaceName] = surface;
        return surface;
    }

    /// <summary>
    /// Builds the thickness side quads (connecting outer to inner rings)
    /// </summary>
    private RingData BuildThicknessSide(List<Vector3> allVerts, List<int> allTris, int outerStart, int innerStart, string surfaceName)
    {
        RingData surface = new RingData(surfaceName);

        for (int i = 0; i < segments; i++)
        {
            int o0 = outerStart + i;
            int o1 = outerStart + i + 1;
            int i0 = innerStart + i;
            int i1 = innerStart + i + 1;

            // Create quad as two triangles
            allTris.Add(o0);
            allTris.Add(i0);
            allTris.Add(o1);

            allTris.Add(o1);
            allTris.Add(i0);
            allTris.Add(i1);

            // Store triangle indices
            surface.triangles.Add(allTris.Count - 6);
            surface.triangles.Add(allTris.Count - 5);
            surface.triangles.Add(allTris.Count - 4);
            surface.triangles.Add(allTris.Count - 3);
            surface.triangles.Add(allTris.Count - 2);
            surface.triangles.Add(allTris.Count - 1);
        }

        rings[surfaceName] = surface;
        return surface;
    }

    /// <summary>
    /// Connects two cylinders by creating quads between their matching rings
    /// </summary>
    private void ConnectCylinders(List<Vector3> allVerts, List<int> allTris, RingData bottomRing, RingData topRing)
    {
        if (bottomRing.vertexIndices.Count != topRing.vertexIndices.Count)
        {
            Debug.LogWarning($"Cannot connect rings with different vertex counts: {bottomRing.vertexIndices.Count} vs {topRing.vertexIndices.Count}");
            return;
        }

        for (int i = 0; i < segments; i++)
        {
            int b0 = bottomRing.vertexIndices[i];
            int b1 = bottomRing.vertexIndices[i + 1];
            int t0 = topRing.vertexIndices[i];
            int t1 = topRing.vertexIndices[i + 1];

            // Create quad as two triangles
            allTris.Add(b0);
            allTris.Add(t0);
            allTris.Add(b1);

            allTris.Add(b1);
            allTris.Add(t0);
            allTris.Add(t1);
        }
    }

    /// <summary>
    /// Gets a ring by name
    /// </summary>
    public RingData GetRing(string ringName)
    {
        if (rings.ContainsKey(ringName))
        {
            return rings[ringName];
        }

        Debug.LogWarning($"Ring '{ringName}' not found!");
        return new RingData("NotFound");
    }

    /// <summary>
    /// Gets all available ring names
    /// </summary>
    public List<string> GetAvailableRings()
    {
        return new List<string>(rings.Keys);
    }

    void ApplyMaterial()
    {
        if (material != null)
        {
            GetComponent<MeshRenderer>().material = material;
        }
    }
}