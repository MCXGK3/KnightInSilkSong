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
    private NPCControlBase approaching;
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
        if (IsApproaching)
        {
            FollowDialogueMove();
            return;
        }
        Hornet.transform.position = base.transform.position;
        LookingStateSync();
    }

    // NPCControlBase moves Hornet and snaps her to the requested distance.
    // During that walk only, let the native coroutine own horizontal motion.
    private bool IsApproaching => approaching && approaching.isActiveAndEnabled
        && approaching.isWaitingToBegin && approaching.moveHeroRoutine != null;

    internal void BeginApproach(NPCControlBase npc) => approaching = npc;

    internal void EndApproach(NPCControlBase npc)
    {
        if (approaching != npc) return;
        FollowDialogueMove();
        approaching = null;
        FaceDialogueTarget(npc);
    }

    private void FollowDialogueMove()
    {
        var position = transform.position;
        position.x = Hornet.transform.position.x;
        transform.position = position;
        float speed = hornet_rb.linearVelocityX;
        if (Mathf.Abs(speed) < 0.01f) return;
        FaceDirection(speed > 0);
        var animator = knight.GetComponent<tk2dSpriteAnimator>();
        if (!animator.IsPlaying("Walk")) animator.Play("Walk");
    }

    internal void FaceDialogueTarget(NPCControlBase npc)
    {
        float delta = npc.transform.position.x + npc.centreOffset - transform.position.x;
        if (Mathf.Abs(delta) > 0.01f) FaceDirection(delta > 0);
    }

    private void FaceDirection(bool right)
    {
        if (knight.cState.facingRight == right) return;
        if (right) knight.FaceRight();
        else knight.FaceLeft();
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
        if (!IsApproaching && Mathf.Abs(hornet_rb.linearVelocityX) > 1)
        {
            hornet_rb.linearVelocityX = 0;
        }
    }
    private void OnDisable()
    {
        approaching = null;
        RestoreSlideCollider();
        if (Launched == this) Launched = null;
        var hornet = HeroController.UnsafeInstance;
        if (hornet == null) return;

        var box = hornet.GetComponent<BoxCollider2D>();
        box.offset = offset;
        box.size = boxSize;
        hornet.GetComponent<HeroWaterController>().enabled = true;

        var knight = Knight.HeroController.SilentInstance;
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
