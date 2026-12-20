using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using GetText.Extractor.Engine;
using GetText.Extractor.Template;

using Microsoft.CodeAnalysis;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GetText.Extractor.Tests.Engine
{
    [TestClass]
    public class ParserTests
    {
        private string outputFile;
        CatalogTemplate catalog;

        [TestInitialize]
        public async Task Initialize()
        {
            outputFile = Path.GetTempFileName();

            catalog = new CatalogTemplate(outputFile);

            SyntaxTreeParser parser = new SyntaxTreeParser(catalog, new List<FileInfo>()
            {
                new FileInfo(Path.Combine("..","..","..","..","Sample","ExtractorTestSample","ExtractorTestSample.csproj"))
            }, false, false, new Aliases());
            await parser.Parse().ConfigureAwait(false);

            XamlParser xamlParser = new XamlParser(catalog, new List<FileInfo>()
            {
                new FileInfo(Path.Combine("..","..","..","..","Sample","ExtractorTestSample","ExtractorTestSample.csproj"))
            }, false, false, new Aliases());
            await xamlParser.Parse().ConfigureAwait(false);
        }

        [TestCleanup]
        public void Clenaup()
        {
            //no cleanup needed when catalog is not saved 
        }

        [TestMethod]
        public void InputLineNumberCheck()
        {
            ExtractorTestSample.Program.Main(null);
        }

        [TestMethod]
        public void LiteralStringTest() => TestValidity(22, "Simple literal string");

        [TestMethod]
        public void LiteralStringWithParamTest() => TestValidity(23, "Simple literal string with param {0}");

        [TestMethod]
        public void InterpolatedStringNoParamTest() => TestValidity(24, "Simple interpolated string");

        [TestMethod]
        public void InterpolatedStringOneParamTest() => TestValidity(25, "Simple {0} interpolated string");

        [TestMethod]
        public void InterpolatedStringTwoParamTest() => TestValidity(26, "{0} and {1} params interpolated string");

        [TestMethod]
        public void InterpolatedStringNestedLiteralStringTest() => TestValidity(27, "Nested interpolated string {0} literal param");

        [TestMethod]
        public void InterpolatedStringNestedTranslatedStringTest()
        {
            TestValidity(28, "0 - Nested interpolated string {0} param");
            TestValidity(28, "1 - Literal string", 1);
        }

        [TestMethod]
        public void InterpolatedStringTwoNestedTranslatedStringTest()
        {
            TestValidity(29, "0 - Another nested interpolated string with {0} and {1} param");
            TestValidity(29, "1 - one literal string", 1);
            TestValidity(29, "2 - another literal string", 2);
        }

        [TestMethod]
        public void InterpolatedStringTripleNestedTranslatedStringTest()
        {
            TestValidity(30, "0 - Triple nested {0}");
            TestValidity(30, "1 - double nested {0}", 1);
            TestValidity(30, "2 - single nested {0}", 2);
            TestValidity(30, "3 - Inner literal string", 3);
        }

        [TestMethod]
        public void SimpleConcatenatedStringTest() => TestValidity(31, "Simple concatenation");

        [TestMethod]
        public void ConcatenatedStringTest() => TestValidity(32, "first part and another part");

        [TestMethod]
        public void Issue44Test() => TestValidity(35, "{0}login {1} {2} - Logs in using your username and password.");

        [TestMethod]
        public void ConstantAlignmentMatchesRuntimeFormat()
        {
            var runtimeCatalog = new FormatRecordingCatalog();
            ExtractorTestSample.Program.ConstantAlignments(runtimeCatalog);

            string[] extractedIds = catalog.entries.Values.Select(entry => entry.MessageId)
                .Where(id => id.StartsWith("Constant alignment ", StringComparison.Ordinal)).ToArray();

            CollectionAssert.AreEquivalent(runtimeCatalog.Formats, extractedIds);
        }

        [TestMethod]
        public async Task UnresolvedAlignmentKeepsSourceExpressionInMessageId()
        {
            DirectoryInfo source = Directory.CreateTempSubdirectory();
            try
            {
                await File.WriteAllTextAsync(Path.Combine(source.FullName, "Sample.cs"), """
                    class Sample
                    {
                        void Translate(Catalog catalog, int amount)
                        {
                            catalog.GetString($"Amount: {amount, External.Width + 2:N2}");
                        }
                    }
                    """);
                var extracted = new CatalogTemplate(Path.Combine(source.FullName, "messages.pot"));
                var parser = new SyntaxTreeParser(extracted, new[] { new FileInfo(source.FullName) }, false, false, new Aliases());

                await parser.Parse();

                Assert.AreEqual("Amount: {0,External.Width+2:N2}", extracted.entries.Values.Single().MessageId);
            }
            finally
            {
                source.Delete(recursive: true);
            }
        }

        [TestMethod]
        public async Task FormatClauseIsEscapedLikeTheTextInMessageId()
        {
            DirectoryInfo source = Directory.CreateTempSubdirectory();
            try
            {
                await File.WriteAllTextAsync(Path.Combine(source.FullName, "Sample.cs"), """"
                    class Sample
                    {
                        void Translate(Catalog catalog, System.TimeSpan time)
                        {
                            catalog.GetString($"Regular {time:hh\\:mm}");
                            catalog.GetString($@"Verbatim {time:hh\:mm}");
                            catalog.GetString($"""Raw {time:hh\:mm}""");
                            catalog.GetString($"Unicode escape {time:hh\u003Amm}");
                        }
                    }
                    """");
                var extracted = new CatalogTemplate(Path.Combine(source.FullName, "messages.pot"));
                var parser = new SyntaxTreeParser(extracted, new[] { new FileInfo(source.FullName) }, false, false, new Aliases());

                await parser.Parse();

                CollectionAssert.AreEquivalent(new[]
                {
                    @"Regular {0:hh\\:mm}",
                    @"Verbatim {0:hh\\:mm}",
                    @"Raw {0:hh\\:mm}",
                    @"Unicode escape {0:hh:mm}",
                }, extracted.entries.Values.Select(entry => entry.MessageId).ToArray());
            }
            finally
            {
                source.Delete(recursive: true);
            }
        }

        [TestMethod]
        public async Task ControlCharactersAreWrittenAsPoEscapes()
        {
            DirectoryInfo source = Directory.CreateTempSubdirectory();
            try
            {
                await File.WriteAllTextAsync(Path.Combine(source.FullName, "Sample.cs"), """"
                    class Sample
                    {
                        void Translate(Catalog catalog)
                        {
                            catalog.GetString("\u001b[1mBold\u001b[0m");
                            catalog.GetString("Delete\u007f");
                            catalog.GetString("Line\u2028separator");
                            catalog.GetString("Next\u0085line");
                            catalog.GetString(@"Escaped \u0041");
                        }
                    }
                    """");
                var extracted = new CatalogTemplate(Path.Combine(source.FullName, "messages.pot"));
                var parser = new SyntaxTreeParser(extracted, new[] { new FileInfo(source.FullName) }, false, false, new Aliases());

                await parser.Parse();

                CollectionAssert.AreEquivalent(new[]
                {
                    @"\033[1mBold\033[0m",
                    @"Delete\177",
                    "Line\u2028separator",
                    "Next\u0085line",
                    @"Escaped \\u0041",
                }, extracted.entries.Values.Select(entry => entry.MessageId).ToArray());
            }
            finally
            {
                source.Delete(recursive: true);
            }
        }

        private sealed class FormatRecordingCatalog : Catalog
        {
            public List<string> Formats { get; } = new List<string>();

            public override string GetString(FormattableString text)
            {
                Formats.Add(text.Format);
                return text.Format;
            }
        }

        [TestMethod]
        public void InterpolatedStringAlignmentWithSpaceTest() => TestValidity(41, "Aligned {0,10} value");

        [TestMethod]
        public void InterpolatedStringAlignmentAndFormatWithSpacesTest() => TestValidity(42, "Aligned {0,-10:N2} value");

        [TestMethod]
        public void InterpolatedStringNestedAlignmentAndFormatTest()
        {
            TestValidity(43, "inner {0,10:N2}");
            TestValidity(43, "Outer {0} value", 1);
        }

        [TestMethod]
        public void XamlPlainAttributeTextTest() => TestValidity(6, "Plain XAML text");

        [TestMethod]
        public void XamlGettextExtensionTextTest() => TestValidity(7, "Markup extension text");

        [TestMethod]
        public void XamlGettextExtensionContextShortcutTest() => TestContextValidity(8, "Menu", "Contextual menu item");

        [TestMethod]
        public void XamlGettextExtensionNamedContextTest() => TestContextValidity(9, "Named context", "Named text");

        [TestMethod]
        public void XamlGettextExtensionConstructorContextTest() => TestContextValidity(10, "Constructor context", "Constructor text");

        [TestMethod]
        public void XamlGettextExtensionPluralTest() => TestPluralValidity(11, "Singular item", "Plural items");

        [TestMethod]
        public void XamlDirectTextBlockTextTest() => TestValidity(12, "Direct text block text");

        [TestMethod]
        public void XamlDirectRunTextTest() => TestValidity(13, "Direct run text");

        private void TestValidity(int line, string expected, int resultNumber = 0)
        {
            CatalogEntry entry = catalog.entries.Values.Where((entry) => entry.References.Where(reference => reference.EndsWith($":{line}")).Any()).OrderBy(entry => entry.MessageId).Skip(resultNumber).FirstOrDefault();
            Assert.IsNotNull(entry);
            Assert.AreEqual(expected, entry.MessageId);
        }

        private void TestContextValidity(int line, string expectedContext, string expected)
        {
            CatalogEntry entry = catalog.entries.Values.Where((entry) => entry.References.Where(reference => reference.EndsWith($":{line}")).Any()).OrderBy(entry => entry.MessageId).FirstOrDefault();
            Assert.IsNotNull(entry);
            Assert.AreEqual(expectedContext, entry.Context);
            Assert.AreEqual(expected, entry.MessageId);
        }

        private void TestPluralValidity(int line, string expected, string expectedPlural)
        {
            CatalogEntry entry = catalog.entries.Values.Where((entry) => entry.References.Where(reference => reference.EndsWith($":{line}")).Any()).OrderBy(entry => entry.MessageId).FirstOrDefault();
            Assert.IsNotNull(entry);
            Assert.AreEqual(expected, entry.MessageId);
            Assert.AreEqual(expectedPlural, entry.PluralMessageId);
        }
    }
}
