using Godot;

// The 3D close-up a view shows on its stage: where its camera looks, how it flies between spots and the shake
// that tells the player a move was wrong.
public sealed class CloseUpStage(Camera3D camera, SubViewport viewport, Control stage, float shakeDistance)
{
    public readonly record struct Pose(Vector3 Eye, Vector3 Target);

    private Pose _aim;
    private Tween? _shakeTween;
    private Vector2 _shakeRest;

    public Pose Current { get; private set; }

    public void Look(Pose pose)
    {
        _aim = pose;
        Place(pose);
    }

    public void Hold()
    {
        _aim = Current;
    }

    // Each flight starts where the previous one in the same tween ends.
    public void FlyTo(Tween tween, Pose to, float duration)
    {
        Pose from = _aim;
        _aim = to;
        tween.TweenMethod(Callable.From<float>(t => Place(new Pose(from.Eye.Lerp(to.Eye, t), from.Target.Lerp(to.Target, t)))),
            0f, 1f, duration).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.InOut);
    }

    public void Shake()
    {
        if (_shakeTween == null)
        {
            _shakeRest = stage.Position;
        }

        _shakeTween?.Kill();
        stage.Position = _shakeRest;
        _shakeTween = stage.CreateTween();
        foreach (float offset in new[] { shakeDistance, -shakeDistance, shakeDistance * 0.5f, 0f })
        {
            _shakeTween.TweenProperty(stage, "position:x", _shakeRest.X + offset, 0.05f);
        }

        _shakeTween.Finished += () => _shakeTween = null;
    }

    public void SetOpen(bool open)
    {
        // The view stays in the scene all night but is open only a few times: render the close-up only while open.
        viewport.RenderTargetUpdateMode = open ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
    }

    private void Place(Pose pose)
    {
        Current = pose;
        camera.Position = pose.Eye;
        camera.LookAt(pose.Target);
    }
}
