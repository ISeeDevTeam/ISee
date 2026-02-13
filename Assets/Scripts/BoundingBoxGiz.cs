using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class WireframeBox : MonoBehaviour
{
    public Color lineColor = Color.yellow;
    public float lineWidth = 0.05f;

    private LineRenderer lr;
    private Renderer rend;

    void Awake()
    {
        lr = GetComponent<LineRenderer>();
        rend = GetComponent<Renderer>();

        lr.useWorldSpace = false;   // IMPORTANT: follow the cube
        lr.loop = false;
        lr.widthMultiplier = lineWidth;

        lr.material = new Material(Shader.Find("Unlit/Color"));
        lr.material.color = lineColor;

        lr.positionCount = 24; // 12 edges × 2 points each
    }

    void Update()
    {
        if (rend == null) return;

        Bounds b = rend.bounds;

        // Convert world bounds to local space
        Vector3 c = transform.InverseTransformPoint(b.center);
        Vector3 s = b.size / 2f;

        // 8 corners in local space
        Vector3[] v = new Vector3[8]
        {
            c + new Vector3(-s.x, -s.y, -s.z),
            c + new Vector3( s.x, -s.y, -s.z),
            c + new Vector3( s.x, -s.y,  s.z),
            c + new Vector3(-s.x, -s.y,  s.z),

            c + new Vector3(-s.x,  s.y, -s.z),
            c + new Vector3( s.x,  s.y, -s.z),
            c + new Vector3( s.x,  s.y,  s.z),
            c + new Vector3(-s.x,  s.y,  s.z)
        };

        // 12 edges (24 points)
        Vector3[] edges = new Vector3[]
        {
            v[0], v[1], v[1], v[2], v[2], v[3], v[3], v[0],
            v[4], v[5], v[5], v[6], v[6], v[7], v[7], v[4],
            v[0], v[4], v[1], v[5], v[2], v[6], v[3], v[7]
        };

        lr.SetPositions(edges);
    }
}