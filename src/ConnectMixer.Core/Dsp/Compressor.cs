namespace ConnectMixer.Core.Dsp;

/// <summary>ピーク検出・指数エンベロープのフィードフォワード型コンプレッサー（モノラル）。</summary>
public sealed class Compressor
{
    private readonly int _sampleRate;
    private CompressorSettings _settings = CompressorSettings.Standard;
    private float _attackCoef;
    private float _releaseCoef;
    private float _envelopeDb;
    private float _currentGainDb;

    public Compressor(int sampleRate = MixerConstants.SampleRate)
    {
        _sampleRate = sampleRate;
        _envelopeDb = -120f;
        RecalculateCoefficients();
    }

    public CompressorSettings Settings
    {
        get => _settings;
        set
        {
            _settings = value;
            RecalculateCoefficients();
        }
    }

    /// 直近のゲインリダクション量（dB、常に 0 以下）。メーター表示用。
    public float GainReductionDb => _currentGainDb;

    public void Reset()
    {
        _envelopeDb = -120f;
        _currentGainDb = 0f;
    }

    public float ProcessSample(float sample)
    {
        float levelDb = LinearToDb(MathF.Abs(sample));

        float coef = levelDb > _envelopeDb ? _attackCoef : _releaseCoef;
        _envelopeDb = coef * _envelopeDb + (1f - coef) * levelDb;

        float overshoot = _envelopeDb - _settings.ThresholdDb;
        _currentGainDb = overshoot <= 0f ? 0f : -overshoot * (1f - 1f / _settings.Ratio);

        return sample * DbToLinear(_currentGainDb + _settings.MakeupGainDb);
    }

    public void Process(Span<float> buffer)
    {
        for (int i = 0; i < buffer.Length; i++)
        {
            buffer[i] = ProcessSample(buffer[i]);
        }
    }

    private void RecalculateCoefficients()
    {
        _attackCoef = TimeToCoefficient(_settings.AttackMs);
        _releaseCoef = TimeToCoefficient(_settings.ReleaseMs);
    }

    private float TimeToCoefficient(float milliseconds)
        => milliseconds <= 0f ? 0f : MathF.Exp(-1f / (milliseconds * 0.001f * _sampleRate));

    public static float LinearToDb(float linear)
        => linear < 1e-6f ? -120f : 20f * MathF.Log10(linear);

    public static float DbToLinear(float db) => MathF.Pow(10f, db / 20f);
}
