using GlobalEnums;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using KIS.Utils;
using UnityEngine;
using UnityEngine.Audio;

namespace KIS;

internal static class DreamGateManager
{
    private const int GroundLayerMask = (1 << (int)PhysLayers.TERRAIN) | (1 << (int)PhysLayers.HERO_DETECTOR);

    private static GameObject activeGateObject;
    private static bool isWarping;
    private static bool pendingKnightWarp;

    internal static bool IsPendingKnightWarp => pendingKnightWarp;

    internal static bool IsWarping
    {
        get
        {
            if (isWarping) return true;
            var knight = Knight.HeroController.SilentInstance;
            if (knight == null || !knight.gameObject.activeInHierarchy) return false;

            var dreamNail = knight.gameObject.LocateMyFSM("Dream Nail");
            if (dreamNail != null)
            {
                string state = dreamNail.ActiveStateName;
                if (state == "Warp Effect" || state == "Flower?" || state == "Warp End"
                    || state == "Leave Type" || state == "New Scene" || state == "Leave Dream")
                {
                    return true;
                }
            }

            var dreamReturn = knight.gameObject.LocateMyFSM("Dream Return");
            if (dreamReturn != null && dreamReturn.ActiveStateName != "Idle" && !string.IsNullOrEmpty(dreamReturn.ActiveStateName))
            {
                return true;
            }

            return false;
        }
    }

    internal static bool CanUseDreamGateHere(Vector2 worldPos)
    {
        var gm = GameManager.instance;
        if (gm == null || !gm.IsGameplayScene() || gm.IsMemoryScene() || gm.IsBossDoorScene())
            return false;

        return NoTeleportRegion.GetTeleportBlockedState(worldPos) != NoTeleportRegion.TeleportAllowState.Blocked;
    }

    internal static void SetupKnight(GameObject knightGo)
    {
        if (knightGo == null) return;

        var dreamNail = knightGo.LocateMyFSM("Dream Nail");
        var dreamReturn = knightGo.LocateMyFSM("Dream Return");

        if (dreamNail != null)
        {
            var heroVar = dreamNail.FsmVariables.FindFsmGameObject("Hero");
            if (heroVar != null) heroVar.Value = knightGo;

            // Can Set?: disable HK1-only GameMap.GetInRoom and enforce Silksong native NoTeleportRegion rules.
            dreamNail.DisableAction("Can Set?", 10);
            dreamNail.InsertCustomAction("Can Set?", (fsm) =>
            {
                var k = Knight.HeroController.SilentInstance;
                if (k == null || !Knight.PlayerData.instance.hasDreamGate || !CanUseDreamGateHere(k.transform.position))
                {
                    fsm.SendEvent("FAIL");
                    return;
                }
                var allowVar = fsm.FsmVariables.FindFsmBool("Dream Gate Allowed");
                if (allowVar != null) allowVar.Value = true;
            }, 0);

            // Set: disable HK1-only GameMap.PositionDreamGateMarker.
            dreamNail.DisableAction("Set", 0);

            // Spawn Gate: record exact grounded Knight position and ensure a visible Dream Gate object is spawned.
            dreamNail.DisableAction("Spawn Gate", 0);
            dreamNail.DisableAction("Spawn Gate", 1);
            dreamNail.AddCustomAction("Spawn Gate", (fsm) =>
            {
                var k = Knight.HeroController.SilentInstance;
                var gm = GameManager.instance;
                if (k == null || gm == null) return;

                Vector3 groundPos = k.FindGroundPoint(k.transform.position);
                string sceneName = gm.GetSceneNameString();
                var kpd = Knight.PlayerData.instance;
                if (kpd != null)
                {
                    kpd.SetString("dreamGateScene", sceneName);
                    kpd.SetFloat("dreamGateX", groundPos.x);
                    kpd.SetFloat("dreamGateY", groundPos.y);
                }
                SpawnGateVisual(groundPos);
            });

            // Can Warp?: free/infinite use (skip dreamOrbs < 1 check), require valid target scene & Silksong teleport check.
            dreamNail.DisableAction("Can Warp?", 1);
            dreamNail.DisableAction("Can Warp?", 2);
            dreamNail.InsertCustomAction("Can Warp?", (fsm) =>
            {
                var k = Knight.HeroController.SilentInstance;
                var kpd = Knight.PlayerData.instance;
                string targetScene = kpd?.GetString("dreamGateScene");
                if (k == null || kpd == null || !kpd.hasDreamGate || string.IsNullOrEmpty(targetScene)
                    || !CanUseDreamGateHere(k.transform.position))
                {
                    fsm.SendEvent("FAIL");
                    return;
                }
                var warpAllow = fsm.FsmVariables.FindFsmBool("Dream Warp Allowed");
                if (warpAllow != null) warpAllow.Value = true;
            }, 0);

            // Check Scene: replace HK1 GG_* checks with Silksong native teleport check.
            for (int i = 0; i <= 5; i++)
                dreamNail.DisableAction("Check Scene", i);
            dreamNail.InsertCustomAction("Check Scene", (fsm) =>
            {
                var k = Knight.HeroController.SilentInstance;
                if (k == null || !CanUseDreamGateHere(k.transform.position))
                {
                    fsm.SendEvent("CANCEL");
                }
            }, 0);

            // Warp Effect: lock character switching during warp sequence.
            dreamNail.InsertCustomAction("Warp Effect", () => { isWarping = true; }, 0);

            // Warp End & New Scene: prevent HK1 audio snapshots/music cues from muting Knight audio in Silksong.
            dreamNail.DisableAction("Warp End", 1);
            dreamNail.DisableAction("New Scene", 2);
            dreamNail.DisableAction("New Scene", 3);
            dreamNail.DisableAction("New Scene", 4);

            // Cancel / Inactive: ensure charge visuals and warping lock are cleared.
            dreamNail.AddCustomAction("Cancel", () =>
            {
                isWarping = false;
                pendingKnightWarp = false;
                CleanupDreamVisuals();
            });
            dreamNail.AddCustomAction("Inactive", CleanupDreamVisuals);
        }

        if (dreamReturn != null)
        {
            var heroVar = dreamReturn.FsmVariables.FindFsmGameObject("Hero");
            if (heroVar != null) heroVar.Value = knightGo;

            // Warp In: do not deduct dreamOrbs or trigger essence HUD popups (free/infinite use).
            dreamReturn.DisableAction("Warp In", 9);
            dreamReturn.DisableAction("Warp In", 10);
            dreamReturn.InsertCustomAction("Warp In", (fsm) =>
            {
                var skip = fsm.FsmVariables.FindFsmBool("Skip Remove Orbs");
                if (skip != null) skip.Value = true;
            }, 0);

            // Position: ensure Knight and Hornet land accurately on the saved gate ground position.
            dreamReturn.InsertCustomAction("Position", () =>
            {
                PositionHeroAtDreamGate();
            }, 0);

            // Regain Control: guarantee visibility, audio snapshot restoration, and unlock character switching.
            dreamReturn.AddCustomAction("Regain Control", () =>
            {
                var k = Knight.HeroController.SilentInstance;
                if (k != null)
                {
                    var mr = k.GetComponent<MeshRenderer>();
                    if (mr != null) mr.enabled = true;
                }
                RestoreKnightAudioSnapshots();
                CleanupDreamVisuals();
                isWarping = false;
            });
        }
    }

    internal static void WarpToDreamGate(GameManager gm)
    {
        if (gm == null) return;
        var kpd = Knight.PlayerData.instance;
        string targetScene = kpd?.GetString("dreamGateScene");
        if (string.IsNullOrEmpty(targetScene))
        {
            isWarping = false;
            pendingKnightWarp = false;
            return;
        }

        isWarping = true;
        pendingKnightWarp = true;
        var knight = Knight.HeroController.SilentInstance;
        if (knight != null)
        {
            var dreamReturn = knight.gameObject.LocateMyFSM("Dream Return");
            if (dreamReturn != null)
            {
                var gateReturning = dreamReturn.FsmVariables.FindFsmBool("Gate Returning");
                if (gateReturning != null) gateReturning.Value = true;
            }

            // Reset Dream Nail FSM so it does not stay stuck in "New Scene".
            var dreamNail = knight.gameObject.LocateMyFSM("Dream Nail");
            if (dreamNail != null)
            {
                dreamNail.SetState("Inactive");
            }
        }

        gm.entryGateName = "dreamGate";
        gm.targetScene = targetScene;
        gm.entryDelay = 0f;
        gm.cameraCtrl?.FreezeInPlace(false);
        gm.BeginSceneTransition(new GameManager.SceneLoadInfo
        {
            AlwaysUnloadUnusedAssets = true,
            EntryGateName = "dreamGate",
            PreventCameraFadeOut = true,
            SceneName = targetScene,
            Visualization = GameManager.SceneLoadVisualizations.ThreadMemory
        });
    }

    internal static bool TryGetSavedGatePosition(out Vector3 groundedPos)
    {
        groundedPos = Vector3.zero;
        var kpd = Knight.PlayerData.instance;
        var knight = Knight.HeroController.SilentInstance;
        if (kpd == null || knight == null) return false;

        string savedScene = kpd.GetString("dreamGateScene");
        if (string.IsNullOrEmpty(savedScene)) return false;

        float gx = kpd.GetFloat("dreamGateX");
        float gy = kpd.GetFloat("dreamGateY");
        groundedPos = knight.FindGroundPoint(new Vector2(gx, gy), useExtended: true);
        return true;
    }

    internal static void PositionHeroAtDreamGate()
    {
        if (!TryGetSavedGatePosition(out var pos)) return;

        var knight = Knight.HeroController.SilentInstance;
        var hornet = HeroController.UnsafeInstance;
        if (knight != null)
        {
            knight.transform.SetPosition2D(pos.x, pos.y);
            var rb = knight.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;
        }
        if (hornet != null)
        {
            hornet.transform.SetPosition2D(pos.x, pos.y);
        }
    }

    internal static void OnEnterSceneDreamGate()
    {
        pendingKnightWarp = false;
        PositionHeroAtDreamGate();

        var knight = Knight.HeroController.SilentInstance;
        if (knight == null)
        {
            isWarping = false;
            return;
        }

        knight.EnterSceneDreamGate();

        var hornet = HeroController.UnsafeInstance;
        if (hornet != null)
        {
            var mr = hornet.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }

        if (TryGetSavedGatePosition(out var pos))
        {
            SpawnGateVisual(pos);
        }

        var dreamReturn = knight.gameObject.LocateMyFSM("Dream Return");
        if (dreamReturn != null)
        {
            var gateReturning = dreamReturn.FsmVariables.FindFsmBool("Gate Returning");
            if (gateReturning != null) gateReturning.Value = true;
            if (dreamReturn.ActiveStateName != "Idle")
                dreamReturn.SetState("Idle");
        }

        PlayMakerFSM.BroadcastEvent("LEVEL LOADED");
    }

    internal static void OnExternalDreamGateEnter(HeroController hornet)
    {
        var knight = Knight.HeroController.SilentInstance;
        if (knight == null) return;

        if (hornet != null)
        {
            Vector3 hPos = hornet.transform.position;
            knight.transform.SetPosition2D(hPos.x, hPos.y);
            var rb = knight.GetComponent<Rigidbody2D>();
            if (rb != null) rb.linearVelocity = Vector2.zero;

            var mr = hornet.GetComponent<MeshRenderer>();
            if (mr != null) mr.enabled = false;
        }

        var dreamReturn = knight.gameObject.LocateMyFSM("Dream Return");
        if (dreamReturn != null)
        {
            var gateReturning = dreamReturn.FsmVariables.FindFsmBool("Gate Returning");
            if (gateReturning != null) gateReturning.Value = false;
        }

        knight.EnterSceneDreamGate();
    }

    internal static void OnSceneStarted()
    {
        var gm = GameManager.instance;
        if (gm != null && gm.entryGateName != "dreamGate")
            pendingKnightWarp = false;

        var kpd = Knight.PlayerData.instance;
        if (gm == null || kpd == null || !gm.IsGameplayScene()) return;

        string savedScene = kpd.GetString("dreamGateScene");
        if (string.IsNullOrEmpty(savedScene) || savedScene != gm.GetSceneNameString()) return;

        float gx = kpd.GetFloat("dreamGateX");
        float gy = kpd.GetFloat("dreamGateY");
        if (gx == 0f && gy == 0f) return;

        SpawnGateVisual(new Vector3(gx, gy, 0.004f));
    }

    internal static Vector3 GetGroundSurfacePosition(Vector3 heroPos)
    {
        if (Helper.IsRayHittingNoTriggers(heroPos, Vector2.down, 4f, GroundLayerMask, out var hit))
        {
            return new Vector3(hit.point.x, hit.point.y - 0.02f, 0.006f);
        }

        var knight = Knight.HeroController.SilentInstance;
        float footOffset = knight != null && knight.col2d != null
            ? (knight.col2d.bounds.extents.y - knight.col2d.offset.y + 0.02f)
            : 1.42f;
        return new Vector3(heroPos.x, heroPos.y - footOffset, 0.006f);
    }

    internal static void SpawnGateVisual(Vector3 heroPos)
    {
        if (activeGateObject != null)
        {
            Object.Destroy(activeGateObject);
            activeGateObject = null;
        }

        if (!KnightInSilksong.loaded_gos.TryGetValue("dream_gate_object", out var prefab) || prefab == null)
            return;

        Vector3 surfacePos = GetGroundSurfacePosition(heroPos);
        activeGateObject = Object.Instantiate(prefab, surfacePos, Quaternion.identity);
        activeGateObject.SetActive(true);
    }

    internal static void RestoreKnightAudioSnapshots()
    {
        if (PreProcess.Instance == null) return;
        foreach (var mixer in PreProcess.Instance.share_mixer_group)
        {
            if (mixer == null) continue;
            AudioMixerSnapshot snap = mixer.FindSnapshot("Normal")
                ?? mixer.FindSnapshot("Standard")
                ?? mixer.FindSnapshot("Default");
            snap?.TransitionTo(0.25f);
        }
    }

    internal static void CleanupDreamVisuals()
    {
        var knight = Knight.HeroController.SilentInstance;
        if (knight != null)
        {
            var dreamEffects = knight.gameObject.FindGameObjectInChildren("Dream Effects");
            if (dreamEffects != null)
            {
                string[] chargeObjects = ["DG Set Charge", "DG Set Ready", "DG Warp Charge"];
                foreach (var name in chargeObjects)
                {
                    var child = dreamEffects.FindGameObjectInChildren(name);
                    if (child != null && child.activeSelf)
                        child.SetActive(false);
                }
            }
        }

        // Ensure Dream Gate HUD symbol does not remain stuck visible after switching characters.
        var hud = KnightInSilksong.Instance?.hud_instance;
        if (hud != null)
        {
            var dreamOrb = hud.FindGameObjectInChildren("Dream Orb");
            if (dreamOrb != null)
            {
                foreach (var r in dreamOrb.GetComponentsInChildren<Renderer>(true))
                {
                    if (r != null) r.enabled = false;
                }
            }
        }
    }
}
