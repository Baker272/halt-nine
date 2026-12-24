#nullable enable
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HaltNine.Voxel.Look
{
    /// <summary>
    /// The light of the booth: one warm lamp, cold light from the window and the room, soft fog.
    /// Apply it to any scene that shows desk objects, so that they all look the same.
    /// </summary>
    public sealed class BoothLook : ScriptableObject
    {
        [SerializeField] private Material voxelMaterial = null!;
        [SerializeField] private Material xrayMaterial = null!;
        [SerializeField] private VolumeProfile picture = null!;
        [SerializeField] private Cubemap room = null!;

        [Header("Lamp")]
        [SerializeField] private Color lampColour = Color.white;
        [SerializeField] private float lampStrength = 1f;
        [SerializeField] private Vector3 lampPlace = new Vector3(-0.3f, 0.95f, -0.5f);
        [SerializeField] private Vector3 lampAim = new Vector3(0f, 0.12f, 0f);

        [Header("Window")]
        [SerializeField] private Color windowColour = Color.white;
        [SerializeField] private float windowStrength = 0.4f;
        [SerializeField] private Vector3 windowAngles = new Vector3(32f, 215f, 0f);

        [Header("Room")]
        [SerializeField, ColorUsage(false, true)] private Color above = Color.grey;
        [SerializeField, ColorUsage(false, true)] private Color around = Color.grey;
        [SerializeField, ColorUsage(false, true)] private Color below = Color.grey;
        [SerializeField] private Color night = Color.black;
        [SerializeField] private float fogStart = 2.5f;
        [SerializeField] private float fogEnd = 9f;

        /// <summary>The one material that draws every voxel mesh.</summary>
        public Material VoxelMaterial => voxelMaterial;

        /// <summary>For XRayGlass.</summary>
        public Material XRayMaterial => xrayMaterial;

        /// <summary>
        /// Sets the scene's room light and fog, and adds the lights under a new object. The origin is
        /// the middle of the desk top, with the viewer on the negative Z side.
        /// </summary>
        public GameObject Apply(Transform? parent)
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = above;
            RenderSettings.ambientEquatorColor = around;
            RenderSettings.ambientGroundColor = below;
            // Metal shows what is around it. With no skybox that is black, so brass needs a room to reflect.
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = room;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = night;
            RenderSettings.fogStartDistance = fogStart;
            RenderSettings.fogEndDistance = fogEnd;

            var holder = new GameObject("Booth Light");
            holder.transform.SetParent(parent, false);

            Light lamp = AddLight(holder.transform, "Lamp", LightType.Spot, lampColour, lampStrength);
            lamp.transform.localPosition = lampPlace;
            lamp.transform.localRotation = Quaternion.LookRotation(lampAim - lampPlace);
            lamp.range = 6f;
            lamp.spotAngle = 95f;
            lamp.innerSpotAngle = 45f;
            lamp.shadows = LightShadows.Soft;
            lamp.shadowNearPlane = 0.05f;

            Light window = AddLight(holder.transform, "Window", LightType.Directional, windowColour, windowStrength);
            window.transform.localRotation = Quaternion.Euler(windowAngles);

            var volume = holder.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.sharedProfile = picture;
            return holder;
        }

        /// <summary>Makes a camera show the picture this look is made for.</summary>
        public void Prepare(Camera camera)
        {
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = night;
            camera.allowHDR = true;
            camera.allowMSAA = true;
            camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        }

        private static Light AddLight(Transform parent, string name, LightType type, Color colour, float strength)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            var light = holder.AddComponent<Light>();
            light.type = type;
            light.color = colour;
            light.intensity = strength;
            light.shadows = LightShadows.None;
            return light;
        }
    }
}
