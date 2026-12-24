using DigitalLinkToolkit.Translation;

namespace DigitalLinkToolkit.Tests.Translation;

[TestClass]
public class ParametersTests
{
    [TestMethod]
    public void ShouldParseCorrectly()
    {
        var parameters = new Parameters(";gcplength=10");

        Assert.IsTrue(parameters.TryGetValue("gcplength", out var result));
        Assert.AreEqual("10", result);
    }

    [TestMethod]
    public void ShouldParseValuesMatchingExactly()
    {
        var parameters = new Parameters(";gcplength=10");

        Assert.IsFalse(parameters.TryGetValue("length", out var result));
    }
}
