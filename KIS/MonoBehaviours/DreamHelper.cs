public class DreamHelper : MonoBehaviour
{
    private NeedolinTextOwner reader;
    private float removeAt;

    internal void Read(NeedolinTextOwner owner)
    {
        if (!owner || !owner.isActiveAndEnabled || owner.IsUsingTrigger()) return;
        if (reader != owner)
        {
            // Never take ownership of text already displayed by the Needolin.
            if (owner.addedText != null) return;
            ClearReading();
            owner.AddNeedolinText();
            reader = owner;
        }
        removeAt = Time.time + 5f;
    }

    private void ClearReading()
    {
        if (reader && reader.addedText != null && !reader.isPlaying)
            reader.RemoveNeedolinText();
        reader = null;
    }

    private void OnDisable() => ClearReading();

    public class DreamInfo
    {
        public HealthManager hm;
        public float cd;
    }
    public List<DreamInfo> dream_cds = new();
    public const float general_cd = 0.2f;
    public bool Exist(HealthManager hm)
    {
        if (hm == null) return true;
        foreach (var di in dream_cds)
        {
            if (di.hm == hm) return true;
        }
        return false;
    }
    public void Add(HealthManager hm)
    {
        if (hm == null) return;
        dream_cds.Add(new DreamInfo() { hm = hm, cd = general_cd });
    }
    public void Update()
    {
        if (reader && (Time.time >= removeAt || !reader.isActiveAndEnabled))
            ClearReading();
        for (int t = dream_cds.Count - 1; t >= 0; t--)
        {
            if (dream_cds[t].hm == null)
            {
                dream_cds.RemoveAt(t);
                continue;
            }
            dream_cds[t].cd -= Time.deltaTime;
            if (dream_cds[t].cd < 0)
            {
                dream_cds.RemoveAt(t);
            }

        }
    }
}

// NPCs often have only a terrain collider, which never raises the enemy
// trigger on the Dream Nail. Query the swing itself without changing layers.
internal sealed class DreamTextHitbox : MonoBehaviour
{
    private readonly List<Collider2D> hits = new();
    private Collider2D blade;
    private DreamHelper helper;

    private void Awake()
    {
        blade = GetComponent<Collider2D>();
        helper = GetComponentInParent<DreamHelper>();
    }

    private void OnEnable()
    {
        if (!blade || !helper) return;
        blade.Overlap(new ContactFilter2D { useTriggers = true }, hits);
        foreach (var hit in hits)
        {
            var owner = hit.GetComponentInParent<NeedolinTextOwner>();
            if (!owner || owner.IsUsingTrigger() || owner.GetComponentInParent<HealthManager>()) continue;
            helper.Read(owner);
            break;
        }
        hits.Clear();
    }
}
