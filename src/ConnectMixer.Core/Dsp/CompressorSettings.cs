namespace ConnectMixer.Core.Dsp;

public sealed record CompressorSettings
{
    public float ThresholdDb { get; init; } = -24f;
    public float Ratio { get; init; } = 4f;
    public float AttackMs { get; init; } = 5f;
    public float ReleaseMs { get; init; } = 80f;
    public float MakeupGainDb { get; init; } = 0f;

    public static readonly CompressorSettings Standard = new()
    {
        ThresholdDb = -18f,
        Ratio = 4f,
        AttackMs = 10f,
        ReleaseMs = 120f,
        MakeupGainDb = 3f,
    };

    /// 現場の疑似インカム向け。発言者ごとの声量差を潰しきる想定の強め設定。
    public static readonly CompressorSettings Gekitsuyo = new()
    {
        ThresholdDb = -32f,
        Ratio = 12f,
        AttackMs = 3f,
        ReleaseMs = 60f,
        MakeupGainDb = 12f,
    };
}
