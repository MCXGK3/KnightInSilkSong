using GlobalEnums;
using KIS;

internal sealed class KnightAcidMaggotController : MonoBehaviour
{
    internal const int SoulPerSilk = 11;
    private static readonly Color MaggotedHudColor = new(0.561f, 0.553f, 0.345f, 1f);
    private const float HudMaggotFadeTime = 0.3f;

    private Knight.HeroController knight;
    private PlayMakerFSM spellControl;
    private float maggotEatDelayLeft;
    private float maggotEatDurationLeft;
    private int lastTrackedSoul = -1;

    private readonly System.Collections.Generic.List<tk2dSprite> hudLiquidSprites = new();
    private SpriteRenderer hudOrbFullRenderer;
    private GameObject cachedHudRoot;
    private float hudMaggotBlend = -1f;

    private void OnEnable()
    {
        knight = GetComponent<Knight.HeroController>();
        spellControl = gameObject.LocateMyFSM("Spell Control");
        ResetMaggotEatTimer();
        hudMaggotBlend = -1f;
    }

    private void OnDisable()
    {
        ResetMaggotEatTimer();
    }

    private void ResetMaggotEatTimer()
    {
        maggotEatDelayLeft = 0f;
        maggotEatDurationLeft = 0f;
        lastTrackedSoul = -1;
    }

    internal static int GetTotalSoul(Knight.HeroController hc)
    {
        if (!hc || hc.playerData == null) return 0;
        return Mathf.Max(0, hc.playerData.MPCharge) + Mathf.Max(0, hc.playerData.MPReserve);
    }

    internal static bool HasSoul(Knight.HeroController hc) => GetTotalSoul(hc) > 0;

    internal static void DrainSoulForSilk(int silkAmount)
    {
        if (silkAmount <= 0) return;
        var hc = Knight.HeroController.SilentInstance;
        if (!hc || !hc.isActiveAndEnabled || hc.playerData == null) return;

        int remaining = silkAmount * SoulPerSilk;
        int fromMain = Mathf.Min(hc.playerData.MPCharge, remaining);
        if (fromMain > 0)
        {
            hc.TakeMP(fromMain);
            remaining -= fromMain;
        }

        if (remaining > 0 && hc.playerData.MPReserve > 0)
        {
            int fromReserve = Mathf.Min(hc.playerData.MPReserve, remaining);
            if (fromReserve > 0)
            {
                hc.TakeReserveMP(fromReserve);
            }
        }
    }

    internal static void ApplyAcidDamageProperties(DamageHero damager)
    {
        if (!damager) return;
        var hornet = HeroController.instance;
        if (!hornet) return;

        var flags = damager.damagePropertyFlags;
        if ((flags & DamagePropertyFlags.Acid) != DamagePropertyFlags.None && hornet.tagDamageTaker && hornet.acidDamageTag)
        {
            hornet.tagDamageTaker.RemoveDamageTagFromStack(hornet.acidDamageTag);
            hornet.tagDamageTaker.AddDamageTagToStack(hornet.acidDamageTag);
        }

        if ((flags & DamagePropertyFlags.SilkAcid) == DamagePropertyFlags.SilkAcid && hornet.spawnedSilkAcid)
        {
            hornet.spawnedSilkAcid.SetActive(false);
            hornet.spawnedSilkAcid.SetActive(true);
        }
    }

    internal static bool ApplyTagDamageToKnight(DamageTag.DamageTagInstance damageTagInstance)
    {
        var hc = Knight.HeroController.SilentInstance;
        if (!hc || !hc.isActiveAndEnabled || hc.playerData == null) return false;
        if (hc.cState.dead || hc.cState.hazardDeath || hc.cState.transitioning) return false;

        int amount = damageTagInstance.amount;
        if (amount <= 0) return true;

        if (!hc.takeNoDamage && !hc.playerData.invinciTest)
        {
            hc.audioCtrl?.PlaySound(HeroSounds.TAKE_HIT);
            hc.TakeHealth(amount);
            if (hc.playerData.health <= 0)
            {
                hc.StartCoroutine(hc.Die());
            }
        }

        return true;
    }

    internal static bool TryConsumeMaggotOnFocusHeal(Knight.HeroController hc)
    {
        if (!KnightInSilksong.IsKnight || !hc) return false;
        var hornet = HeroController.instance;
        if (!hornet || !hornet.cState.isMaggoted) return false;

        var ctrl = hc.GetComponent<KnightAcidMaggotController>();
        var spells = ctrl ? ctrl.spellControl : hc.gameObject.LocateMyFSM("Spell Control");
        if (!spells || spells.ActiveStateName is not ("Focus Heal" or "Focus Heal 2")) return false;

        MaggotRegion.SetIsMaggoted(false);
        return true;
    }

    private void EnsureHudTintRefs()
    {
        var hud = KnightInSilksong.Instance?.hud_instance;
        if (!hud || hud == cachedHudRoot) return;

        cachedHudRoot = hud;
        hudLiquidSprites.Clear();
        hudOrbFullRenderer = null;

        var soulOrb = hud.FindGameObjectInChildren("Soul Orb");
        if (!soulOrb) return;

        var liquid = soulOrb.transform.Find("SoulOrb_fill/Liquid");
        if (liquid && liquid.TryGetComponent<tk2dSprite>(out var liquidSprite))
            hudLiquidSprites.Add(liquidSprite);

        var vessels = soulOrb.transform.Find("Vessels");
        if (vessels)
        {
            for (int i = 1; i <= 4; i++)
            {
                var vessel = vessels.Find("Vessel " + i);
                if (vessel && vessel.TryGetComponent<tk2dSprite>(out var vesselSprite))
                    hudLiquidSprites.Add(vesselSprite);
            }
        }

        var orbFull = soulOrb.transform.Find("Orb Full");
        if (orbFull) orbFull.TryGetComponent(out hudOrbFullRenderer);
    }

    private void UpdateHudMaggotTint(bool isMaggoted)
    {
        EnsureHudTintRefs();
        float target = isMaggoted ? 1f : 0f;
        float next = hudMaggotBlend < 0f
            ? target
            : Mathf.MoveTowards(hudMaggotBlend, target, Time.unscaledDeltaTime / HudMaggotFadeTime);

        bool changed = !Mathf.Approximately(next, hudMaggotBlend);
        hudMaggotBlend = next;

        // Re-apply while maggoted because Liquid Control / Update Vessels reset sprite color on MP changes.
        if (!changed && hudMaggotBlend <= 0f) return;

        Color tint = Color.Lerp(Color.white, MaggotedHudColor, hudMaggotBlend);
        for (int i = 0; i < hudLiquidSprites.Count; i++)
        {
            var sprite = hudLiquidSprites[i];
            if (sprite && sprite.color != tint) sprite.color = tint;
        }
        if (hudOrbFullRenderer)
        {
            Color c = hudOrbFullRenderer.color;
            Color desired = new(tint.r, tint.g, tint.b, c.a);
            if (c != desired) hudOrbFullRenderer.color = desired;
        }
    }

    private void LateUpdate()
    {
        if (!KnightInSilksong.IsKnight || !knight || !knight.isActiveAndEnabled) return;
        var hornet = HeroController.instance;
        var gm = GameManager.instance;
        if (!hornet || hornet.enabled || !gm || gm.isPaused || !gm.IsGameplayScene()) return;

        UpdateHudMaggotTint(hornet.cState.isMaggoted);

        var state = knight.cState;
        if (state.dead || hornet.cState.dead || state.transitioning || gm.IsInSceneTransition)
        {
            ResetMaggotEatTimer();
            return;
        }

        if (hornet.tagDamageTaker)
        {
            hornet.tagDamageTaker.Tick(canTakeDamage: true);
        }

        if (state.dead || hornet.cState.dead) return;

        bool canEat = !state.hazardDeath && !state.hazardRespawning
            && !hornet.cState.hazardDeath && !hornet.cState.hazardRespawning
            && !state.focusing && !hornet.cState.isBinding
            && hornet.cState.isMaggoted && !hornet.cState.swimming;

        int currentSoul = GetTotalSoul(knight);
        if (canEat && currentSoul > 0)
        {
            float firstDelay = hornet.MAGGOTED_SILK_EAT_DELAY_FIRST;
            float delay = hornet.MAGGOTED_SILK_EAT_DELAY;
            float duration = hornet.MAGGOTED_SILK_EAT_DURATION;

            if (maggotEatDurationLeft <= 0f)
            {
                if (maggotEatDelayLeft <= 0f)
                {
                    maggotEatDelayLeft = firstDelay;
                }
                else
                {
                    maggotEatDelayLeft -= Time.deltaTime;
                }

                if (maggotEatDelayLeft <= 0f)
                {
                    maggotEatDurationLeft = duration;
                }
            }
            else
            {
                if (lastTrackedSoul >= 0 && lastTrackedSoul != currentSoul)
                {
                    maggotEatDurationLeft = duration;
                }
                else
                {
                    maggotEatDurationLeft -= Time.deltaTime;
                }

                if (maggotEatDurationLeft <= 0f)
                {
                    DrainSoulForSilk(1);
                    currentSoul = GetTotalSoul(knight);
                    maggotEatDurationLeft = 0f;
                    maggotEatDelayLeft = currentSoul > 0 ? delay : 0f;
                }
            }

            lastTrackedSoul = currentSoul;
        }
        else
        {
            ResetMaggotEatTimer();
        }
    }
}
