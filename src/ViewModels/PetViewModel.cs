using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using DesktopPet.Models;
using DesktopPet.Services;

namespace DesktopPet.ViewModels;

public partial class PetViewModel : ObservableObject
{
    private readonly SpriteLibrary _library;
    private readonly SettingsService _settings;
    private readonly WanderService _wander;
    private readonly SoundService _sound;
    private static readonly ReactionDefinition[] PlayfulReactions =
    [
        new("sys.squash", "压扁拉伸", ReactionEffect.Squash, 0.62),
        new("sys.stretch", "拉伸", ReactionEffect.Stretch, 0.6),
        new("sys.jiggle", "弹性晃动", ReactionEffect.Jiggle, 0.66),
    ];

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly Random _random = new();

    private PetDefinition? _pet;
    private double _lastTick;
    private double _animTime;
    private double _frameClock;
    private int _frameIndex;
    private int _facing = 1;
    private int _lastReactionIndex = -1;
    private int _lastPlayfulIndex = -1;

    private ReactionDefinition? _reaction;
    private double _reactionElapsed;
    private double _switchElapsed = -1;
    private bool _resting;
    private bool _pointerOver;
    private double _lookValue;
    private double _blinkStart = -1;
    private double _nextBlink = 5.0;
    private bool _dragging;
    private double _dragElapsed;
    private double _dropElapsed = -1;
    private double _nextIdleReaction = 12.0;
    private double _rotateElapsed;
    private double _bubbleRemaining;
    private double _lookTilt;
    private double _nextEdgeAction = 8.0;

    private SpriteFrame? _activeFrame;
    private double _offsetX;
    private double _offsetY;
    private double _renderScaleX = 1.0;
    private double _scaleY = 1.0;
    private double _angle;
    private Matrix _transformMatrix = Matrix.Identity;

    [ObservableProperty]
    private ImageSource? _currentFrame;

    [ObservableProperty]
    private double _displayHeight = 200;

    [ObservableProperty]
    private string _bubbleText = "";

    [ObservableProperty]
    private bool _bubbleVisible;

    /// <summary>合并后的单一变换矩阵，每帧最多触发一次属性变更。</summary>
    public Matrix TransformMatrix
    {
        get => _transformMatrix;
        private set
        {
            if (!_transformMatrix.Equals(value))
            {
                _transformMatrix = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>按形象高度动态计算窗口边长，减少透明分层的无效合成面积；额外留白用于容纳粒子特效。</summary>
    public double WindowSize => DisplayHeight + 128.0;

    public string CurrentPetId => _pet?.Id ?? "";

    /// <summary>需要播放粒子特效时触发（只在开启粒子且桌宠可见时由窗口渲染）。</summary>
    public event Action<ParticleKind>? ParticleRequested;

    /// <summary>空闲自动互动的额外条件（例如窗口可见、设置窗未打开）。</summary>
    public Func<bool>? AutoInteractGuard { get; set; }

    /// <summary>桌宠窗口是否可见；隐藏时暂停渲染更新。</summary>
    public Func<bool>? VisibilityGuard { get; set; }

    /// <summary>自动轮播到下一个形象时调用。</summary>
    public Action? NextPetRequested { get; set; }

    /// <summary>光标相对桌宠窗口中心的偏移（DIP），用于轻量跟视倾斜。</summary>
    public Func<Point>? CursorRelativeProvider { get; set; }

    public PetViewModel(SpriteLibrary library, SettingsService settings, WanderService wander, SoundService sound)
    {
        _library = library;
        _settings = settings;
        _wander = wander;
        _sound = sound;
        _pet = ResolvePet(settings.Current.SelectedPetId);
        DisplayHeight = settings.Current.DisplayHeight;
        _nextBlink = 4.0 + _random.NextDouble() * 4.0;
        _nextIdleReaction = 12.0 + _random.NextDouble() * 14.0;

        _settings.Changed += OnSettingsChanged;
        CompositionTarget.Rendering += OnRendering;

        if (_pet != null)
        {
            SetFrame(_pet.IdleFrames[0]);
        }
    }

    partial void OnDisplayHeightChanged(double value)
    {
        OnPropertyChanged(nameof(WindowSize));
    }

    public void ShowBubble(string text, double seconds = 3.5)
    {
        if (!_settings.Current.BubbleEnabled || string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        BubbleText = text.Trim();
        BubbleVisible = true;
        _bubbleRemaining = Math.Max(0.8, seconds);
    }

    public void NotifyReminder(string message, ReminderStyle style, bool playSound, SoundSlot soundSlot = SoundSlot.Reminder)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            return;
        }

        if (VisibilityGuard?.Invoke() == false)
        {
            return;
        }

        ShowBubble(message, 6.0);
        if (_resting)
        {
            _resting = false;
            _reaction = null;
            _reactionElapsed = 0;
            _sound.Stop();
            _wander.ResumeAfterRest();
        }

        // 不同风格的提醒使用对应的程序动作与粒子
        var index = _random.Next(PlayfulReactions.Length);
        ParticleKind particle;
        switch (style)
        {
            case ReminderStyle.Water:
                index = 2; // 弹性晃动
                particle = ParticleKind.Droplet;
                break;
            case ReminderStyle.Stretch:
                index = 1; // 拉伸
                particle = ParticleKind.Note;
                break;
            case ReminderStyle.Cheer:
                index = 0; // 压扁拉伸
                particle = ParticleKind.Heart;
                break;
            default:
                particle = ParticleKind.Sparkle;
                break;
        }

        _lastPlayfulIndex = index;
        RequestParticles(particle);
        BeginReaction(PlayfulReactions[index]);
        if (playSound)
        {
            _sound.PlaySlot(soundSlot);
        }
    }

    public void SetPointerOver(bool over)
    {
        _pointerOver = over;
    }

    public void SetDragging(bool dragging)
    {
        if (_dragging == dragging)
        {
            return;
        }

        _dragging = dragging;
        _dragElapsed = 0;
        if (dragging)
        {
            CancelReaction();
            _nextIdleReaction = _animTime + 18.0 + _random.NextDouble() * 16.0;
        }
        else
        {
            _nextIdleReaction = _animTime + 20.0 + _random.NextDouble() * 20.0;
        }
    }

    /// <summary>松手落地时的形变反馈。</summary>
    public void TriggerImpact()
    {
        _dropElapsed = 0;
    }

    public void CancelReaction()
    {
        if (_reaction == null && !_resting)
        {
            return;
        }

        _reaction = null;
        _reactionElapsed = 0;
        _resting = false;
        _sound.Stop();
        _wander.ResumeAfterRest();
        if (_pet != null && _pet.LookFrames == null)
        {
            SetFrame(_pet.IdleFrames[_frameIndex]);
        }
    }

    public void StartRandomReaction()
    {
        var pet = _pet;
        if (pet == null)
        {
            return;
        }

        _nextIdleReaction = _animTime + 18.0 + _random.NextDouble() * 18.0;

        var bubbleLines = _settings.Current.BubbleLines;
        var bubbleChance = Math.Clamp(_settings.Current.BubbleChance, 0, 100) / 100.0;
        if (_settings.Current.BubbleEnabled && bubbleLines is { Count: > 0 } && _random.NextDouble() < bubbleChance)
        {
            ShowBubble(bubbleLines[_random.Next(bubbleLines.Count)], Math.Clamp(_settings.Current.BubbleSeconds, 1.0, 8.0));
        }

        if (_resting)
        {
            // 躺姿状态下单击：先站起来
            _resting = false;
            _reaction = null;
            _reactionElapsed = 0;
            _sound.Stop();
            _wander.ResumeAfterRest();
            RequestParticles(ParticleKind.Heart);
            if (pet.LookFrames is { Count: > 0 } lookFrames)
            {
                var li = Math.Clamp((int)Math.Round(_lookValue * (lookFrames.Count - 1)), 0, lookFrames.Count - 1);
                SetFrame(lookFrames[li]);
            }
            else
            {
                SetFrame(pet.IdleFrames[_frameIndex]);
            }

            return;
        }

        var reactions = EnabledReactions(pet);
        // 有一定概率只做拉伸 / 压扁 / 弹性晃动等身体互动，不换图片
        if (_random.NextDouble() < 0.4 || reactions.Count == 0)
        {
            var playfulIndex = _random.Next(PlayfulReactions.Length);
            if (PlayfulReactions.Length > 1 && playfulIndex == _lastPlayfulIndex)
            {
                playfulIndex = (playfulIndex + 1) % PlayfulReactions.Length;
            }

            _lastPlayfulIndex = playfulIndex;
            RequestParticles(ParticleKind.Heart);
            BeginReaction(PlayfulReactions[playfulIndex], clickFallback: true);
            return;
        }

        var picked = PickWeighted(reactions, _lastReactionIndex);
        if (picked == null)
        {
            return;
        }

        var pickedIndex = reactions.IndexOf(picked);
        _lastReactionIndex = pickedIndex;
        RequestParticles(ParticleKind.Sparkle);
        BeginReaction(picked, clickFallback: true);
    }

    /// <summary>当前形象未被停用的点击动作（停用的动作不参与随机与自动互动）。</summary>
    private List<ReactionDefinition> EnabledReactions(PetDefinition pet)
    {
        var disabled = _settings.Current.DisabledReactionIds;
        if (disabled.Count == 0)
        {
            return pet.Reactions.ToList();
        }

        return pet.Reactions.Where(r => !disabled.Contains(r.Id)).ToList();
    }

    /// <summary>按权重（较少 0.4 / 普通 1 / 常驻 2.2）从候选动作中挑选，尽量避开上一次播过的动作。</summary>
    private ReactionDefinition? PickWeighted(List<ReactionDefinition> candidates, int avoidIndex = -1)
    {
        if (candidates.Count == 0)
        {
            return null;
        }

        if (candidates.Count == 1)
        {
            return candidates[0];
        }

        var weights = candidates.Select(r => ReactionWeightOf(_settings.Current, r.Id)).ToList();
        var pick = WeightedIndex(weights, _random.NextDouble());
        if (pick == avoidIndex)
        {
            // 跳过刚播过的动作：在其余动作中按相对权重再选一次
            var altWeights = weights.ToList();
            altWeights[avoidIndex] = 0;
            pick = WeightedIndex(altWeights, _random.NextDouble());
        }

        return pick >= 0 ? candidates[pick] : candidates[_random.Next(candidates.Count)];
    }

    public static double ReactionWeightOf(AppSettings settings, string reactionId)
    {
        var weight = settings.ReactionWeights != null && settings.ReactionWeights.TryGetValue(reactionId, out var stored)
            ? stored
            : ReactionWeight.Normal;
        return weight switch
        {
            ReactionWeight.Low => 0.4,
            ReactionWeight.High => 2.2,
            _ => 1.0,
        };
    }

    /// <summary>按权重数组与 [0,1) 随机数取索引；所有权重均为 0 时返回 -1。</summary>
    public static int WeightedIndex(IReadOnlyList<double> weights, double roll)
    {
        double total = 0;
        for (var i = 0; i < weights.Count; i++)
        {
            total += Math.Max(0, weights[i]);
        }

        if (total <= 0)
        {
            return -1;
        }

        var target = Math.Clamp(roll, 0, 0.999999) * total;
        double acc = 0;
        for (var i = 0; i < weights.Count; i++)
        {
            acc += Math.Max(0, weights[i]);
            if (target < acc)
            {
                return i;
            }
        }

        for (var i = weights.Count - 1; i >= 0; i--)
        {
            if (weights[i] > 0)
            {
                return i;
            }
        }

        return -1;
    }


    private void RequestParticles(ParticleKind kind)
    {
        if (!_settings.Current.ParticlesEnabled)
        {
            return;
        }

        ParticleRequested?.Invoke(kind);
    }

    private void TryAutoReaction()
    {
        var pet = _pet;
        if (pet == null)
        {
            return;
        }

        var reactions = EnabledReactions(pet);
        if (reactions.Count == 0)
        {
            return;
        }

        // 空闲自动互动只挑选较短的动作，避免长时间打断
        var candidates = new List<ReactionDefinition>();
        foreach (var reaction in reactions)
        {
            if (reaction.Duration <= 4.0 && reaction.OverrideSequence == null)
            {
                candidates.Add(reaction);
            }
        }

        var picked = PickWeighted(candidates);
        if (picked != null)
        {
            BeginReaction(picked);
        }
    }

    private void BeginReaction(ReactionDefinition reaction, bool clickFallback = false)
    {
        var pet = _pet;
        if (pet == null)
        {
            return;
        }

        _reaction = reaction;
        _reactionElapsed = 0;
        _blinkStart = -1;
        _wander.PauseFor(_reaction.Duration + 0.1);

        _sound.Stop();
        if (!string.IsNullOrEmpty(_reaction.SoundUri) && _settings.Current.SoundEnabled)
        {
            _sound.Play(_reaction.SoundUri);
        }
        else if (clickFallback)
        {
            _sound.PlaySlot(SoundSlot.Click);
        }

        if (_reaction.OverrideFrames is { Count: > 0 } frames)
        {
            SetFrame(frames[0]);
        }
        else if (_reaction.OverrideSequence != null)
        {
            var first = _reaction.OverrideSequence.LoadFrame(0);
            if (first != null)
            {
                SetFrame(first);
            }
        }
        else if (pet.LookFrames == null)
        {
            SetFrame(pet.IdleFrames[_frameIndex]);
        }
    }

    public void Detach()
    {
        _sound.Stop();
        CompositionTarget.Rendering -= OnRendering;
        _settings.Changed -= OnSettingsChanged;
    }

    public bool HitTest(Point local, double windowWidth, double windowHeight)
    {
        var frame = _activeFrame;
        if (frame == null)
        {
            return false;
        }

        var scaleX = _renderScaleX;
        var scaleY = _scaleY;
        if (Math.Abs(scaleX) < 0.05 || Math.Abs(scaleY) < 0.05)
        {
            return false;
        }

        var cx = windowWidth * 0.5;
        var cy = windowHeight * 0.5;
        var px = local.X - cx - _offsetX;
        var py = local.Y - cy - _offsetY;

        var rad = -_angle * Math.PI / 180.0;
        var cos = Math.Cos(rad);
        var sin = Math.Sin(rad);
        var rx = px * cos - py * sin;
        var ry = px * sin + py * cos;

        rx /= scaleX;
        ry /= scaleY;

        var box = DisplayHeight;
        var fit = Math.Min(box / frame.Width, box / frame.Height);
        var drawW = frame.Width * fit;
        var drawH = frame.Height * fit;

        var fx = (rx + drawW * 0.5) / fit;
        var fy = (ry + drawH * 0.5) / fit;

        return frame.IsOpaqueAt((int)Math.Floor(fx), (int)Math.Floor(fy));
    }

    private PetDefinition? ResolvePet(string id)
    {
        var normalized = PetIdMigration.Normalize(id);
        return _library.Pets.FirstOrDefault(p => p.Id == normalized) ?? _library.Pets.FirstOrDefault();
    }

    private void OnSettingsChanged()
    {
        DisplayHeight = _settings.Current.DisplayHeight;
        if (!_settings.Current.SoundEnabled)
        {
            _sound.Stop();
        }

        var pet = ResolvePet(_settings.Current.SelectedPetId);
        if (!ReferenceEquals(pet, _pet))
        {
            _pet = pet;
            _reaction = null;
            _reactionElapsed = 0;
            _lastReactionIndex = -1;
            _frameIndex = 0;
            _frameClock = 0;
            _switchElapsed = 0;
            _resting = false;
            _blinkStart = -1;
            _lookValue = 0;
            _dragging = false;
            _dropElapsed = -1;
            _rotateElapsed = 0;
            _lookTilt = 0;
            _nextEdgeAction = _animTime + 8.0;
            _nextBlink = _animTime + 4.0 + _random.NextDouble() * 4.0;
            _nextIdleReaction = _animTime + 16.0 + _random.NextDouble() * 16.0;
            _sound.Stop();
            _wander.ResumeAfterRest();
            if (_pet != null)
            {
                SetFrame(_pet.IdleFrames[0]);
                _wander.PauseFor(0.6);
            }
            else
            {
                _activeFrame = null;
                CurrentFrame = null;
                _offsetX = 0;
                _offsetY = 0;
                _renderScaleX = 1;
                _scaleY = 1;
                _angle = 0;
                TransformMatrix = Matrix.Identity;
            }
        }
    }

    private void SetFrame(SpriteFrame frame)
    {
        _activeFrame = frame;
        CurrentFrame = frame.Image;
    }

    private void AdvanceIdleFrames(PetDefinition pet, double dt, double fps, double speed)
    {
        _frameClock += dt * fps * speed;
        var changed = false;
        while (_frameClock >= 1.0)
        {
            _frameClock -= 1.0;
            _frameIndex = (_frameIndex + 1) % pet.IdleFrames.Count;
            changed = true;
        }

        if (changed)
        {
            SetFrame(pet.IdleFrames[_frameIndex]);
        }
    }

    private void UpdateLookPetFrame(PetDefinition pet, double dt)
    {
        var targetLook = _pointerOver ? 1.0 : 0.0;
        var step = dt / 0.18;
        if (_lookValue < targetLook)
        {
            _lookValue = Math.Min(targetLook, _lookValue + step);
        }
        else if (_lookValue > targetLook)
        {
            _lookValue = Math.Max(targetLook, _lookValue - step);
        }

        var lookFrames = pet.LookFrames!;
        var blinkLow = pet.BlinkFramesLow;
        var blinkDuration = pet.BlinkFps > 0 && blinkLow is { Count: > 0 } ? blinkLow.Count / pet.BlinkFps : 0;
        if (blinkLow == null || blinkDuration <= 0)
        {
            _blinkStart = -1;
        }
        else
        {
            if (_blinkStart < 0 && _animTime >= _nextBlink)
            {
                _blinkStart = _animTime;
            }

            if (_blinkStart >= 0 && _animTime - _blinkStart >= blinkDuration)
            {
                _blinkStart = -1;
                _nextBlink = _animTime + 4.0 + _random.NextDouble() * 4.0;
            }
        }

        SpriteFrame? frame = null;
        if (_blinkStart >= 0 && blinkLow != null)
        {
            var bank = _lookValue > 0.5 ? (pet.BlinkFramesHigh ?? blinkLow) : blinkLow;
            if (bank.Count > 0)
            {
                var bi = Math.Clamp((int)((_animTime - _blinkStart) * pet.BlinkFps), 0, bank.Count - 1);
                frame = bank[bi];
            }
        }

        if (frame == null)
        {
            var li = Math.Clamp((int)Math.Round(_lookValue * (lookFrames.Count - 1)), 0, lookFrames.Count - 1);
            frame = lookFrames[li];
        }

        if (!ReferenceEquals(frame, _activeFrame))
        {
            SetFrame(frame);
        }
    }

    private void OnRendering(object? sender, EventArgs e)
    {
        if (VisibilityGuard?.Invoke() == false)
        {
            return;
        }

        var now = _clock.Elapsed.TotalSeconds;
        var dt = now - _lastTick;
        // 高刷新率屏幕无需每帧都刷新，约 100fps 以上合并更新，减少无效合成
        if (dt < 0.0095)
        {
            return;
        }

        _lastTick = now;
        if (dt <= 0)
        {
            return;
        }

        if (dt > 0.1)
        {
            dt = 0.1;
        }

        _animTime += dt;

        if (_bubbleRemaining > 0)
        {
            _bubbleRemaining -= dt;
            if (_bubbleRemaining <= 0)
            {
                _bubbleRemaining = 0;
                BubbleVisible = false;
            }
        }

        var pet = _pet;
        if (pet == null)
        {
            return;
        }

        if (!_dragging && !_pointerOver && _reaction == null && !_resting
            && !_wander.IsMovingNow && _settings.Current.AutoInteractEnabled
            && _animTime >= _nextIdleReaction)
        {
            _nextIdleReaction = _animTime + 26.0 + _random.NextDouble() * 26.0;
            if (AutoInteractGuard?.Invoke() ?? true)
            {
                TryAutoReaction();
            }
        }

        if (_settings.Current.EdgeActionEnabled && !_dragging && !_pointerOver && _reaction == null && !_resting
            && !_wander.IsMovingNow && _animTime >= _nextEdgeAction && !string.IsNullOrWhiteSpace(pet.EdgeReactionId)
            && _wander.IsNearEdgeNow)
        {
            _nextEdgeAction = _animTime + 18.0 + _random.NextDouble() * 22.0;
            var edgeReaction = pet.Reactions.FirstOrDefault(r => r.Id == pet.EdgeReactionId);
            if (edgeReaction != null && !_settings.Current.DisabledReactionIds.Contains(edgeReaction.Id))
            {
                BeginReaction(edgeReaction);
            }
        }

        if (_settings.Current.AutoRotateEnabled && !_dragging && !_pointerOver && _reaction == null && !_resting
            && (AutoInteractGuard?.Invoke() ?? true))
        {
            _rotateElapsed += dt;
            if (_rotateElapsed >= Math.Clamp(_settings.Current.AutoRotateSeconds, 5, 120))
            {
                _rotateElapsed = 0;
                NextPetRequested?.Invoke();
            }
        }
        else
        {
            _rotateElapsed = 0;
        }

        var petHasLook = pet.LookFrames is { Count: > 0 };
        var reacting = _reaction != null;
        var moving = !reacting && !_resting && _wander.IsMovingNow;
        var fps = _settings.Current.Fps;
        var speed = moving ? 1.35 : 1.0;

        // 帧选择
        if (reacting)
        {
            var reaction = _reaction!;
            if (reaction.OverrideSequence is { } sequence)
            {
                var frameIndex = Math.Clamp((int)(_reactionElapsed * sequence.Fps), 0, sequence.FrameCount - 1);
                var frame = sequence.LoadFrame(frameIndex);
                if (frame != null && !ReferenceEquals(frame, _activeFrame))
                {
                    SetFrame(frame);
                }
            }
            else if (reaction.OverrideFrames is { Count: > 0 } overrideFrames)
            {
                var p = Math.Clamp(_reactionElapsed / reaction.Duration, 0.0, 1.0);
                var index = Math.Min(overrideFrames.Count - 1, (int)(p * overrideFrames.Count));
                if (!ReferenceEquals(overrideFrames[index], _activeFrame))
                {
                    SetFrame(overrideFrames[index]);
                }
            }
            else if (!petHasLook)
            {
                AdvanceIdleFrames(pet, dt, fps, speed);
            }
        }
        else if (_resting)
        {
            // 保持大笑结束时的躺姿帧
        }
        else if (petHasLook)
        {
            UpdateLookPetFrame(pet, dt);
        }
        else
        {
            AdvanceIdleFrames(pet, dt, fps, speed);
        }

        if (moving && Math.Abs(_wander.Direction) > 0.01)
        {
            _facing = _wander.Direction < 0 ? -1 : 1;
        }

        double sx = 1.0, sy = 1.0, angle = 0.0, ox = 0.0, oy = 0.0;

        if (_reaction != null)
        {
            _reactionElapsed += dt;
            var p = Math.Clamp(_reactionElapsed / _reaction.Duration, 0.0, 1.0);

            switch (_reaction.Effect)
            {
                case ReactionEffect.None:
                    break;
                case ReactionEffect.Pop:
                    var pop = 0.84 + 0.16 * EaseOutBack(Math.Clamp(p / 0.22, 0.0, 1.0));
                    var breathe = 1.0 + Math.Sin(Math.Max(0.0, p - 0.22) * Math.PI * 2.0) * 0.015;
                    sx = pop * breathe;
                    sy = pop;
                    oy = -(1.0 - Math.Clamp(p / 0.16, 0.0, 1.0)) * 5.0;
                    break;
                case ReactionEffect.Hop:
                    var hop = Math.Sin(p * Math.PI);
                    oy = -hop * 14.0;
                    sy = 1.0 + hop * 0.05;
                    sx = 1.0 - hop * 0.025;
                    break;
                case ReactionEffect.HopBig:
                    var bounce = Math.Abs(Math.Sin(p * Math.PI * 2.0));
                    oy = -bounce * 18.0;
                    sy = 1.0 + bounce * 0.055;
                    sx = 1.0 - bounce * 0.028;
                    break;
                case ReactionEffect.Wobble:
                    angle = Math.Sin(p * Math.PI * 4.0) * 5.0 * (1.0 - p);
                    oy = -Math.Abs(Math.Sin(p * Math.PI * 2.0)) * 2.0;
                    break;
                case ReactionEffect.Squash:
                    var squashWave = Math.Sin(p * Math.PI * 3.0) * (1.0 - p);
                    sx = 1.0 - squashWave * 0.18;
                    sy = 1.0 + squashWave * 0.22;
                    break;
                case ReactionEffect.Stretch:
                    var stretchWave = Math.Sin(p * Math.PI);
                    sx = 1.0 - stretchWave * 0.12;
                    sy = 1.0 + stretchWave * 0.20;
                    oy = -stretchWave * 4.0;
                    break;
                case ReactionEffect.Jiggle:
                    var jiggleWave = Math.Sin(p * Math.PI * 5.0) * (1.0 - p);
                    sx = 1.0 + jiggleWave * 0.14;
                    sy = 1.0 - jiggleWave * 0.10;
                    angle = jiggleWave * 4.0;
                    break;
            }

            if (_reactionElapsed >= _reaction.Duration)
            {
                var finished = _reaction;
                _reaction = null;
                _reactionElapsed = 0;
                sx = 1.0;
                sy = 1.0;
                angle = 0.0;
                ox = 0.0;
                oy = 0.0;

                if (!string.IsNullOrEmpty(finished.SoundUri))
                {
                    _sound.Stop();
                }

                if (finished.HoldLastFrame)
                {
                    if (finished.OverrideSequence is { } restSequence)
                    {
                        var lastFrame = restSequence.LoadFrame(restSequence.FrameCount - 1);
                        if (lastFrame != null)
                        {
                            SetFrame(lastFrame);
                        }
                    }

                    _resting = true;
                    _wander.PauseFor(3600);
                }
                else if (!petHasLook)
                {
                    SetFrame(pet.IdleFrames[_frameIndex]);
                }
            }
        }
        else if (moving)
        {
            oy = -Math.Abs(Math.Sin(_animTime * 10.0)) * 4.0;
            angle = Math.Sin(_animTime * 10.0) * 1.8 * _facing;
        }
        else if (!_resting)
        {
            oy = Math.Sin(_animTime * 1.6) * 1.5;
            sy = 1.0 + Math.Sin(_animTime * 1.6) * 0.010;
        }

        if (_dragging)
        {
            _dragElapsed += dt;
            angle = Math.Sin(_dragElapsed * 13.0) * 4.5;
            oy = -5.0 + Math.Sin(_dragElapsed * 16.0) * 1.8;
            sx *= 1.03;
            sy *= 0.97;
        }
        else if (_dropElapsed >= 0)
        {
            _dropElapsed += dt;
            var q = Math.Clamp(_dropElapsed / 0.34, 0.0, 1.0);
            var squash = Math.Sin(q * Math.PI) * (1.0 - q) * 0.06;
            sy *= 1.0 - squash;
            sx *= 1.0 + squash * 0.7;
            oy += Math.Sin(q * Math.PI * 2.0) * 2.0 * (1.0 - q);
            if (q >= 1.0)
            {
                _dropElapsed = -1;
            }
        }

        if (_switchElapsed >= 0)
        {
            _switchElapsed += dt;
            var q = Math.Clamp(_switchElapsed / 0.38, 0.0, 1.0);
            var k = 0.86 + 0.14 * EaseOutBack(q);
            sx *= k;
            sy *= k;
            if (_switchElapsed >= 0.38)
            {
                _switchElapsed = -1;
            }
        }

        // 轻量跟视：光标靠近时身体朝光标方向轻微倾斜（≤4°），不依赖额外素材
        var lookTiltTarget = 0.0;
        if (_settings.Current.LookFollowEnabled && !_dragging && !_resting && _reaction == null && !moving &&
            CursorRelativeProvider != null)
        {
            var rel = CursorRelativeProvider();
            var dist = Math.Sqrt(rel.X * rel.X + rel.Y * rel.Y);
            if (dist > 20 && dist < 460)
            {
                lookTiltTarget = Math.Clamp(rel.X / 140.0, -1.0, 1.0) * 4.0;
            }
        }

        _lookTilt += (lookTiltTarget - _lookTilt) * Math.Min(1.0, dt * 8.0);
        if (Math.Abs(_lookTilt) < 0.01)
        {
            _lookTilt = 0;
        }

        angle += _lookTilt;
        ApplyTransform(sx * _facing, sy, angle, ox, oy);
    }

    private void ApplyTransform(double scaleX, double scaleY, double angle, double offsetX, double offsetY)
    {
        _renderScaleX = scaleX;
        _scaleY = scaleY;
        _angle = angle;
        _offsetX = offsetX;
        _offsetY = offsetY;

        var matrix = Matrix.Identity;
        matrix.Scale(scaleX, scaleY);
        if (Math.Abs(angle) > 0.001)
        {
            matrix.Rotate(angle);
        }

        if (Math.Abs(offsetX) > 0.001 || Math.Abs(offsetY) > 0.001)
        {
            matrix.Translate(offsetX, offsetY);
        }

        TransformMatrix = matrix;
    }

    private static double EaseOutBack(double t)
    {
        const double c1 = 1.70158;
        const double c3 = c1 + 1.0;
        var x = t - 1.0;
        return 1.0 + c3 * x * x * x + c1 * x * x;
    }
}
