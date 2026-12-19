using HutongGames.PlayMaker.Actions;
using KIS.Utils;

namespace KIS;

public partial class KnightInSilksong
{
    private SwitchEffect silkEffect, shadowEffect, playingEffect;

    private void PlaySwitchEffect(bool toKnight)
    {
        StopSwitchEffect();
        try
        {
            var hornet = HeroController.instance.transform;
            ref var effect = ref (toKnight ? ref shadowEffect : ref silkEffect);
            if (!effect?.Animator)
            {
                var bind = hornet.Find("Bind Effects");
                var source = toKnight
                    ? knight.transform.Find("Effects/Shadow Recharge")
                    : bind.Find("Bind Silk");
                effect = new SwitchEffect(source, hornet, bind.Find("Charge Audio").GetComponent<AudioSource>(), toKnight);
            }
            playingEffect = effect;
            effect.Play();
        }
        catch (Exception ex)
        {
            StopSwitchEffect();
            logger.LogWarning($"Could not play character switch effect: {ex}");
        }
    }

    private void StopSwitchEffect()
    {
        if (playingEffect?.Animator) playingEffect.Stop();
        playingEffect = null;
    }

    private void FollowSwitchTarget()
    {
        if (playingEffect == null) return;
        var animator = playingEffect.Animator;
        Component target = iskight ? Knight.HeroController.SilentInstance : HeroController.UnsafeInstance;
        if (!animator || !animator.isActiveAndEnabled || !target)
        {
            StopSwitchEffect();
            return;
        }
        animator.transform.position = target.transform.position + playingEffect.Offset;
    }

    private sealed class SwitchEffect
    {
        public readonly tk2dSpriteAnimator Animator;
        public readonly Vector3 Offset;
        private readonly AudioSource audio;
        private readonly AudioClip burst;
        private readonly tk2dSpriteAnimationClip outer, closing;
        public bool Finished { get; private set; }

        public SwitchEffect(Transform source, Transform hornet, AudioSource charge, bool shadow)
        {
            // Hornet's GameObject stays active when the Knight takes control.
            var copy = Instantiate(source.gameObject, hornet, false);
            copy.SetActive(false);
            copy.name = "KIS Switch " + source.name;
            Offset = source.localPosition;
            Animator = copy.GetComponent<tk2dSpriteAnimator>();
            // Inclusive, zero-based frames. Shadow 18–20 expand again after the collapse.
            var original = Animator.DefaultClip;
            tk2dSpriteAnimationClip Slice(int first, int last, tk2dSpriteAnimationClip.WrapMode mode)
            {
                var frames = new tk2dSpriteAnimationFrame[last - first + 1];
                Array.Copy(original.frames, first, frames, 0, frames.Length);
                return new tk2dSpriteAnimationClip
                {
                    name = original.name + " " + mode,
                    fps = mode == tk2dSpriteAnimationClip.WrapMode.Once ? frames.Length / ClosingDuration : original.fps,
                    frames = frames,
                    wrapMode = mode
                };
            }
            outer = shadow ? Slice(5, 11, tk2dSpriteAnimationClip.WrapMode.PingPong)
                           : Slice(0, 26, tk2dSpriteAnimationClip.WrapMode.Loop);
            closing = Slice(shadow ? 11 : 29, shadow ? 17 : 33, tk2dSpriteAnimationClip.WrapMode.Once);
            Animator.AnimationCompleted += (_, clip) => Finished = clip == closing;
            audio = copy.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.outputAudioMixerGroup = charge.outputAudioMixerGroup;
            if (shadow)
            {
                // The original recharge FSM also waits for cooldown and deactivates its owner.
                var fsm = copy.GetComponent<PlayMakerFSM>();
                fsm.enabled = false;
                fsm.Fsm.InitData();
                AudioClip Sound(string state) =>
                    fsm.GetActions<AudioPlay>(state).FirstOrDefault()?.oneShotClip.Value as AudioClip;
                audio.clip = Sound("Play anim");
                burst = Sound("Burst");
                Destroy(fsm);
            }
            else
            {
                audio.clip = charge.clip;
                audio.loop = charge.loop;
            }
        }

        public void Play()
        {
            Finished = false;
            Animator.gameObject.SetActive(true);
            Animator.GetComponent<MeshRenderer>().enabled = true;
            Animator.Play(outer);
            if (audio.clip) audio.Play();
        }

        public void Close() => Animator.Play(closing);

        public void Stop()
        {
            Animator.Stop();
            Animator.GetComponent<MeshRenderer>().enabled = false;
            audio.Stop();
        }

        public void PlayBurst()
        {
            if (burst) audio.PlayOneShot(burst);
        }
    }
}
