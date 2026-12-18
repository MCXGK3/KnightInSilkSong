internal class KeepHornet : MonoBehaviour
{
    internal GameObject Hornet => HeroController.instance.gameObject;
    private Vector3 offset;
    private Vector2 boxSize;
    private Vector2 boxOffset;
    private Rigidbody2D hornet_rb;
    private Vector2 scale;
    internal static bool test = false;

    private void Awake()
    {
        hornet_rb = Hornet.GetComponent<Rigidbody2D>();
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
        scale = new(Math.Abs(Hornet.transform.GetScaleX()), Math.Abs(Hornet.transform.GetScaleY()));
        box.size = base.GetComponent<BoxCollider2D>().size;
        box.offset = base.GetComponent<BoxCollider2D>().offset;
        Hornet.transform.SetScale2D(base.transform.localScale);
        Hornet.GetComponent<HeroWaterController>().enabled = false;
        List<string> slashes = ["Slash", "AltSlash", "DownSlash", "UpSlash", "WallSlash"];
        foreach (var slash in slashes)
        {
            base.gameObject.FindGameObjectInChildren("Attacks").FindGameObjectInChildren(slash).FindGameObjectInChildren("Clash Tink").tag = "Nail Attack";
        }

    }
    private void Update()
    {
        Hornet.transform.position = base.transform.position;
        LookingStateSync();
    }

    private void LookingStateSync()
    {
        var khc = Knight.HeroController.instance.cState;
        var hhc = HeroController.instance.cState;
        hhc.lookingUp = khc.lookingUp;
        hhc.lookingUpAnim = khc.lookingUpAnim;
        hhc.lookingDown = khc.lookingDown;
        hhc.lookingDownAnim = khc.lookingDownAnim;
    }

    private void FixedUpdate()
    {
        if (Mathf.Abs(hornet_rb.linearVelocityY) > 1)
        {
            hornet_rb.linearVelocityY = 0;
        }
        if (Mathf.Abs(hornet_rb.linearVelocityX) > 1)
        {
            hornet_rb.linearVelocityX = 0;
        }
    }
    private void OnDisable()
    {
        var hornet = HeroController.UnsafeInstance;
        if (hornet == null) return;

        var box = hornet.GetComponent<BoxCollider2D>();
        box.offset = offset;
        box.size = boxSize;
        hornet.GetComponent<HeroWaterController>().enabled = true;

        var knight = Knight.HeroController.SilentInstance;
        bool facingRight = knight != null ? knight.cState.facingRight : hornet.transform.GetScaleX() < 0f;
        hornet.transform.SetScale2D(new((facingRight ? -1f : 1f) * scale.x, scale.y));
        hornet.cState.facingRight = facingRight;
        if (hornet.animCtrl != null)
        {
            hornet.animCtrl.wasFacingRight = facingRight;
            hornet.animCtrl.wasFacingRightWhenStopped = facingRight;
        }
    }
}