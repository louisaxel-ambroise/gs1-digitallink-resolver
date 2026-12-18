namespace DigitalLinkToolkit.Translation;

public class Parameters(string input)
{
    private readonly Dictionary<string, string> _parameters = [];
    private readonly Dictionary<string, string> _aidc = [];

    public bool ContainsKey(string key)
    {
        if (_parameters.ContainsKey(key)) return true;
        
        var parsed = Parse(key);

        if(!string.IsNullOrEmpty(parsed))
        {
            _parameters[key] = parsed;
            return true;
        }

        return false;
    }

    public bool TryGetValue(string key, out string value)
    {
        if(!_parameters.TryGetValue(key, out var stored))
        {
            stored = Parse(key);
        }

        value = stored ?? string.Empty;

        return !string.IsNullOrEmpty(stored);
    }

    public string Get(string key) => _parameters[key];
    public void Set(string key, string result) => _parameters[key] = result;
    public void SetAidc(string key, string result) => _aidc[key] = result;
    public IReadOnlyDictionary<string, string> GetAidc() => _aidc;
    public bool TryGetAidc(string qualifier, out string? value) => _aidc.TryGetValue(qualifier, out value);

    private string? Parse(string key)
    {
        var position = input.AsSpan().IndexOf(';' + key + '=');
        if (position < 0) return null;

        var start = position + key.Length + 2;
        var end = input.IndexOf(';', start);
        if (end < 0)
        {
            end = input.Length;
        }

        var value = input[start..end];

        return value;
    }
}