internal class KeepHornet : MonoBehaviour
{
    internal GameObject Hornet => HeroController.instance.gameObject;
    private Vector3 offset;
    private Vector2 boxSize;
    private Vector2 boxOffset;
    private Rigidbody2D hornet_rb;
    private SlideSurface slide;
    private BoxCollider2D slideCollider;
    private Knight.HeroController knight;
    private float slideSpeed, slideDecay;
    internal static KeepHornet Launched { get; private set; }
    internal static bool test = false;

    private void Awake()
    {
        hornet_rb = Hornet.GetComponent<Rigidbody2D>();
        knight = GetComponent<Knight.HeroController>();
    }
    private void Start()
    {
        base.transform.position = Hornet.transform.position;
    }
    private void OnEnable()
    {
        knight.OnHazardRespawn += NotifyHazardRespawn;
        base.transform.position = Hornet.transform.position;
        var box = Hornet.GetComponent<BoxCollider2D>();
        offset = box.offset;
        boxSize = box.size;
        box.size = base.GetComponent<BoxCollider2D>().size;
        box.offset = base.GetComponent<BoxCollider2D>().offset;
        KISHelper.ApplyKnightScale(GetComponent<Knight.HeroController>());
        Hornet.GetComponent<HeroWaterController>().enabled = false;
        List<string> slashes = ["Slash", "AltSlash", "DownSlash", "UpSlash", "WallSlash"];
        foreach (var slash in slashes)
        {
            base.gameObject.FindGameObjectInChildren("Attacks").FindGameObjectInChildren(slash).FindGameObjectInChildren("Clash Tink").tag = "Nail Attack";
        }

    }
    private void Update()
    {
        if (slide)
        {
            FollowSlide();
            return;
        }
        Hornet.transform.position = base.transform.position;
        LookingStateSync();
    }

    internal void BeginSlide(SlideSurface surface)
    {
        if (slide == surface) return;
        slide = surface;
        Launched = null;
        var box = GetComponent<BoxCollider2D>();
        if (box.enabled)
        {
            slideCollider = box;
            box.enabled = false;
        }
        FollowSlide();
        // Hold the low landing pose until native animation control resumes.
        var animator = GetComponent<tk2dSpriteAnimator>();
        animator.Play("Dash Down Land");
        animator.Stop();
    }

    private void FollowSlide()
    {
        transform.position = Hornet.transform.position;
        bool right = HeroController.instance.cState.facingRight;
        if (knight.cState.facingRight == right) return;
        if (right) knight.FaceRight();
        else knight.FaceLeft();
    }

    internal void EndSlide(SlideSurface surface)
    {
        if (slide != surface) return;
        FollowSlide();
        RestoreSlideCollider();
        knight.rb2d.linearVelocity = hornet_rb.linearVelocity;
    }

    private void RestoreSlideCollider()
    {
        if (slideCollider) slideCollider.enabled = true;
        slideCollider = null;
        slide = null;
    }

    internal void LaunchFromSlide(HeroController.DecayingVelocity boost)
    {
        Launched = this;
        slideSpeed = boost.Velocity.x;
        slideDecay = boost.Decay;
    }

    internal void ApplySlideSpeed(Knight.HeroController hero)
    {
        if (knight == hero) knight.rb2d.linearVelocityX += slideSpeed;
    }

    private void LookingStateSync()
    {
        var khc = Knight.HeroController.instance.cState;
        var hhc = HeroController.instance.cState;
        hhc.lookingUp = khc.lookingUp;
        hhc.lookingUpAnim = khc.lookingUpAnim;
        hhc.lookingDown = khc.lookingDown;
        hhc.lookingDownAnim = khc.lookingDownAnim;
        hhc.onGround = khc.onGround;
    }

    private void FixedUpdate()
    {
        if (slide) return;
        if (Launched == this)
        {
            slideSpeed -= slideSpeed * slideDecay * Time.fixedDeltaTime;
            if (knight.cState.onGround || knight.controlReqlinquished || Mathf.Abs(slideSpeed) < 0.1f)
                Launched = null;
        }
        if (Mathf.Abs(hornet_rb.linearVelocityY) > 1)
        {
            hornet_rb.linearVelocityY = 0;
        }
        if (Mathf.Abs(hornet_rb.linearVelocityX) > 1)
        {
            hornet_rb.linearVelocityX = 0;
        }
    }
    // Hornet's ProxyFSM normally forwards this to hazards waiting to re-arm.
    // It is disabled while the Knight is active, and HK's proxy has no such event.
    private static void NotifyHazardRespawn() => EventRegister.SendEvent("HAZARD RESPAWNED");

    private void OnDisable()
    {
        if (knight) knight.OnHazardRespawn -= NotifyHazardRespawn;
        RestoreSlideCollider();
        if (Launched == this) Launched = null;
        var hornet = HeroController.UnsafeInstance;
        if (hornet == null) return;

        var box = hornet.GetComponent<BoxCollider2D>();
        box.offset = offset;
        box.size = boxSize;
        hornet.GetComponent<HeroWaterController>().enabled = true;

        bool facingRight = knight != null ? knight.cState.facingRight : hornet.cState.facingRight;
        // The platform may have changed since OnEnable. Restore Hornet's native world size.
        KISHelper.SetWorldScale(hornet.transform, new(facingRight ? -1f : 1f, 1f));
        hornet.cState.facingRight = facingRight;
        if (hornet.animCtrl != null)
        {
            hornet.animCtrl.wasFacingRight = facingRight;
            hornet.animCtrl.wasFacingRightWhenStopped = facingRight;
        }
    }
}
