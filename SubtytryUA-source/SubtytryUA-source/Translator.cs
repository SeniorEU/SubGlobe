using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace SubtytryUA;

/// <summary>Керує окремим процесом engine/translate.js, який перекладає текст локально.</summary>
public sealed class Translator : IDisposable
{
    readonly Process _process;
    readonly string[] _chain;
    int _id;

    public Translator(string language, string target)
    {
        _chain = Languages.Chain(language, target);
        var utf8 = new UTF8Encoding(false);
        _process = new Process
        {
            StartInfo = new ProcessStartInfo(Paths.Node)
            {
                ArgumentList = { Path.Combine(AppContext.BaseDirectory, "engine", "translate.js") },
                RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true,
                StandardInputEncoding = utf8, StandardOutputEncoding = utf8, StandardErrorEncoding = utf8,
                UseShellExecute = false, CreateNoWindow = true,
            },
        };
        _process.ErrorDataReceived += (_, e) => { if (!string.IsNullOrEmpty(e.Data)) Log.Write("mt: " + e.Data); };
        _process.Start();
        _process.BeginErrorReadLine();
        try
        {
            Read(0);
            foreach (var pair in _chain) Ask(new { id = ++_id, cmd = "load", pair, dir = Paths.Pair(pair) });
        }
        catch { Dispose(); throw; }
    }

    public string Translate(string text)
    {
        if (_chain.Length == 0 || string.IsNullOrWhiteSpace(text)) return text;
        return Ask(new { id = ++_id, cmd = "translate", pairs = _chain, text }) ?? "";
    }

    string? Ask(object request)
    {
        _process.StandardInput.Write(JsonSerializer.Serialize(request) + "\n");
        _process.StandardInput.Flush();
        return Read(_id);
    }

    string? Read(int id)
    {
        while (true)
        {
            var line = _process.StandardOutput.ReadLine() ?? throw new IOException(Texts.EngineStopped);
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            if (root.GetProperty("id").GetInt32() != id) continue;
            if (!root.GetProperty("ok").GetBoolean())
                throw new InvalidOperationException(root.GetProperty("error").GetString());
            return root.TryGetProperty("text", out var t) ? t.GetString() : null;
        }
    }

    public void Dispose()
    {
        try { if (!_process.HasExited) _process.Kill(); } catch (InvalidOperationException) { }
        _process.Dispose();
    }
}
