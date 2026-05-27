namespace Platformer2D.Animation;

public class AnimationFrame
{
    public int   SpriteIndex { get; set; }
    public float Duration    { get; set; }   // seconds per frame
}

public class AnimationClip
{
    public string                Name   { get; set; } = "";
    public List<AnimationFrame>  Frames { get; set; } = new();
    public bool                  Loop   { get; set; } = true;
}

/// <summary>
/// Lightweight frame-based animation controller.
/// Decoupled from rendering — it just tracks the current sprite index.
/// </summary>
public class AnimationController
{
    private readonly Dictionary<string, AnimationClip> _clips = new();

    private AnimationClip? _current;
    private int            _frameIndex;
    private float          _timer;

    public string   CurrentClip  => _current?.Name ?? "";
    public int      SpriteIndex  => _current?.Frames[_frameIndex].SpriteIndex ?? 0;
    public bool     IsPlaying    => _current != null;

    public void AddClip(AnimationClip clip) =>
        _clips[clip.Name] = clip;

    /// <summary>Switch to a clip. Ignored if already playing.</summary>
    public void Play(string clipName)
    {
        if (_current?.Name == clipName) return;

        if (!_clips.TryGetValue(clipName, out var clip))
            throw new KeyNotFoundException($"Animation clip '{clipName}' not found.");

        _current    = clip;
        _frameIndex = 0;
        _timer      = 0;
    }

    /// <summary>Advance animation. Call once per game tick with real delta time.</summary>
    public void Update(float deltaTime)
    {
        if (_current == null) return;

        _timer += deltaTime;

        float frameDuration = _current.Frames[_frameIndex].Duration;
        if (_timer >= frameDuration)
        {
            _timer -= frameDuration;
            _frameIndex++;

            if (_frameIndex >= _current.Frames.Count)
            {
                if (_current.Loop)
                    _frameIndex = 0;
                else
                {
                    _frameIndex = _current.Frames.Count - 1;
                    _current    = null;   // finished one-shot
                }
            }
        }
    }
}
