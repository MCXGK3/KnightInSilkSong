using KIS;

internal sealed class KnightScriptedPose : MonoBehaviour
{
    private tk2dSpriteAnimator hornet;
    private tk2dSpriteAnimator knight;

    private void OnEnable()
    {
        knight = GetComponent<tk2dSpriteAnimator>();
        hornet = HeroController.instance.GetComponent<tk2dSpriteAnimator>();
        hornet.AnimationChanged += Mirror;
    }

    private void OnDisable()
    {
        if (hornet) hornet.AnimationChanged -= Mirror;
    }

    private static string Pose(string clip) => clip switch
    {
        "Collect Stand 1" or "Collect Normal 1 Q" => "Collect Normal 1",
        "Collect Stand 2" => "Collect Normal 2",
        "Collect Stand 3" or "Collect Normal 3 Q" => "Collect Normal 3",
        "Collect Memory Orb" or "Collect Silk Heart" => "Collect Magical 1",
        "Bellway Call" => "Challenge Start",
        "Fast Travel Leap" => "Airborne",
        "Weaver Pray Prepare" or "Weaver Pray Prepare Front" => "Focus",
        "Weaver Pray" or "Bind Silk" or "Bind Silk FirstWeaver" or "Bind Silk Quick" or "Bind Silk Loop" => "Focus Get",
        "Weaver Pray End" => "Focus End",
        "Enter" or "Exit" or "Exit Door To Idle" or "Collect Heart Piece" or "Collect Heart Piece End"
            or "Collect Normal 1" or "Collect Normal 2" or "Collect Normal 3" => clip,
        _ => null
    };

    private void Mirror(tk2dSpriteAnimator animator, tk2dSpriteAnimationClip previous, tk2dSpriteAnimationClip next)
    {
        if (KnightInSilksong.IsKnight && Pose(next?.name) is string pose)
            knight.Play(pose);
    }

    // Completion callbacks compare the original clip name. Keep those events
    // on Hornet when an action targets the Knight with a Hornet-only clip.
    internal static void Resolve(ref tk2dSpriteAnimator target, string name)
    {
        if (!KnightInSilksong.IsKnight || !target || Pose(name) == null) return;
        var poses = target.GetComponent<KnightScriptedPose>();
        if (poses && poses.hornet && target.Library.GetClipByName(name) == null
            && poses.hornet.Library.GetClipByName(name) != null)
            target = poses.hornet;
    }
}
