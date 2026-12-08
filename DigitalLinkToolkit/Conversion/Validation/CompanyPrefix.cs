using System.Xml;

namespace DigitalLinkToolkit.Conversion.Validation;

public sealed class CompanyPrefix
{
    public bool Validate(string input)
    {
        var gcpLength = GetCompanyPrefixLength(input);

        return gcpLength >= 0 && input.Length >= gcpLength; 
    }

    public int GetCompanyPrefixLength(string value)
    {
        var current = _root;

        for (var i = 0; i < 12 && i < value.Length && !current.IsLeaf; i++)
        {
            current = current[value[i]];
        }

        return current.Length;
    }

    private readonly Node _root = Node.Default;

    private void SetPrefix(string prefix, int length)
    {
        var current = _root;

        for (var i = 0; i < prefix.Length - 1; i++)
        {
            if (current[prefix[i]].IsLeaf)
            {
                current[prefix[i]] = Node.Default;
            }

            current = current[prefix[i]];
        }

        current[prefix[^1]] = length;
    }

    public static CompanyPrefix Initialize(string fileName)
    {
        using var fileReader = File.OpenRead(fileName);

        return Initialize(fileReader);
    }

    internal static CompanyPrefix Initialize(Stream gcpList)
    {
        var instance = new CompanyPrefix();
        using var reader = XmlReader.Create(gcpList, settings);

        while (reader.ReadToFollowing("entry"))
        {
            var prefix = reader.GetAttribute("prefix") ?? string.Empty;
            var length = int.Parse(reader.GetAttribute("gcpLength") ?? "-1");

            instance.SetPrefix(prefix, length);
        }

        return instance;
    }
     
    private static readonly XmlReaderSettings settings = new()
    {
        IgnoreComments = true,
        IgnoreWhitespace = true,
        CloseInput = true
    };

    private sealed record Node
    {
        private readonly Node[]? _children;
        public int Length { get; private set; } = -1;

        private Node(Node[] children) => _children = children;
        private Node(int length) => Length = length;

        public bool IsLeaf => _children is null;

        public Node this[char index]
        {
            get
            {
                EnsureInRange(index);

                return _children?[index - '0'] ?? _values[0];
            }
            set
            {
                EnsureInRange(index);

                _children![index - '0'] = value;
            }
        }

        public static Node Default => new(new Node[10]);

        public static implicit operator Node(int value) => _values[value + 1];

        private static readonly Node[] _values = [.. Enumerable.Range(-1, 14).Select(x => new Node(x))];

        private static void EnsureInRange(char value)
        {
            if (value is < '0' or > '9')
            {
                throw new ArgumentOutOfRangeException(nameof(value));
            }
        }
    }
}