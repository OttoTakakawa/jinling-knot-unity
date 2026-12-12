using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace JinlingKnot
{
    [RequireComponent(typeof(Renderer))]
    public sealed class RiverReflection : MonoBehaviour
    {
        readonly UniversalRenderPipeline.SingleCameraRequest request = new UniversalRenderPipeline.SingleCameraRequest();
        Camera source, mirror;
        Renderer surface;
        Material water;
        RenderTexture texture;

        void Awake()
        {
            gameObject.layer = 4;
            source = Camera.main;
            surface = GetComponent<Renderer>();
            // Own the material before RiverShoreline binds its generated distance texture.
            var original = surface.sharedMaterial;
            water = surface.material;
            var city = GetComponentInParent<CityRig>();
            if (city)
            {
                for (int i = 0; i < city.materials.Length; i++)
                    if (city.materials[i] == original) city.materials[i] = water;
            }
            gameObject.AddComponent<RiverShoreline>();
        }

        void EnsureTarget()
        {
            if (!mirror)
            {
                var go = new GameObject("River reflection camera") { hideFlags = HideFlags.HideAndDontSave };
                mirror = go.AddComponent<Camera>();
                mirror.enabled = false;
                var data = mirror.GetUniversalAdditionalCameraData();
                data.renderShadows = data.requiresColorTexture = data.requiresDepthTexture = false;
                data.renderPostProcessing = false;
            }

            // Filter the reflected silhouettes at half width before the water offsets them.
            int width = Mathf.Clamp(source.pixelWidth / 2, 1, 960);
            int height = Mathf.Clamp(Mathf.RoundToInt(width / source.aspect), 1, 960);
            if (texture && texture.width == width && texture.height == height) return;
            ReleaseTarget();
            texture = new RenderTexture(width, height, 16, RenderTextureFormat.ARGB32)
            {
                name = "River ink reflection", filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            request.destination = texture;
            water.SetTexture("_ReflectionTex", texture);
        }

        // The game camera follows in Update. Submit once before URP starts the main camera,
        // outside any render callback so the reflected view cannot recursively trigger itself.
        void LateUpdate()
        {
            if (!source || !source.isActiveAndEnabled || !surface.enabled || water.GetFloat("_ReflectionStrength") <= 0)
            {
                water.SetFloat("_HasReflection", 0);
                return;
            }
            EnsureTarget();
            mirror.CopyFrom(source);
            mirror.enabled = false;
            mirror.targetTexture = texture;
            mirror.cullingMask = source.cullingMask & ~((1 << 4) | (1 << 30));
            mirror.useOcclusionCulling = mirror.allowHDR = mirror.allowMSAA = false;
            mirror.clearFlags = CameraClearFlags.SolidColor;
            mirror.backgroundColor = Color.black;

            float height = surface.bounds.max.y;
            var reflect = Matrix4x4.identity;
            reflect.m11 = -1;
            reflect.m13 = 2 * height;
            mirror.transform.position = reflect.MultiplyPoint(source.transform.position);
            var angles = source.transform.eulerAngles;
            mirror.transform.rotation = Quaternion.Euler(-angles.x, angles.y, -angles.z);
            mirror.worldToCameraMatrix = source.worldToCameraMatrix * reflect;
            Vector3 point = mirror.worldToCameraMatrix.MultiplyPoint(new Vector3(0, height + .025f, 0));
            Vector3 normal = mirror.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
            mirror.projectionMatrix = source.CalculateObliqueMatrix(
                new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal)));

            bool previous = GL.invertCulling;
            long measurement = PerformanceCapture.Begin();
            try
            {
                GL.invertCulling = !previous;
                RenderPipeline.SubmitRenderRequest(mirror, request);
                water.SetFloat("_HasReflection", 1);
            }
            finally
            {
                GL.invertCulling = previous;
                PerformanceCapture.End(measurement, true);
            }
        }

        void ReleaseTarget()
        {
            if (water)
            {
                water.SetFloat("_HasReflection", 0);
                water.SetTexture("_ReflectionTex", null);
            }
            if (mirror) mirror.targetTexture = null;
            request.destination = null;
            if (!texture) return;
            texture.Release();
            Destroy(texture);
            texture = null;
        }

        void OnDisable() => ReleaseTarget();

        void OnDestroy()
        {
            if (mirror) Destroy(mirror.gameObject);
            if (water) Destroy(water);
        }
    }
}
