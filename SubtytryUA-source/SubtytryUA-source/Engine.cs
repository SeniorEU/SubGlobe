using System.Collections.Concurrent;
using System.Diagnostics;
using SherpaOnnx;

namespace SubtytryUA;

/// <param name="Final">false: чорновий варіант фрази, яку ще вимовляють.</param>
public record Subtitle(int Channel, string Original, string Translation, bool Final);

/// <summary>Звук 16 кГц моно -> виявлення мовлення -> розпізнавання -> переклад.</summary>
public sealed class Engine : IDisposable
{
    public const int Rate = 16000;
    const int Window = 512;
    const int PreRoll = Rate / 2;
    const int MaxPhrase = Rate * 14;

    readonly OfflineRecognizer _asr;
    readonly Translator _translator;
    readonly BlockingCollection<(int Channel, float[] Samples)> _queue = new();
    readonly Dictionary<int, Channel> _channels = [];
    readonly Thread _thread;
    readonly Action<Subtitle> _output;
    readonly Action<Exception> _failed;
    double _decodeSeconds = 0.2;
    volatile bool _stop;

    /// <summary>Скільки секунд звуку чекає на обробку.</summary>
    public double Backlog => _queued / (double)Rate;
    long _queued;

    sealed class Channel
    {
        public required VoiceActivityDetector Vad;
        public readonly List<float> Pending = [];
        public readonly List<float> Audio = [];
        public bool Speaking;
        public int SinceDraft;
    }

    public Engine(string language, string target, Action<Subtitle> output, Action<Exception> failed)
    {
        _output = output;
        _failed = failed;
        var c = new OfflineRecognizerConfig();
        c.ModelConfig.Transducer.Encoder = Path.Combine(Paths.Asr, "encoder.int8.onnx");
        c.ModelConfig.Transducer.Decoder = Path.Combine(Paths.Asr, "decoder.int8.onnx");
        c.ModelConfig.Transducer.Joiner = Path.Combine(Paths.Asr, "joiner.int8.onnx");
        c.ModelConfig.Tokens = Path.Combine(Paths.Asr, "tokens.txt");
        c.ModelConfig.ModelType = "nemo_transducer";
        c.ModelConfig.NumThreads = Math.Clamp(Environment.ProcessorCount / 2, 1, 6);
        c.DecodingMethod = "greedy_search";
        _asr = new OfflineRecognizer(c);
        try { _translator = new Translator(language, target); }
        catch { _asr.Dispose(); throw; }
        _thread = new Thread(Run) { IsBackground = true, Name = "engine" };
        _thread.Start();
    }

    public void Feed(int channel, float[] samples)
    {
        if (_stop || samples.Length == 0) return;
        Interlocked.Add(ref _queued, samples.Length);
        try { _queue.Add((channel, samples)); } catch (InvalidOperationException) { }
    }

    /// <summary>Дочекатися обробки всього поданого звуку (для перевірки на файлах).</summary>
    public void Finish()
    {
        _queue.CompleteAdding();
        _thread.Join();
    }

    void Run()
    {
        try
        {
            foreach (var (id, samples) in _queue.GetConsumingEnumerable())
            {
                if (_stop) return;
                Interlocked.Add(ref _queued, -samples.Length);
                if (!_channels.TryGetValue(id, out var ch)) _channels[id] = ch = new Channel { Vad = CreateVad() };
                ch.Pending.AddRange(samples);
                var used = 0;
                while (ch.Pending.Count - used >= Window)
                {
                    var frame = ch.Pending.GetRange(used, Window).ToArray();
                    used += Window;
                    Process(id, ch, frame);
                }
                ch.Pending.RemoveRange(0, used);
            }
            foreach (var (id, ch) in _channels)
                if (ch.Speaking) Emit(id, Decode(ch.Audio).Text, true);
        }
        catch (Exception e) when (!_stop) { _failed(e); }
        catch (Exception) { }
    }

    static VoiceActivityDetector CreateVad()
    {
        var c = new VadModelConfig { SampleRate = Rate };
        c.SileroVad.Model = Paths.Vad;
        c.SileroVad.Threshold = 0.4f;
        c.SileroVad.MinSilenceDuration = 0.45f;
        c.SileroVad.MinSpeechDuration = 0.15f;
        c.SileroVad.MaxSpeechDuration = 60f;
        c.SileroVad.WindowSize = Window;
        return new VoiceActivityDetector(c, 90);
    }

    void Process(int id, Channel ch, float[] frame)
    {
        ch.Vad.AcceptWaveform(frame);
        while (!ch.Vad.IsEmpty()) ch.Vad.Pop();
        ch.Audio.AddRange(frame);
        if (!ch.Vad.IsSpeechDetected())
        {
            if (ch.Speaking)
            {
                ch.Speaking = false;
                Emit(id, Decode(ch.Audio).Text, true);
                ch.Audio.Clear();
            }
            // Тримаємо пів секунди перед початком мовлення, щоб не втратити перше слово.
            else if (ch.Audio.Count > PreRoll) ch.Audio.RemoveRange(0, ch.Audio.Count - PreRoll);
            return;
        }

        ch.Speaking = true;
        ch.SinceDraft += frame.Length;
        // На слабкому процесорі чернетки оновлюються рідше, щоб субтитри не відставали.
        var interval = Math.Max(0.7, _decodeSeconds * 2.5) * Rate;
        var tooLong = ch.Audio.Count > MaxPhrase;
        if (!tooLong && (ch.SinceDraft < interval || Backlog > 1)) return;
        ch.SinceDraft = 0;

        var result = Decode(ch.Audio);
        var cut = SentenceEnd(result, ch.Audio.Count / (float)Rate);
        if (cut < 0 && tooLong) cut = LongestPause(result);
        if (cut > 0)
        {
            Emit(id, string.Concat(result.Tokens.Take(cut)).Trim(), true);
            // Межа посередині паузи між останнім словом речення і наступним.
            var end = result.Timestamps[cut - 1];
            var next = result.Timestamps[cut];
            ch.Audio.RemoveRange(0, Math.Clamp((int)((end + next) / 2 * Rate), 0, ch.Audio.Count));
            var rest = string.Concat(result.Tokens.Skip(cut)).Trim();
            if (rest.Length > 0) Emit(id, rest, false);
        }
        else if (tooLong)
        {
            Emit(id, result.Text, true);
            ch.Audio.Clear();
        }
        else Emit(id, result.Text, false);
    }

    /// <summary>Кількість токенів до кінця останнього завершеного речення або -1.</summary>
    static int SentenceEnd(OfflineRecognizerResult r, float duration)
    {
        var tokens = r.Tokens;
        if (tokens is null || r.Timestamps is null || r.Timestamps.Length != tokens.Length) return -1;
        for (var i = tokens.Length - 4; i >= 3; i--)
        {
            // Наступний токен має починати нове слово: інакше це "3.5" чи "U.S.".
            if (tokens[i].TrimEnd() is [.., '.' or '?' or '!'] && tokens[i + 1].StartsWith(' ')
                && duration - r.Timestamps[i + 1] > 0.8f)
                return i + 1;
        }
        return -1;
    }

    static int LongestPause(OfflineRecognizerResult r)
    {
        var tokens = r.Tokens;
        if (tokens is null || r.Timestamps is null || r.Timestamps.Length != tokens.Length) return -1;
        var best = -1;
        var score = 0f;
        for (var i = tokens.Length / 2; i < tokens.Length - 2; i++)
        {
            if (!tokens[i + 1].StartsWith(' ')) continue;
            var gap = r.Timestamps[i + 1] - r.Timestamps[i] + (tokens[i].EndsWith(',') ? 0.5f : 0);
            if (gap > score) (score, best) = (gap, i + 1);
        }
        return best;
    }

    OfflineRecognizerResult Decode(List<float> audio)
    {
        var clock = Stopwatch.StartNew();
        using var stream = _asr.CreateStream();
        stream.AcceptWaveform(Rate, audio.ToArray());
        _asr.Decode(stream);
        var result = stream.Result;
        _decodeSeconds = _decodeSeconds * 0.7 + clock.Elapsed.TotalSeconds * 0.3;
        return result;
    }

    void Emit(int id, string text, bool final)
    {
        text = text.Trim();
        if (!text.Any(char.IsLetterOrDigit))
        {
            if (final) _output(new Subtitle(id, "", "", true));
            return;
        }
        _output(new Subtitle(id, text, _translator.Translate(text), final));
    }

    public void Dispose()
    {
        _stop = true;
        _queue.CompleteAdding();
        _thread.Join();
        _translator.Dispose();
        foreach (var ch in _channels.Values) ch.Vad.Dispose();
        _asr.Dispose();
    }
}
