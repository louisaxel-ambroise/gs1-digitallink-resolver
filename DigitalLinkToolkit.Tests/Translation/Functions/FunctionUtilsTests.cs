using DigitalLinkToolkit.Translation;
using DigitalLinkToolkit.Translation.Functions;
using DigitalLinkToolkit.Translation.Model.EPCs;

namespace DigitalLinkToolkit.Tests.Translation.Functions;

public static class FunctionUtilsTests
{
    #region SUBSTR

    [TestClass]
    public class SUBSTR
    {
        [TestMethod]
        [DataRow("ThisIsMyValue", "SUBSTR", new[] { "value", "0", "4" }, "This")]
        [DataRow("ThisIsMyValue", "SUBSTR", new[] { "value", "4", "2" }, "Is")]
        [DataRow("ThisIsMyValue", "SUBSTR", new[] { "value", "6" }, "MyValue")]
        public void ShouldWork(string value, string name, string[] arguments, string expected)
        {
            var function = new Function { Name = name, Arguments = arguments };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", value);
            var result = FunctionUtils.Execute(function, parameters);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        [DataRow("ThisIsMyValue", "SUBSTR", new string[0])]
        [DataRow("ThisIsMyValue", "SUBSTR", new[] { "value", "0", "4", "5" })]
        public void ShouldThrowWhenInvalidArgumentLength(string value, string name, string[] arguments)
        {
            var function = new Function { Name = name, Arguments = arguments };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", value);
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }

        [TestMethod]
        public void ShouldThrowWhenParameterDoesNotExist()
        {
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", "test");
            var function = new Function { Name = "SUBSTR", Arguments = ["unknownValue", "0", "4"] };
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }
    }

    #endregion

    #region CONCAT

    [TestClass]
    public class CONCAT
    {
        [TestMethod]
        public void ShouldWork()
        {
            var function = new Function { Name = "CONCAT", Arguments = ["value1", "value2"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value1", "value1");
            parameters.Set("value2", "value2");
            var result = FunctionUtils.Execute(function, parameters);

            Assert.AreEqual("value1value2", result);
        }

        [TestMethod]
        public void ShouldThrowWhenParameterDoesNotExist()
        {
            var function = new Function { Name = "CONCAT", Arguments = ["value1", "value3"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value1", "value1");
            parameters.Set("value2", "value2");
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }
    }

    #endregion

    #region LENGTH

    [TestClass]
    public class LENGTH
    {
        [TestMethod]
        [DataRow("Test")]
        [DataRow("ThisIsMyValue")]
        [DataRow("")]
        public void ShouldWork(string value)
        {
            var function = new Function { Name = "LENGTH", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", value);
            var result = FunctionUtils.Execute(function, parameters);

            Assert.AreEqual(value.Length.ToString(), result);
        }

        [TestMethod]
        public void ShouldThrowWhenParameterDoesNotExist()
        {
            var function = new Function { Name = "LENGTH", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value1", "value1");
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }
    }

    #endregion

    #region URLENCODE

    [TestClass]
    public class URLENCODE
    {
        [TestMethod]
        [DataRow("https://test.com/", "https%3A%2F%2Ftest.com%2F")]
        [DataRow("NothingToEncode", "NothingToEncode")]
        [DataRow("", "")]
        public void ShouldWork(string value, string expected)
        {
            var function = new Function { Name = "URLENCODE", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", value);
            var result = FunctionUtils.Execute(function, parameters);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void ShouldThrowWhenParameterDoesNotExist()
        {
            var function = new Function { Name = "URLENCODE", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value1", "value1");
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }
    }

    #endregion

    #region URNENCODE

    [TestClass]
    public class URNENCODE
    {
        [TestMethod]
        [DataRow("https://test.com/", "https%3A%2F%2Ftest.com%2F")]
        [DataRow("NothingToEncode", "NothingToEncode")]
        [DataRow("", "")]
        public void ShouldWork(string value, string expected)
        {
            var function = new Function { Name = "URNENCODE", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", value);
            var result = FunctionUtils.Execute(function, parameters);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void ShouldThrowWhenParameterDoesNotExist()
        {
            var function = new Function { Name = "URNENCODE", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value1", "value1");
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }
    }

    #endregion

    #region URLDECODE

    [TestClass]
    public class URLDECODE
    {
        [TestMethod]
        [DataRow("https%3A%2F%2Ftest.com%2F", "https://test.com/")]
        [DataRow("https://test.com/", "https://test.com/")]
        [DataRow("NothingToEncode", "NothingToEncode")]
        [DataRow("", "")]
        public void ShouldWork(string value, string expected)
        {
            var function = new Function { Name = "URLDECODE", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", value);
            var result = FunctionUtils.Execute(function, parameters);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void ShouldThrowWhenParameterDoesNotExist()
        {
            var function = new Function { Name = "URLDECODE", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value1", "value1");
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }
    }

    #endregion

    #region URNDECODE

    [TestClass]
    public class URNDECODE
    {
        [TestMethod]
        [DataRow("https%3A%2F%2Ftest.com%2F", "https://test.com/")]
        [DataRow("https://test.com/", "https://test.com/")]
        [DataRow("NothingToEncode", "NothingToEncode")]
        [DataRow("", "")]
        public void ShouldWork(string value, string expected)
        {
            var function = new Function { Name = "URNDECODE", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", value);
            var result = FunctionUtils.Execute(function, parameters);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void ShouldThrowWhenParameterDoesNotExist()
        {
            var function = new Function { Name = "URNDECODE", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value1", "value1");
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }
    }

    #endregion

    #region GS1CHECKSUM

    [TestClass]
    public class GS1CHECKSUM
    {
        [TestMethod]
        [DataRow("0123465789", "7")]
        [DataRow("5555555555", "0")]
        [DataRow("000", "0")]
        public void ShouldWork(string value, string expected)
        {
            var function = new Function { Name = "GS1CHECKSUM", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", value);
            var result = FunctionUtils.Execute(function, parameters);

            Assert.AreEqual(expected, result);
        }

        [TestMethod]
        public void ShouldThrowWhenParameterDoesNotExist()
        {
            var function = new Function { Name = "GS1CHECKSUM", Arguments = ["value"] };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value1", "value1");
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }
    }

    #endregion

    #region UnknownFunction

    [TestClass]
    public class UnknownFunction
    {
        [TestMethod]
        [DataRow("DECODE", new[] { "value", "5" })]
        [DataRow("SUP", new[] { "value", "5" })]
        [DataRow("UNKNOWN", new[] { "value" })]
        public void ShouldThrow(string name, string[] arguments)
        {
            var function = new Function { Name = name, Arguments = arguments };
            var parameters = new Parameters(string.Empty);
            parameters.Set("value", "test");
            string act() => FunctionUtils.Execute(function, parameters);

            Assert.Throws<Exception>((Func<string>)act);
        }
    }

    #endregion
}
