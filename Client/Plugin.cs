using System;
using BepInEx;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Reflection.Patching;
using System.Reflection;
using EFT.AssetsManager;
using EFT.InputSystem;
using HarmonyLib;
using UnityEngine;

[assembly: System.Reflection.AssemblyVersion("2.0.2.0")]
namespace Denmarino.MP5K.Client
{
    [BepInPlugin(Guid, "Denmarino-MP5Enhanced", "2.0.2")]
    [BepInDependency("com.sptushonka.core")]
    public sealed class Plugin : BasePlugin
    {
        private const string Guid = "com.denmarino.mp5k";
        private const string Model = "reciever_mp5k_hk_kurtz_std";
        private static Plugin instance;
        private static bool reported, warned;
        private sealed class PoolPatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() =>
                AccessTools.DeclaredMethod(typeof(AssetPoolObject), nameof(AssetPoolObject.OnGetFromPool), Type.EmptyTypes)
                ?? throw new MissingMethodException("AssetPoolObject.OnGetFromPool");
            [PatchPostfix]
            public static void Postfix(AssetPoolObject __instance) => AfterPool(__instance);
        }

        private sealed class CommandPatch : ModulePatch
        {
            protected override MethodBase GetTargetMethod() =>
                AccessTools.DeclaredMethod(typeof(EFT.GamePlayerOwner), nameof(EFT.GamePlayerOwner.TranslateCommand), new[] { typeof(ECommand) })
                ?? throw new MissingMethodException("GamePlayerOwner.TranslateCommand");
            [PatchPostfix]
            public static void Postfix(EFT.GamePlayerOwner __instance, ECommand __0) => AfterCommand(__instance, __0);
        }

        private PoolPatch pool;
        private CommandPatch command;
        public override void Load()
        {
            instance = this;
            try
            {
                pool = new PoolPatch();
                pool.Enable();
                Log.LogInfo("[MP5 Enhanced] Receiver pool patch ready.");
            }
            catch (Exception ex) { Log.LogError("[MP5 Enhanced] Model pool unavailable: " + ex); }
            try
            {
                command = new CommandPatch();
                command.Enable();
                Log.LogInfo("[MP5 Enhanced] 328LMF ToggleTacticalDevice ready.");
            }
            catch (Exception ex) { Log.LogError("[MP5 Enhanced] 328LMF input unavailable: " + ex); }
        }

        private static bool lightError;
        private static void AfterCommand(EFT.GamePlayerOwner __instance, ECommand __0)
        {
            if (__0 != ECommand.ToggleTacticalDevice || instance == null || __instance is null) return;
            try
            {
                if (SurefireAnchor.Toggle(__instance.Player))
                    __instance.Player.PlayTacticalSound();
            }
            catch (Exception ex)
            {
                if (!lightError) instance.Log.LogError("[MP5 Enhanced] 328LMF: " + ex);
                lightError = true;
            }
        }

        public override bool Unload()
        {
            command?.Disable();
            pool?.Disable();
            instance = null;
            return true;
        }

        // Игра вызывает этот метод и при повторном получении модели из пула.
        private static void AfterPool(AssetPoolObject __instance)
        {
            if (instance == null || !__instance) return;
            try
            {
                Transform root = __instance.transform;
                if (root.name.StartsWith("dm_mp5_sf328lmf", StringComparison.OrdinalIgnoreCase) || root.Find("dm_mp5_sf328lmf_LOD0"))
                {
                    var lamp = root.Find(SurefireAnchor.Node);
                    if (lamp) lamp.GetComponent<SurefireAnchor>()?.ResetLight();
                    return;
                }
                if (!root.Find(Model + "_LOD0") &&
                    (!root.Find("fireport") || !root.name.StartsWith(Model, StringComparison.OrdinalIgnoreCase)))
                    return;
                // Наблюдатель работает только на штатном узле одного ресивера.
                Transform stock = root.Find("mod_stock");
                if (stock && !stock.GetComponent<StockAnchor>())
                    stock.gameObject.AddComponent<StockAnchor>();
                if (root.Find("mod_muzzle")) return;
                Transform port = root.Find("fireport");
                if (!port)
                {
                    if (!warned) instance.Log.LogWarning("[MP5 Enhanced] В модели ресивера нет fireport.");
                    warned = true;
                    return;
                }

                // У обычной MP5 mod_muzzle и fireport совпадают. Используем fireport короткой модели.
                Transform socket = new GameObject("mod_muzzle").transform;
                socket.SetParent(root, false);
                socket.localPosition = port.localPosition;
                socket.localRotation = port.localRotation;
                socket.localScale = port.localScale;
                if (!reported) instance.Log.LogInfo("[MP5 Enhanced] Крепление mod_muzzle создано на ресивере MP5K.");
                reported = true;
            }
            catch (Exception ex)
            {
                if (!warned) instance.Log.LogError("[MP5 Enhanced] Ошибка модели: " + ex);
                warned = true;
            }
        }
    }
    // Подгонка для A2 и A3 только на MP5K. Модель самого предмета из пула не меняется.
    // Не выполняется каждый кадр. Срабатывает при смене приклада и показе модели.
    public sealed class StockAnchor : MonoBehaviour
    {
        public StockAnchor(IntPtr ptr) : base(ptr) { }
        private const string A2 = "stock_mp5_hk_a2_std";
        private const string A3 = "stock_mp5_hk_a3_std";
        private Vector3 originalPosition, originalScale;
        private bool ready;

        private void Awake()
        {
            originalPosition = transform.localPosition;
            originalScale = transform.localScale;
            ready = true;
        }

        private void OnEnable() => Refresh();
        private void OnTransformChildrenChanged() => Refresh();

        private static bool IsModel(Transform child, string model)
        {
            return child.name.Equals(model, StringComparison.OrdinalIgnoreCase) ||
                   child.name.StartsWith(model + "(Clone)", StringComparison.OrdinalIgnoreCase) ||
                   child.Find(model + "_LOD0") || child.Find(model + "_LOD1");
        }

        private void Refresh()
        {
            if (!ready) return;
            Transform anchor = transform;
            for (int i = 0; i < anchor.childCount; ++i)
            {
                Transform child = anchor.GetChild(i);
                if (IsModel(child, A3))
                {
                    // Локальная ось Z крепления соответствует высоте модели.
                    anchor.localPosition = originalPosition + new Vector3(0f, 0.00022f, 0.01035f);
                    anchor.localScale = new Vector3(originalScale.x * 1.065f, originalScale.y, originalScale.z * 1.035f);
                    return;
                }
                if (IsModel(child, A2))
                {
                    anchor.localPosition = originalPosition + new Vector3(0f, 0f, 0.0093f);
                    anchor.localScale = new Vector3(originalScale.x * 1.025f, originalScale.y, originalScale.z);
                    return;
                }
            }
            anchor.localPosition = originalPosition;
            anchor.localScale = originalScale;
        }
    }
}
