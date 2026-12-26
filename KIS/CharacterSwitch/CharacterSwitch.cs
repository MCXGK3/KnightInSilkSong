using GlobalEnums;
using UnityEngine.SceneManagement;
using KnightHero = Knight.HeroController;

namespace KIS;

public partial class KnightInSilksong
{
    private enum SwitchAvailability { Allowed, Busy, Blocked }

    private enum SwitchPhase { Idle, Pending, Closing }
    private const float MinimumPending = 0.1f;
    private const float PendingTimeout = 3f;
    private const float ClosingDuration = 0.1f;
    private SwitchPhase switchPhase;
    private float phaseStarted;
    private bool waitingForRecoil;
    internal static bool IsSwitching => Instance && Instance.switchPhase != SwitchPhase.Idle;
    private int requestedScene;
    private bool? storyTarget;
    private PlayMakerFSM hornetArts, knightArts;
    private Transform knightSpells, screamHeads, abyssHeads, quakeMega;

    internal void QueueStorySwitch(bool toKnight)
    {
        storyTarget = toKnight;
        requestedScene = SceneManager.GetActiveScene().handle;
    }

    // Story events, loading savestates and returning to the menu own their placement.
    internal void SetKnightActive(bool active)
    {
        CancelSwitch();
        storyTarget = null;
        shouldToggleKnight = false;
        if (active != iskight) PerformSwitch(active, preserveMotion: false);
    }

    // Also used by DebugMod's key binding and menu.
    internal void ToggleKnight()
    {
        if (storyTarget.HasValue || switchPhase == SwitchPhase.Closing) return;
        if (switchPhase == SwitchPhase.Pending)
        {
            CancelSwitch();
            return;
        }
        if (GetSwitchAvailability() == SwitchAvailability.Blocked) return;
        requestedScene = SceneManager.GetActiveScene().handle;
        switchPhase = SwitchPhase.Pending;
        phaseStarted = Time.time;
        waitingForRecoil = InRecoil();
        ClearActionQueues();
        PlaySwitchEffect(!iskight);
    }

    private void UpdateSwitchInput()
    {
        if (storyTarget.HasValue)
        {
            if (requestedScene == SceneManager.GetActiveScene().handle)
                SetKnightActive(storyTarget.Value);
            else storyTarget = null;
            return;
        }
        if (shouldToggleKnight || (KeybindEnabled && Input.GetKeyDown(toggleButton.Value)))
        {
            shouldToggleKnight = false;
            ToggleKnight();
        }
    }

    private bool InRecoil()
    {
        if (iskight)
        {
            var cs = KnightHero.SilentInstance.cState;
            return cs.recoilFrozen || cs.recoiling;
        }
        var hornet = HeroController.UnsafeInstance.cState;
        return hornet.recoilFrozen || hornet.recoiling;
    }

    private void CancelSwitch()
    {
        switchPhase = SwitchPhase.Idle;
        StopSwitchEffect();
    }

    private void LateUpdate()
    {
        if (switchPhase == SwitchPhase.Idle) return;
        var availability = GetSwitchAvailability();
        if (storyTarget.HasValue || requestedScene != SceneManager.GetActiveScene().handle
            || availability == SwitchAvailability.Blocked)
        {
            CancelSwitch();
            return;
        }
        // A request made during recoil may wait it out. A new hit interrupts the switch.
        bool recoiling = InRecoil();
        if (recoiling && !waitingForRecoil)
        {
            CancelSwitch();
            return;
        }
        waitingForRecoil = recoiling;
        FollowSwitchTarget();
        float elapsed = Time.time - phaseStarted;
        if (switchPhase == SwitchPhase.Pending)
        {
            if (elapsed >= PendingTimeout)
            {
                CancelSwitch();
                return;
            }
            if (elapsed < MinimumPending || availability == SwitchAvailability.Busy) return;
            switchPhase = SwitchPhase.Closing;
            phaseStarted = Time.time;
            playingEffect?.Close();
            return;
        }

        if (availability != SwitchAvailability.Allowed)
        {
            CancelSwitch();
            return;
        }
        // Keep the same timing if the animation asset is missing, and bound a lost callback.
        if (playingEffect == null && elapsed < ClosingDuration) return;
        if (playingEffect != null && !playingEffect.Finished && elapsed < ClosingDuration * 2) return;
        var effect = playingEffect;
        CancelSwitch();
        PerformSwitch(!iskight, preserveMotion: true);
        effect?.PlayBurst();
    }

    private static bool RunningAction(PlayMakerFSM fsm) =>
        fsm && fsm.isActiveAndEnabled && fsm.ActiveStateName is not (null or "" or "Inactive" or "Init");

    private static bool UsingNailArt(GameObject hero, ref PlayMakerFSM arts)
    {
        if (!arts || arts.gameObject != hero)
            arts = hero.LocateMyFSM("Nail Arts");
        return RunningAction(arts);
    }

    private bool SpellFinishing(KnightHero knight)
    {
        // These child effects outlive Spell Control. Detached projectiles never hold up a switch.
        if (!knightSpells || knightSpells.parent != knight.transform)
        {
            knightSpells = knight.transform.Find("Spells");
            if (!knightSpells) return false;
            screamHeads = knightSpells.Find("Scr Heads");
            abyssHeads = knightSpells.Find("Scr Heads 2");
            quakeMega = knightSpells.Find("Q Mega");
        }
        static bool Active(Transform effect) => effect && effect.gameObject.activeInHierarchy;
        return Active(screamHeads) || Active(abyssHeads) || Active(quakeMega);
    }

    private SwitchAvailability GetSwitchAvailability()
    {
        var gm = GameManager.instance;
        var h = HeroController.UnsafeInstance;
        if (!gm || !h || !gm.IsGameplayScene() || gm.GameState != GameState.PLAYING || gm.isPaused || gm.IsInSceneTransition
            || gm.RespawningHero || SlideSurface.IsHeroSliding || DreamGateManager.IsWarping || PlayerData.instance.isInventoryOpen)
            return SwitchAvailability.Blocked;

        var hornet = h.cState;
        if (hornet.dead || hornet.hazardDeath || hornet.hazardRespawning || hornet.isCaptured
            || hornet.isInCutsceneMovement || hornet.isPaused || hornet.transitioning
            || hornet.needolinPlayingMemory || hornet.superDashing)
            return SwitchAvailability.Blocked;

        // The water controller owns input on the surface. Only hand off a settled swim.
        if (hornet.swimming)
        {
            var water = h.WaterCtrl;
            if (!water || !water.IsInWater || !water.insideRegion || water.insideRegion.IsFlowHazard
                || water.CurrentState == HeroWaterController.States.Inactive
                || water.isRoarLocked || water.isEnterTumbling)
                return SwitchAvailability.Blocked;

            if (iskight)
            {
                var k = KnightHero.SilentInstance;
                var knightWater = k ? k.GetComponent<KnightWaterController>() : null;
                if (!knightWater || !knightWater.IsSettledOnSurface())
                    return SwitchAvailability.Blocked;
            }
            else if (water.CurrentState == HeroWaterController.States.Entered)
            {
                return SwitchAvailability.Blocked;
            }
        }

        if (iskight)
        {
            var k = KnightHero.SilentInstance;
            if (!k || k.transitionState != HeroTransitionState.WAITING_TO_TRANSITION)
                return SwitchAvailability.Blocked;
            var cs = k.cState;
            if (cs.dead || cs.hazardDeath || cs.hazardRespawning || cs.transitioning || cs.swimming || cs.superDashing)
                return SwitchAvailability.Blocked;
            var spell = k.spellControl;
            // Holding Focus can chain heals. Never queue a switch into the next heal.
            if (cs.focusing || (spell && spell.ActiveStateName?.StartsWith("Focus", StringComparison.Ordinal) == true))
                return SwitchAvailability.Blocked;
            if (UsingNailArt(k.gameObject, ref knightArts) || RunningAction(spell) || SpellFinishing(k))
                return SwitchAvailability.Busy;
            if (cs.recoilFrozen || cs.recoiling || cs.attacking || cs.dashing || cs.backDashing
                || cs.shadowDashing || cs.casting || cs.spellQuake || cs.nailCharging || k.nailArt_cyclone)
                return SwitchAvailability.Busy;
            if (cs.doubleJumping && k.rb2d.linearVelocityY <= 0) return SwitchAvailability.Busy;
            if (!hornet.swimming && (!k.acceptingInput || k.controlReqlinquished || k.hero_state == ActorStates.no_input))
                return SwitchAvailability.Blocked;
        }
        else
        {
            if (h.transitionState != HeroTransitionState.WAITING_TO_TRANSITION)
                return SwitchAvailability.Blocked;
            // Charged attacks take control and set no_input until the crest's attack finishes.
            if (UsingNailArt(h.gameObject, ref hornetArts)) return SwitchAvailability.Busy;
            if (hornet.recoilFrozen || hornet.recoiling || hornet.attacking || hornet.dashing
                || hornet.backDashing || hornet.shadowDashing || hornet.casting || hornet.focusing
                || hornet.spellQuake || hornet.isBinding || hornet.isHarpoonDashing || hornet.isToolThrowing
                || hornet.isUsingSilkSkill || hornet.nailCharging || hornet.mantling || hornet.parrying
                || hornet.parryAttack || hornet.downSpiking || hornet.wallScrambling || hornet.whipLashing)
                return SwitchAvailability.Busy;
            if (hornet.doubleJumping && h.rb2d.linearVelocityY <= 0) return SwitchAvailability.Busy;
            if (h.superJumpFSM && h.superJumpFSM.isActiveAndEnabled
                && h.superJumpFSM.ActiveStateName is not (null or "" or "Inactive" or "Idle"))
                return SwitchAvailability.Blocked;
            if (!hornet.swimming && (!h.acceptingInput || h.controlReqlinquished || h.hero_state == ActorStates.no_input))
                return SwitchAvailability.Blocked;
        }
        return SwitchAvailability.Allowed;
    }

    private struct SwitchMotion
    {
        public Vector2 velocity;
        public Vector3 position;
        public float feet;
        public bool grounded, facingRight, doubleJumped, airDashed, lookingUp, lookingDown;
        public float protection;
    }

    private float knightProtectionUntil;

    // Disabling the Knight's GameObject stops the coroutine that normally ends the pulse.
    [HarmonyPatch(typeof(KnightHero), nameof(KnightHero.Invulnerable), MethodType.Normal)]
    private class TrackKnightProtection : GeneralPatch
    {
        public static void Prefix(float duration)
        {
            Instance.knightProtectionUntil = Time.time + duration;
        }
    }

    private SwitchMotion CaptureMotion(HeroController h)
    {
        var k = KnightHero.SilentInstance;
        var body = iskight ? k.rb2d : h.rb2d;
        var motion = new SwitchMotion
        {
            velocity = body.linearVelocity,
            position = body.transform.position,
            feet = body.GetComponent<BoxCollider2D>().bounds.min.y,
            grounded = iskight ? k.cState.onGround : h.cState.onGround,
            facingRight = iskight ? k.cState.facingRight : h.cState.facingRight,
            doubleJumped = iskight ? k.doubleJumped : h.doubleJumped,
            airDashed = iskight ? k.airDashed : h.airDashed,
            lookingUp = iskight ? k.cState.lookingUp : h.cState.lookingUp,
            lookingDown = iskight ? k.cState.lookingDown : h.cState.lookingDown,
            protection = iskight
                ? (k.cState.invulnerable ? knightProtectionUntil - Time.time : 0)
                : (h.cState.invulnerable ? h.invulnerableDuration : 0)
        };

        if (iskight)
        {
            if (k.cState.wallSliding) k.CancelWallsliding();
            if (h.cState.swimming)
            {
                k.gameObject.LocateMyFSM("Surface Water")?.SendEvent("LEAVING SCENE");
                k.RegainControl();
                k.StartAnimationControl();
            }
        }
        else
        {
            if (h.cState.wallSliding) h.CancelWallsliding();
            if (h.cState.isSprinting) h.sprintFSM.SendEvent("CANCEL SPRINT");
            if (h.cState.umbrellaFloating) h.umbrellaFSM.SendEvent("LAND");
        }
        return motion;
    }

    private void EndKnightHit(KnightHero k)
    {
        if (k.cState.recoilFrozen || k.cState.recoiling)
        {
            k.cState.recoilFrozen = false;
            k.CancelDamageRecoil();
            k.playerData.disablePause = false;
            if (k.hero_state == ActorStates.no_input && !k.controlReqlinquished)
                k.SetState(ActorStates.idle);
        }
        if (knightProtectionUntil > 0 && k.cState.invulnerable)
        {
            k.cState.invulnerable = false;
            k.invPulse?.StopInvulnerablePulse();
        }
        knightProtectionUntil = 0;
    }

    private void ApplyMotion(HeroController h, SwitchMotion motion)
    {
        var k = KnightController;
        var body = iskight ? k.rb2d : h.rb2d;
        var position = motion.position;
        if (motion.grounded)
        {
            var box = body.GetComponent<BoxCollider2D>();
            position.y = motion.feet + (box.size.y * 0.5f - box.offset.y) * body.transform.lossyScale.y;
        }
        body.transform.position = position;
        body.position = position;
        var grounded = motion.grounded && (iskight ? k.CheckTouchingGround() : h.CheckTouchingGround(true));
        var state = grounded ? ActorStates.grounded : ActorStates.airborne;

        if (iskight)
        {
            // A scene that ended on Hornet could not release the disabled Knight.
            // Only resume for a player switch from a controllable, dry Hornet.
            if (k.controlReqlinquished && !h.cState.swimming && h.acceptingInput && !h.controlReqlinquished)
            {
                k.RegainControl();
                k.StartAnimationControl();
            }
            var cs = k.cState;
            cs.onGround = grounded;
            cs.lookingUp = motion.lookingUp;
            cs.lookingDown = motion.lookingDown;
            k.CancelJump();
            k.CancelDoubleJump();
            cs.wallJumping = false;
            cs.falling = !grounded && motion.velocity.y < 0;
            k.jumpQueuing = k.doubleJumpQueuing = k.dashQueuing = k.attackQueuing = false;
            k.jumped_steps = k.ledgeBufferSteps = 0;
            k.doubleJumped = !grounded && motion.doubleJumped;
            k.airDashed = !grounded && motion.airDashed;
            if (h.cState.swimming)
            {
                k.gameObject.LocateMyFSM("Surface Water")?.SendEvent("SURFACE ENTER");
            }
            else
            {
                k.AffectedByGravity(true);
                k.SetState(state);
            }
            if (motion.protection > k.DAMAGE_FREEZE_DOWN)
                k.StartCoroutine(k.Invulnerable(motion.protection - k.DAMAGE_FREEZE_DOWN));
        }
        else
        {
            var cs = h.cState;
            cs.onGround = grounded;
            cs.lookingUp = motion.lookingUp;
            cs.lookingDown = motion.lookingDown;
            h.CancelJump();
            h.CancelDoubleJump();
            cs.wallJumping = cs.floating = cs.umbrellaFloating = false;
            cs.falling = !grounded && motion.velocity.y < 0;
            h.jumpQueuing = h.doubleJumpQueuing = h.dashQueuing = h.attackQueuing = false;
            h.jumped_steps = h.ledgeBufferSteps = 0;
            h.doubleJumped = !grounded && motion.doubleJumped;
            h.airDashed = !grounded && motion.airDashed;
            if (!cs.swimming)
            {
                h.AffectedByGravity(true);
                h.SetState(state);
            }
            else
            {
                var water = h.WaterCtrl;
                if (water && !water.isEnterTumbling && water.swimBeginRoutine != null)
                {
                    water.StopCoroutine(water.swimBeginRoutine);
                    water.swimBeginRoutine = null;
                    water.canAnimate = true;
                    water.canJump = true;
                }
            }
            if (motion.protection > h.DAMAGE_FREEZE_DOWN && !cs.invulnerable)
                h.StartInvulnerable(motion.protection - h.DAMAGE_FREEZE_DOWN);
        }
        body.linearVelocity = motion.velocity;
    }
}
