using System.Formats.Tar;
using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;
using ICSharpCode.SharpZipLib.BZip2;

namespace SubtytryUA;

/// <summary>Одноразове завантаження моделей. Після нього програма працює без інтернету.</summary>
public static class Downloader
{
    const string AsrUrl = "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/sherpa-onnx-nemo-parakeet-tdt-0.6b-v3-int8.tar.bz2";
    const string AsrHash = "45894326b0394a80b928be7f80dad937e94275acd0ebbd8de356c95f4d539f9d";
    const string VadUrl = "https://github.com/k2-fsa/sherpa-onnx/releases/download/asr-models/silero_vad.onnx";
    const string VadHash = "9e2449e1087496d8d4caba907f23e0bd3f78d91fa552479bb9c23ac09cbb1fd6";
    const string NodeUrl = "https://nodejs.org/dist/v22.24.0/win-x64/node.exe";
    const string NodeHash = "f691be7921d1e32d13307f3ed4ef16958d2ea36b69586c5a51043cbd220ca825";
    const string MtIndex = "https://storage.googleapis.com/moz-fx-translations-data--303e-prod-translations-data/db/models.json";

    static readonly HttpClient Http = new() { Timeout = Timeout.InfiniteTimeSpan };
    static readonly string[] AsrFiles =
        ["encoder.int8.onnx", "encoder.int8.weights", "decoder.int8.onnx", "joiner.int8.onnx", "tokens.txt"];

    static bool AsrReady => File.Exists(Path.Combine(Paths.Asr, "ready"));
    static bool PairReady(string pair) => File.Exists(Path.Combine(Paths.Pair(pair), "ready"));

    public static bool Ready(string language) =>
        AsrReady && File.Exists(Paths.Vad) && File.Exists(Paths.Node) && Languages.Chain(language).All(PairReady);

    public static async Task EnsureAsync(string language, Action<string> status, CancellationToken ct)
    {
        Directory.CreateDirectory(Paths.Models);
        if (!File.Exists(Paths.Vad))
            await FetchAsync(VadUrl, Paths.Vad, VadHash, "Визначення мовлення", status, ct);
        if (!File.Exists(Paths.Node))
            await FetchAsync(NodeUrl, Paths.Node, NodeHash, "Рушій перекладу", status, ct);
        foreach (var pair in Languages.Chain(language))
            if (!PairReady(pair)) await FetchPairAsync(pair, status, ct);
        if (!AsrReady) await FetchAsrAsync(status, ct);
    }

    static async Task FetchAsrAsync(Action<string> status, CancellationToken ct)
    {
        var archive = Path.Combine(Paths.Models, "asr.tar.bz2");
        if (!File.Exists(archive))
            await FetchAsync(AsrUrl, archive, AsrHash, "Модель розпізнавання", status, ct);
        status("Розпаковую модель розпізнавання (1–3 хвилини)…");
        Directory.CreateDirectory(Paths.Asr);
        await Task.Run(() =>
        {
            using var file = File.OpenRead(archive);
            using var bz = new BZip2InputStream(file);
            using var tar = new TarReader(bz);
            while (tar.GetNextEntry() is { } entry)
            {
                ct.ThrowIfCancellationRequested();
                var name = Path.GetFileName(entry.Name);
                if (AsrFiles.Contains(name) && entry.DataStream is not null)
                {
                    using var output = File.Create(Path.Combine(Paths.Asr, name));
                    entry.DataStream.CopyTo(output);
                }
            }
        }, ct);
        foreach (var f in AsrFiles)
            if (!File.Exists(Path.Combine(Paths.Asr, f))) throw new IOException("В архіві моделі немає файлу " + f);
        File.WriteAllText(Path.Combine(Paths.Asr, "ready"), "");
        File.Delete(archive);
    }

    static async Task FetchPairAsync(string pair, Action<string> status, CancellationToken ct)
    {
        status($"Модель перекладу {pair}…");
        using var doc = JsonDocument.Parse(await Http.GetStringAsync(MtIndex, ct));
        var baseUrl = doc.RootElement.GetProperty("baseUrl").GetString();
        var variants = doc.RootElement.GetProperty("models").GetProperty(pair).EnumerateArray().ToList();
        var release = variants.FindIndex(v => v.GetProperty("releaseStatus").GetString() == "Release");
        var files = variants[Math.Max(release, 0)].GetProperty("files");
        var dir = Paths.Pair(pair);
        Directory.CreateDirectory(dir);
        foreach (var f in files.EnumerateObject())
        {
            var target = Path.Combine(dir, f.Name);
            var packed = target + ".gz";
            await FetchAsync($"{baseUrl}/{f.Value.GetProperty("path").GetString()}", packed, null,
                $"Модель перекладу {pair}", status, ct);
            await using (var gz = new GZipStream(File.OpenRead(packed), CompressionMode.Decompress))
            await using (var output = File.Create(target))
                await gz.CopyToAsync(output, ct);
            File.Delete(packed);
            if (f.Value.TryGetProperty("uncompressedHash", out var hash)) Verify(target, hash.GetString()!);
        }
        File.WriteAllText(Path.Combine(dir, "ready"), "");
    }

    /// <summary>Завантажує файл із докачуванням після обриву і перевіркою SHA-256.</summary>
    static async Task FetchAsync(string url, string target, string? hash, string title, Action<string> status, CancellationToken ct)
    {
        var part = target + ".part";
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var have = File.Exists(part) ? new FileInfo(part).Length : 0;
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                if (have > 0) request.Headers.Range = new RangeHeaderValue(have, null);
                using var response = await Http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
                if (response.StatusCode != HttpStatusCode.RequestedRangeNotSatisfiable)
                {
                    response.EnsureSuccessStatusCode();
                    if (response.StatusCode != HttpStatusCode.PartialContent) have = 0;
                    var total = have + (response.Content.Headers.ContentLength ?? 0);
                    await using var input = await response.Content.ReadAsStreamAsync(ct);
                    await using var output = new FileStream(part, have > 0 ? FileMode.Append : FileMode.Create);
                    var buffer = new byte[1 << 16];
                    var shown = DateTime.MinValue;
                    while (true)
                    {
                        using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);
                        stall.CancelAfter(TimeSpan.FromSeconds(60));
                        var n = await input.ReadAsync(buffer, stall.Token);
                        if (n == 0) break;
                        await output.WriteAsync(buffer.AsMemory(0, n), ct);
                        have += n;
                        if (DateTime.UtcNow - shown > TimeSpan.FromMilliseconds(300))
                        {
                            shown = DateTime.UtcNow;
                            status(total > 0
                                ? $"{title}: {have / 1e6:0} з {total / 1e6:0} МБ"
                                : $"{title}: {have / 1e6:0} МБ");
                        }
                    }
                    if (total > 0 && have < total) throw new IOException("З'єднання обірвалося");
                }
                if (hash is not null) Verify(part, hash);
                File.Move(part, target, true);
                return;
            }
            catch (Exception e) when (attempt < 5 && !ct.IsCancellationRequested)
            {
                Log.Write($"download {url}: {e.Message}");
                status($"{title}: повторна спроба {attempt + 1} з 5…");
                await Task.Delay(TimeSpan.FromSeconds(2 * attempt), ct);
            }
        }
    }

    static void Verify(string file, string expected)
    {
        using var stream = File.OpenRead(file);
        var actual = Convert.ToHexStringLower(SHA256.HashData(stream));
        if (actual == expected) return;
        stream.Close();
        File.Delete(file);
        throw new IOException("Файл пошкоджено під час завантаження: " + Path.GetFileName(file));
    }
}
