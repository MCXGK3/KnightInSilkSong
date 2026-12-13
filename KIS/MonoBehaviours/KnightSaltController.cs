using KIS;

internal sealed class KnightSaltController : MonoBehaviour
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
        hornet.TickSaltEffect(!state.focusing && !hornet.cState.isBinding);

        // TakeSaltDamage runs the game's protections and starts Die(Salt) itself.
        // Mirror a confirmed death without starting a second PlayerDead coroutine.
        if (hornet.cState.dead) MirrorSaltDeath();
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
