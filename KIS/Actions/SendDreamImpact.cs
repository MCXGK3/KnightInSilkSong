using HutongGames.PlayMaker;
using KIS.Utils;

public class SendDreamImpact : FsmStateAction
{
    public FsmOwnerDefault target = new()
    {
        ownerOption = OwnerDefaultOption.SpecifyGameObject
    };
    public DreamHelper dreamHelper = Knight.HeroController.instance.GetComponent<DreamHelper>();
    public override void Reset()
    {
        base.Reset();
        target = new FsmOwnerDefault();
    }
    public override void OnEnter()
    {
        base.OnEnter();

        target.ownerOption = OwnerDefaultOption.SpecifyGameObject;
        target.gameObject = fsm.GetVariable<FsmGameObject>("Collider");
        GameObject safe = target.GetSafe(this);
        ("ONENTER " + safe).LogInfo();
        if (safe != null)
        {
            var hm = safe.GetComponent<HealthManager>();
            if (hm != null)
            {
                safe.LogInfo();
                if (!dreamHelper.Exist(hm))
                {
                    DoDreamImpact(safe);
                    dreamHelper.Add(hm);
                }
            }
        }
        Finish();

    }
    public void DoDreamImpact(GameObject safe)
    {
        var clip = PreProcess.Instance.dreamImpactClip;
        if (clip)
            Knight.HeroController.instance.GetComponent<AudioSource>().PlayOneShot(clip);

        int amount = Knight.PlayerData.instance.equippedCharm_30 ? 66 : 33;
        Knight.HeroController.instance.AddMPCharge(amount);
        Recoil recoil = safe.GetComponent<Recoil>();
        if (recoil != null)
        {
            bool flag = Knight.HeroController.instance.cState.facingRight;
            recoil.RecoilByDirection((!flag) ? 2 : 0, 2f);
        }
        SpriteFlash spriteFlash = safe.GetComponent<SpriteFlash>();
        if (spriteFlash != null)
        {
            spriteFlash.flashDreamImpact();
        }
        dreamHelper.Read(safe.GetComponent<NeedolinTextOwner>());
    }
}
