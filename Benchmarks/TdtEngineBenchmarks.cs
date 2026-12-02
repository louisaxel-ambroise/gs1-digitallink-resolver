using BenchmarkDotNet.Attributes;
using DigitalLinkToolkit.Conversion;
using DigitalLinkToolkit.Conversion.Validation;
using DigitalLinkToolkit.Translation;
using DigitalLinkToolkit.Translation.Model.EPCs;

namespace Benchmarks;

[MemoryDiagnoser]
public class TdtEngineBenchmarks
{
    private TdTEngine? Engine;

    [GlobalSetup]
    public void Setup()
    {
        var tdtEngineBuilder = new TdtEngineBuilder();

        tdtEngineBuilder = Directory.GetFiles("DefinitionFiles", "*.json").Aggregate(tdtEngineBuilder, (builder, file) => builder.AddDefinitionFile(file));
        tdtEngineBuilder = Directory.GetFiles("Tables", "*.json").Aggregate(tdtEngineBuilder, (builder, file) => builder.AddTableFile(file));

        CompanyPrefix.Initialize("gcpprefixformatlist.xml");
        ApplicationIdentifiers.Initialize("ApplicationIdentifiers.json", new() { PropertyNameCaseInsensitive = true });

        var eng = tdtEngineBuilder.BuildEngine();
        Engine = tdtEngineBuilder.BuildEngine();
    }

    [Benchmark]
    public string? Uri2Binary() => Engine?.Translate("https://id.goto.it.com/01/05414195535264/22/13AC1/10/120505/21/456456?linkType=linkset", "gcplength=10;dataToggle=1;filter=1", LevelType.Binary);

    [Benchmark]
    public string? Binary2Uri() => Engine?.Translate("11110111100100000101010000010100000110010101010100110101001001100100100001100110100011010101101100110100011010101101100010001010000101011000101100111000001100001101100010001000010000110011000101100100110000011010101100000110101", "gcplength=10;uriStem=https://test.com", LevelType.Gs1_Digital_Link);

}