namespace DesktopPet.Services;

/// <summary>粒子形状。</summary>
public enum ParticleKind
{
    Heart,
    Sparkle,
    Droplet,
    Note,
}

/// <summary>单个粒子的运动与造型状态（坐标相对桌宠窗口左上角，单位 DIP）。</summary>
public struct Particle
{
    public double X;
    public double Y;
    public double Vx;
    public double Vy;
    public double Gravity;
    public double Drag;
    public double Life;
    public double MaxLife;
    public double Size;
    public double Rot;
    public double Spin;
    public double SwayAmp;
    public double SwayFreq;
    public double SwayPhase;
    public ParticleKind Kind;
    public byte Variant;
}

/// <summary>轻量粒子系统：只负责生成与积分，渲染由 ParticleLayer 按需完成。</summary>
public sealed class ParticleSystem
{
    private const int MaxParticles = 80;
    private const int VariantCount = 3;

    private readonly List<Particle> _particles = new(MaxParticles);

    public List<Particle> Particles => _particles;

    public bool HasActive => _particles.Count > 0;

    public void Clear()
    {
        _particles.Clear();
    }

    public void Burst(ParticleKind kind, double x, double y, double amount = 1.0)
    {
        var baseCount = kind switch
        {
            ParticleKind.Heart => 7,
            ParticleKind.Sparkle => 11,
            ParticleKind.Droplet => 7,
            ParticleKind.Note => 6,
            _ => 6,
        };

        var count = Math.Max(1, (int)Math.Round(baseCount * Math.Clamp(amount, 0.5, 2.0)));

        var room = MaxParticles - _particles.Count;
        if (room <= 0)
        {
            return;
        }

        count = Math.Min(count, room);
        for (var i = 0; i < count; i++)
        {
            _particles.Add(CreateParticle(kind, x, y, i, count));
        }
    }

    public void Update(double dt)
    {
        if (dt <= 0 || _particles.Count == 0)
        {
            return;
        }

        for (var i = _particles.Count - 1; i >= 0; i--)
        {
            var p = _particles[i];
            p.Life -= dt;
            if (p.Life <= 0)
            {
                _particles.RemoveAt(i);
                continue;
            }

            p.Vy += p.Gravity * dt;
            // 每帧按阻力做指数衰减，帧率变化时观感一致
            var damp = 1.0 / (1.0 + p.Drag * dt);
            p.Vx *= damp;
            p.Vy *= damp;

            var age = p.MaxLife - p.Life;
            var sway = p.SwayAmp > 0 ? Math.Sin(age * p.SwayFreq + p.SwayPhase) * p.SwayAmp : 0.0;
            p.X += (p.Vx + sway) * dt;
            p.Y += p.Vy * dt;
            p.Rot += p.Spin * dt;

            _particles[i] = p;
        }
    }

    private static Particle CreateParticle(ParticleKind kind, double x, double y, int index, int count)
    {
        var p = new Particle
        {
            Kind = kind,
            Variant = (byte)Random.Shared.Next(VariantCount),
            Life = 1.0,
            MaxLife = 1.0,
        };

        switch (kind)
        {
            case ParticleKind.Heart:
                // 从头顶冒出、左右轻摆、缓缓上浮
                p.X = x + Range(-14, 14);
                p.Y = y + Range(-6, 6);
                p.Vx = Range(-26, 26);
                p.Vy = Range(-84, -46);
                p.Gravity = -110;
                p.Drag = 1.6;
                p.MaxLife = Range(0.9, 1.3);
                p.Size = Range(10, 17);
                p.Spin = Range(-1.6, 1.6);
                p.SwayAmp = Range(40, 80);
                p.SwayFreq = Range(5, 8);
                p.SwayPhase = Range(0, Math.PI * 2);
                break;

            case ParticleKind.Sparkle:
                // 向四周炸开的四角星
            {
                var angle = Math.PI * 2 * index / count + Range(-0.28, 0.28);
                var speed = Range(70, 190);
                p.X = x + Range(-4, 4);
                p.Y = y + Range(-4, 4);
                p.Vx = Math.Cos(angle) * speed;
                p.Vy = Math.Sin(angle) * speed * 0.75 - 24;
                p.Gravity = 360;
                p.Drag = 2.2;
                p.MaxLife = Range(0.45, 0.78);
                p.Size = Range(8, 14);
                p.Spin = Range(-7, 7);
                p.SwayPhase = Range(0, Math.PI * 2);
                break;
            }

            case ParticleKind.Droplet:
                // 蓝色水滴向外上方抛起后落下
                p.X = x + Range(-10, 10);
                p.Y = y + Range(-4, 4);
                p.Vx = Range(-105, 105);
                p.Vy = Range(-220, -135);
                p.Gravity = 700;
                p.Drag = 0.8;
                p.MaxLife = Range(0.65, 0.95);
                p.Size = Range(8, 12);
                p.Spin = Range(-1.5, 1.5);
                break;

            case ParticleKind.Note:
                // 紫色音符慢慢上飘并左右摇摆
                p.X = x + Range(-18, 18);
                p.Y = y + Range(-4, 4);
                p.Vx = Range(-16, 16);
                p.Vy = Range(-52, -28);
                p.Gravity = -25;
                p.Drag = 0.9;
                p.MaxLife = Range(1.1, 1.5);
                p.Size = Range(11, 16);
                p.Spin = Range(-0.8, 0.8);
                p.SwayAmp = Range(30, 60);
                p.SwayFreq = Range(3.5, 6);
                p.SwayPhase = Range(0, Math.PI * 2);
                break;
        }

        p.Life = p.MaxLife;
        return p;
    }

    private static double Range(double min, double max) => min + Random.Shared.NextDouble() * (max - min);
}
