using EFT;
using UnityEngine;
using UnityEngine.Rendering;

namespace Denmarino.MP5K.Client
{
    // This transform is part of the handguard itself. It never receives an inventory item.
    public sealed class SurefireAnchor : MonoBehaviour
    {
        public SurefireAnchor(System.IntPtr ptr) : base(ptr) { }
        public const string Node = "dm_sf328_emitter";
        private Light beam;
        private Texture2D pattern;
        private Player owner;
        private Player.FirearmController weapon;
        private Transform root;
        private int lastFrame = -1;

        private static Transform FindEmitter(Transform model)
        {
            if (!model) return null;
            foreach (var t in model.GetComponentsInChildren<Transform>(false))
                if (t.name == Node && t.parent && t.parent.Find("dm_mp5_sf328lmf_LOD0")) return t;
            return null;
        }

        internal static bool Toggle(Player player)
        {
            if (!player || !player.IsYourPlayer ||
                !(player.HandsController is Player.FirearmController gun) || !gun) return false;
            var model = gun.ControllerGameObject;
            var scope = model ? model.transform : null;
            var lens = FindEmitter(scope);
            if (!lens)
            {
                scope = gun.WeaponRoot;
                lens = FindEmitter(scope);
            }
            if (!lens) return false;
            var driver = lens.GetComponent<SurefireAnchor>();
            if (!driver) driver = lens.gameObject.AddComponent<SurefireAnchor>();
            if (driver.lastFrame == Time.frameCount) return false;
            driver.lastFrame = Time.frameCount;
            if (!driver.beam) driver.CreateBeam();
            if (driver.beam.enabled) driver.ResetLight();
            else
            {
                driver.owner = player;
                driver.weapon = gun;
                driver.root = scope;
                driver.beam.enabled = true;
                driver.enabled = true;
            }
            return true;
        }

        private void CreateBeam()
        {
            // XC1 photometric settings. Independent falloff texture, no external prefab dependency.
            const int size = 128;
            pattern = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            pattern.name = "DM 328LMF";
            pattern.wrapMode = TextureWrapMode.Clamp;
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; ++i)
            {
                float x = (i % size + .5f) * (2f / size) - 1f;
                float y = (i / size + .5f) * (2f / size) - 1f;
                float r2 = x*x + y*y;
                float a = (.26f + .74f * Mathf.Exp(-14f*r2)) * Mathf.SmoothStep(1f, 0f, r2);
                pixels[i] = new Color32(255, 255, 255, (byte)(255f*a));
            }
            pattern.SetPixels32(pixels);
            pattern.Apply(false, true);
            beam = gameObject.AddComponent<Light>();
            beam.enabled = false;
            beam.type = LightType.Spot;
            beam.color = Color.white;
            beam.intensity = 1.5f;
            beam.range = 30f;
            beam.spotAngle = 65f;
            beam.innerSpotAngle = 6f;
            beam.renderMode = LightRenderMode.ForcePixel;
            beam.shadows = LightShadows.Soft;
            beam.shadowResolution = LightShadowResolution.Medium;
            beam.shadowStrength = 1f;
            beam.shadowBias = .0015f;
            beam.shadowNormalBias = .1f;
            beam.shadowNearPlane = .1f;
            beam.cullingMask = -1;
            beam.cookie = pattern;
        }

        private void LateUpdate()
        {
            if (!owner || !weapon || !root || owner.HandsController != weapon || !transform.IsChildOf(root))
                ResetLight();
        }

        private void OnDisable()
        {
            if (beam) beam.enabled = false;
            owner = null;
            weapon = null;
            root = null;
        }

        internal void ResetLight()
        {
            OnDisable();
            enabled = false;
        }
        private void OnTransformParentChanged() => ResetLight();
        private void OnDestroy()
        {
            if (beam) Destroy(beam);
            if (pattern) Destroy(pattern);
        }
    }
}
