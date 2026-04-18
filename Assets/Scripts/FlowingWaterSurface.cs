using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class FlowingWaterSurface : MonoBehaviour
{
    public int widthSegments = 160;
    public int depthSegments = 120;
    public float meshWidth = 3800f;
    public float meshDepth = 2600f;

    public bool animateVertexWaves = false;
    public float primaryWaveHeight = 0.65f;
    public float secondaryWaveHeight = 0.28f;
    public float rippleHeight = 0.08f;

    public float primaryWaveLength = 380f;
    public float secondaryWaveLength = 130f;
    public float rippleWaveLength = 42f;

    public float primarySpeed = 0.35f;
    public float secondarySpeed = 0.72f;
    public float rippleSpeed = 1.45f;

    public Vector2 primaryDirection = new Vector2(1f, 0.25f);
    public Vector2 secondaryDirection = new Vector2(-0.35f, 1f);
    public Vector2 rippleDirection = new Vector2(0.55f, 1f);

    public float edgeWaveBoost = 1.2f;
    public float baseTextureScrollSpeed = 0.02f;
    public float normalTextureScrollSpeed = 0.05f;

    private Mesh runtimeMesh;
    private MeshFilter meshFilter;
    private MeshRenderer meshRenderer;
    private Material runtimeMaterial;
    private Vector3[] baseVertices;
    private Vector3[] deformedVertices;
    private bool meshIsReady;
    private bool surfaceIsFlat = true;

    private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");

    private void Awake()
    {
        EnsureWaterSurface();
    }

    private void OnEnable()
    {
        EnsureWaterSurface();
        UpdateMaterialOffsets(0f);
    }

    private void OnValidate()
    {
        widthSegments = Mathf.Clamp(widthSegments, 8, 320);
        depthSegments = Mathf.Clamp(depthSegments, 8, 320);
        meshWidth = Mathf.Max(50f, meshWidth);
        meshDepth = Mathf.Max(50f, meshDepth);

        if (!Application.isPlaying)
        {
            EnsureWaterSurface();

            if (!animateVertexWaves)
            {
                RestoreFlatSurfaceIfNeeded();
            }
        }
    }

    private void Update()
    {
        if (!meshIsReady)
        {
            return;
        }

        float time = Time.time;

        if (animateVertexWaves)
        {
            AnimateVertices(time);
        }
        else
        {
            RestoreFlatSurfaceIfNeeded();
        }

        if (Application.isPlaying)
        {
            UpdateMaterialOffsets(time);
        }
    }

    private void EnsureWaterSurface()
    {
        meshFilter = GetComponent<MeshFilter>();
        meshRenderer = GetComponent<MeshRenderer>();

        if (meshFilter == null || meshRenderer == null)
        {
            return;
        }

        BuildMeshIfNeeded();
        CreateRuntimeMaterialIfNeeded();
    }

    private void BuildMeshIfNeeded()
    {
        bool needsRebuild =
            runtimeMesh == null ||
            baseVertices == null ||
            baseVertices.Length != (widthSegments + 1) * (depthSegments + 1);

        if (!needsRebuild)
        {
            return;
        }

        if (runtimeMesh != null)
        {
            if (Application.isPlaying)
            {
                Destroy(runtimeMesh);
            }
            else
            {
                DestroyImmediate(runtimeMesh);
            }
        }

        runtimeMesh = new Mesh
        {
            name = "DowntownFlowingWaterMesh"
        };

        if ((widthSegments + 1) * (depthSegments + 1) > 65000)
        {
            runtimeMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        }

        int vertexCount = (widthSegments + 1) * (depthSegments + 1);
        baseVertices = new Vector3[vertexCount];
        deformedVertices = new Vector3[vertexCount];
        Vector2[] uvs = new Vector2[vertexCount];
        int[] triangles = new int[widthSegments * depthSegments * 6];

        float halfWidth = meshWidth * 0.5f;
        float halfDepth = meshDepth * 0.5f;

        int vertexIndex = 0;
        for (int z = 0; z <= depthSegments; z++)
        {
            float z01 = z / (float)depthSegments;
            float localZ = Mathf.Lerp(-halfDepth, halfDepth, z01);

            for (int x = 0; x <= widthSegments; x++)
            {
                float x01 = x / (float)widthSegments;
                float localX = Mathf.Lerp(-halfWidth, halfWidth, x01);
                Vector3 vertex = new Vector3(localX, 0f, localZ);
                baseVertices[vertexIndex] = vertex;
                deformedVertices[vertexIndex] = vertex;
                uvs[vertexIndex] = new Vector2(x01, z01);
                vertexIndex++;
            }
        }

        int triangleIndex = 0;
        for (int z = 0; z < depthSegments; z++)
        {
            for (int x = 0; x < widthSegments; x++)
            {
                int topLeft = z * (widthSegments + 1) + x;
                int bottomLeft = (z + 1) * (widthSegments + 1) + x;

                triangles[triangleIndex++] = topLeft;
                triangles[triangleIndex++] = bottomLeft;
                triangles[triangleIndex++] = topLeft + 1;

                triangles[triangleIndex++] = topLeft + 1;
                triangles[triangleIndex++] = bottomLeft;
                triangles[triangleIndex++] = bottomLeft + 1;
            }
        }

        runtimeMesh.vertices = deformedVertices;
        runtimeMesh.uv = uvs;
        runtimeMesh.triangles = triangles;
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateTangents();
        runtimeMesh.RecalculateBounds();

        meshFilter.sharedMesh = runtimeMesh;
        meshIsReady = true;
        surfaceIsFlat = true;
    }

    private void CreateRuntimeMaterialIfNeeded()
    {
        if (meshRenderer == null)
        {
            return;
        }

        if (runtimeMaterial != null)
        {
            return;
        }

        if (meshRenderer.sharedMaterial == null)
        {
            return;
        }

        if (!Application.isPlaying)
        {
            return;
        }

        runtimeMaterial = meshRenderer.material;
    }

    private void AnimateVertices(float time)
    {
        Vector2 primaryDir = NormalizeOrFallback(primaryDirection, new Vector2(1f, 0.25f));
        Vector2 secondaryDir = NormalizeOrFallback(secondaryDirection, new Vector2(-0.35f, 1f));
        Vector2 rippleDir = NormalizeOrFallback(rippleDirection, new Vector2(0.55f, 1f));
        float halfWidth = meshWidth * 0.5f;
        float halfDepth = meshDepth * 0.5f;

        for (int i = 0; i < baseVertices.Length; i++)
        {
            Vector3 baseVertex = baseVertices[i];
            Vector2 horizontal = new Vector2(baseVertex.x, baseVertex.z);

            float primaryPhase = Vector2.Dot(horizontal, primaryDir) / primaryWaveLength + time * primarySpeed;
            float secondaryPhase = Vector2.Dot(horizontal, secondaryDir) / secondaryWaveLength - time * secondarySpeed;
            float ripplePhase = Vector2.Dot(horizontal, rippleDir) / rippleWaveLength + time * rippleSpeed;

            float edgeDistance = Mathf.Max(
                Mathf.Abs(baseVertex.x) / Mathf.Max(1f, halfWidth),
                Mathf.Abs(baseVertex.z) / Mathf.Max(1f, halfDepth));
            float edgeFactor = Mathf.SmoothStep(0f, 1f, edgeDistance);
            float waveBoost = 1f + edgeFactor * edgeWaveBoost;

            float height =
                Mathf.Sin(primaryPhase) * primaryWaveHeight * waveBoost +
                Mathf.Sin(secondaryPhase) * secondaryWaveHeight +
                Mathf.Sin(ripplePhase) * rippleHeight;

            deformedVertices[i] = new Vector3(baseVertex.x, height, baseVertex.z);
        }

        runtimeMesh.vertices = deformedVertices;
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateBounds();
        surfaceIsFlat = false;
    }

    private void RestoreFlatSurfaceIfNeeded()
    {
        if (!meshIsReady || runtimeMesh == null || baseVertices == null || deformedVertices == null || surfaceIsFlat)
        {
            return;
        }

        for (int i = 0; i < baseVertices.Length; i++)
        {
            deformedVertices[i] = baseVertices[i];
        }

        runtimeMesh.vertices = deformedVertices;
        runtimeMesh.RecalculateNormals();
        runtimeMesh.RecalculateBounds();
        surfaceIsFlat = true;
    }

    private void UpdateMaterialOffsets(float time)
    {
        if (runtimeMaterial == null)
        {
            return;
        }

        Vector2 baseOffset = new Vector2(time * baseTextureScrollSpeed, time * baseTextureScrollSpeed * 0.55f);
        Vector2 normalOffset = new Vector2(-time * normalTextureScrollSpeed * 0.45f, time * normalTextureScrollSpeed);

        if (runtimeMaterial.HasProperty(BaseMapId))
        {
            runtimeMaterial.SetTextureOffset(BaseMapId, baseOffset);
        }
        else if (runtimeMaterial.HasProperty("_MainTex"))
        {
            runtimeMaterial.SetTextureOffset("_MainTex", baseOffset);
        }

        if (runtimeMaterial.HasProperty(BumpMapId))
        {
            runtimeMaterial.SetTextureOffset(BumpMapId, normalOffset);
        }
    }

    private static Vector2 NormalizeOrFallback(Vector2 direction, Vector2 fallback)
    {
        return direction.sqrMagnitude > 0.0001f ? direction.normalized : fallback.normalized;
    }
}
