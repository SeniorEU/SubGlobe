using System.Runtime.Versioning;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace SubtytryUA;

public interface IAudioInput : IDisposable;

/// <summary>Слухає все, що відтворює комп'ютер (і, за бажанням, мікрофон).</summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsAudio : IAudioInput
{
    readonly string _device;
    readonly bool _microphone;
    readonly Action<int, float[]> _feed;
    readonly Action<string?> _problem;
    readonly Dictionary<string, Tap> _taps = [];
    readonly Timer _timer;
    readonly object _gate = new();
    int _nextChannel;
    bool _disposed;

    public WindowsAudio(string device, bool microphone, Action<int, float[]> feed, Action<string?> problem)
    {
        (_device, _microphone, _feed, _problem) = (device, microphone, feed, problem);
        _timer = new Timer(_ => Refresh(), null, 0, 2000);
    }

    public static List<(string Id, string Name)> Devices()
    {
        using var all = new MMDeviceEnumerator();
        return all.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active)
            .Select(d => (d.ID, d.FriendlyName)).ToList();
    }

    /// <summary>
    /// Кожні 2 секунди звіряє пристрої: підключили навушники чи почався дзвінок,
    /// і Windows могла перемкнути звук на інший вихід.
    /// </summary>
    void Refresh()
    {
        if (!Monitor.TryEnter(_gate)) return;
        try
        {
            if (_disposed) return;
            using var all = new MMDeviceEnumerator();
            var wanted = new Dictionary<string, (MMDevice Device, bool Mic)>();
            void Want(DataFlow flow, Role role)
            {
                if (!all.HasDefaultAudioEndpoint(flow, role)) return;
                var d = all.GetDefaultAudioEndpoint(flow, role);
                wanted[d.ID] = (d, flow == DataFlow.Capture);
            }
            var chosen = _device == "auto" ? null
                : all.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active).FirstOrDefault(d => d.ID == _device);
            if (chosen is not null) wanted[chosen.ID] = (chosen, false);
            else
            {
                Want(DataFlow.Render, Role.Multimedia);
                // Програми для дзвінків можуть грати на окремий "пристрій зв'язку".
                Want(DataFlow.Render, Role.Communications);
            }
            if (_microphone) Want(DataFlow.Capture, Role.Communications);

            foreach (var id in _taps.Where(t => t.Value.Dead || !wanted.ContainsKey(t.Key)).Select(t => t.Key).ToList())
            {
                _taps[id].Dispose();
                _taps.Remove(id);
            }
            string? error = wanted.Count == 0 ? "Не знайдено пристрою відтворення звуку" : null;
            foreach (var (id, (device, mic)) in wanted)
            {
                if (_taps.ContainsKey(id)) continue;
                try
                {
                    _taps[id] = new Tap(device, mic, _nextChannel++, _feed);
                    Log.Write($"audio: {device.FriendlyName}");
                }
                catch (Exception e)
                {
                    Log.Write($"audio {device.FriendlyName}: {e}");
                    error = $"Не вдалося слухати «{device.FriendlyName}»";
                }
            }
            _problem(_taps.Count == 0 ? error : null);
        }
        catch (Exception e) { Log.Write("audio: " + e); _problem("Помилка доступу до звуку Windows"); }
        finally { Monitor.Exit(_gate); }
    }

    public void Dispose()
    {
        _timer.Dispose();
        lock (_gate)
        {
            _disposed = true;
            foreach (var t in _taps.Values) t.Dispose();
            _taps.Clear();
        }
    }

    sealed class Tap : IDisposable
    {
        readonly WasapiCapture _capture;
        readonly Converter _converter;
        readonly Timer _silence;
        readonly object _gate = new();
        readonly int _channel;
        readonly Action<int, float[]> _feed;
        long _last = Environment.TickCount64;
        public volatile bool Dead;

        public Tap(MMDevice device, bool mic, int channel, Action<int, float[]> feed)
        {
            (_channel, _feed) = (channel, feed);
            _capture = mic ? new WasapiCapture(device) : new WasapiLoopbackCapture(device);
            _converter = new Converter(_capture.WaveFormat);
            _capture.DataAvailable += OnData;
            _capture.RecordingStopped += (_, e) =>
            {
                if (e.Exception is not null) Log.Write("audio stopped: " + e.Exception.Message);
                Dead = true;
            };
            _capture.StartRecording();
            // Коли нічого не грає, Windows не надсилає даних узагалі. Додаємо тишу,
            // інакше остання фраза ніколи не завершиться.
            _silence = new Timer(_ => FillSilence(), null, 100, 100);
        }

        void OnData(object? sender, WaveInEventArgs e)
        {
            if (e.BytesRecorded == 0) return;
            lock (_gate)
            {
                _last = Environment.TickCount64;
                _feed(_channel, _converter.Convert(e.Buffer, e.BytesRecorded));
            }
        }

        void FillSilence()
        {
            lock (_gate)
            {
                var gap = Environment.TickCount64 - _last;
                if (gap < 250 || Dead) return;
                _last += gap;
                _feed(_channel, new float[Math.Min(gap, 1000) * Engine.Rate / 1000]);
            }
        }

        public void Dispose()
        {
            Dead = true;
            _silence.Dispose();
            try { _capture.Dispose(); } catch (Exception e) { Log.Write("audio dispose: " + e.Message); }
            // Тиша завершує недомовлену фразу, щоб вона не лишилася чернеткою.
            _feed(_channel, new float[Engine.Rate]);
        }
    }
}

/// <summary>Зводить звук будь-якого формату Windows до 16 кГц моно, порція за порцією.</summary>
public sealed class Converter
{
    readonly BufferedWaveProvider _raw;
    readonly ISampleProvider _output;

    public Converter(WaveFormat format)
    {
        // Windows описує звук розширеним форматом, який NAudio не вміє перетворювати напряму.
        if (format.Encoding == WaveFormatEncoding.Extensible)
            format = format.BitsPerSample == 32
                ? WaveFormat.CreateIeeeFloatWaveFormat(format.SampleRate, format.Channels)
                : new WaveFormat(format.SampleRate, format.BitsPerSample, format.Channels);
        _raw = new BufferedWaveProvider(format)
            { ReadFully = false, BufferDuration = TimeSpan.FromSeconds(5), DiscardOnBufferOverflow = true };
        _output = new WdlResamplingSampleProvider(new Mono(_raw.ToSampleProvider()), Engine.Rate);
    }

    public float[] Convert(byte[] data, int count)
    {
        _raw.AddSamples(data, 0, count);
        var result = new List<float>();
        var buffer = new float[Engine.Rate / 10];
        int n;
        while ((n = _output.Read(buffer, 0, buffer.Length)) > 0) result.AddRange(buffer[..n]);
        return [.. result];
    }

    sealed class Mono(ISampleProvider source) : ISampleProvider
    {
        readonly int _n = source.WaveFormat.Channels;
        float[] _buffer = [];
        public WaveFormat WaveFormat { get; } =
            WaveFormat.CreateIeeeFloatWaveFormat(source.WaveFormat.SampleRate, 1);

        public int Read(float[] buffer, int offset, int count)
        {
            if (_buffer.Length < count * _n) _buffer = new float[count * _n];
            var frames = source.Read(_buffer, 0, count * _n) / _n;
            for (var i = 0; i < frames; i++)
            {
                var at = i * _n;
                // Для 5.1/7.1 голос зазвичай у центральному (третьому) каналі.
                buffer[offset + i] = _n switch
                {
                    1 => _buffer[at],
                    2 => (_buffer[at] + _buffer[at + 1]) / 2,
                    _ => (_buffer[at] + _buffer[at + 1]) / 2 + _buffer[at + 2] * 0.7f,
                };
            }
            return frames;
        }
    }
}

/// <summary>Програє WAV-файл у темпі реального часу. Для перевірки без звукової карти.</summary>
public sealed class FileAudio : IAudioInput
{
    volatile bool _stop;
    public readonly Task Done;

    public FileAudio(string path, Action<int, float[]> feed)
    {
        Done = Task.Run(async () =>
        {
            using var reader = new WaveFileReader(path);
            var converter = new Converter(reader.WaveFormat);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var buffer = new byte[reader.WaveFormat.AverageBytesPerSecond / 100 / reader.BlockAlign * reader.BlockAlign];
            long sent = 0;
            int n;
            while (!_stop && (n = reader.Read(buffer, 0, buffer.Length)) > 0)
            {
                sent += n;
                var wait = sent * 1000 / reader.WaveFormat.AverageBytesPerSecond - clock.ElapsedMilliseconds;
                if (wait > 0) await Task.Delay((int)wait);
                feed(0, converter.Convert(buffer, n));
            }
            if (_stop) feed(0, new float[Engine.Rate]);
        });
    }

    public void Dispose() => _stop = true;
}
