using GlobalEnums;
using KIS;

internal sealed class KnightEnvironmentController : MonoBehaviour
{
    private Knight.HeroController knight;
    private bool wasGrounded;
    private bool wasWallSliding;

    private void OnEnable()
    {
        knight = GetComponent<Knight.HeroController>();
        wasGrounded = knight.cState?.onGround ?? false;
        wasWallSliding = knight.cState?.wallSliding ?? false;
    }

    private void LateUpdate()
    {
        if (!KnightInSilksong.IsKnight || !knight.isActiveAndEnabled) return;
        var hornet = HeroController.instance;
        var gm = GameManager.instance;
        if (!hornet || hornet.enabled || !gm || gm.isPaused || !gm.IsGameplayScene()) return;

        var state = knight.cState;
        bool landed = state.onGround && !wasGrounded;
        bool grabbedWall = state.wallSliding && !wasWallSliding;
        wasGrounded = state.onGround;
        wasWallSliding = state.wallSliding;
        if (state.dead || hornet.cState.dead || state.transitioning || gm.IsInSceneTransition) return;

        if (hornet.saltAddOnEntryCooldownLeft > 0f)
            hornet.saltAddOnEntryCooldownLeft -= Time.deltaTime;

        if (state.hazardDeath || state.hazardRespawning || hornet.cState.hazardDeath || hornet.cState.hazardRespawning) return;
        if (landed || grabbedWall) hornet.ClearSaltHit();

        // SaltWater and DeepSaltRegion already track Hornet's collider. Some salt
        // regions apply on land, so the surface-water FSM must not gate this tick.
        bool canAccumulate = !state.focusing && !hornet.cState.isBinding;
        hornet.TickSaltEffect(canAccumulate);

        // TakeSaltDamage runs the game's protections and starts Die(Salt) itself.
        // Mirror a confirmed death without starting a second PlayerDead coroutine.
        if (hornet.cState.dead)
        {
            MirrorSaltDeath();
            return;
        }

        // Keep Hornet's frost meter and damage timer across switches, including thawing.
        hornet.TickFrostEffect(canAccumulate);
    }

    internal static bool ApplyDamage(int amount, bool preventDeath = false, bool playHitSound = true)
    {
        var hc = Knight.HeroController.SilentInstance;
        if (!hc || !hc.isActiveAndEnabled || hc.playerData == null) return false;
        if (hc.cState.dead || hc.cState.hazardDeath || hc.cState.transitioning) return false;

        if (preventDeath)
        {
            // TakeHealth consumes Lifeblood first and adjusts full health for a shell binding.
            var pd = hc.playerData;
            int health = pd.health == pd.maxHealth ? pd.CurrentMaxHealth : pd.health;
            amount = Mathf.Min(amount, health + pd.healthBlue - 1);
        }
        if (amount <= 0) return true;

        if (!hc.takeNoDamage && !hc.playerData.invinciTest)
        {
            if (playHitSound) hc.audioCtrl?.PlaySound(HeroSounds.TAKE_HIT);
            hc.TakeHealth(amount);
            if (hc.playerData.health <= 0)
            {
                hc.StartCoroutine(hc.Die());
            }
        }

        return true;
    }

    private void MirrorSaltDeath()
    {
        knight.TakeHealth(knight.playerData.health + knight.playerData.healthBlue);
        knight.IgnoreInput();
        knight.cState.dead = true;
        Knight.HeroBox.inactive = true;
        knight.rb2d.linearVelocity = Vector2.zero;
        knight.rb2d.bodyType = RigidbodyType2D.Kinematic;
        knight.renderer.enabled = false;
        gameObject.layer = 2;
    }
}
