using System.Collections.Generic;
using System.Text;
using System.IO;
using Xunit;
using GetText.Loaders;

namespace GetText.Tests.Loaders
{
    public class MoFileParserTest
    {
        private string localesDir;

        public MoFileParserTest()
        {
            this.localesDir = Path.Combine(Directory.GetCurrentDirectory(), Path.Combine("TestResources", "locales"));
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        }

        [Fact]
        public void TestParsing()
        {
            using (var stream = File.OpenRead(Path.Combine(localesDir, Path.Combine("ru_RU", "Test.mo"))))
            {
                var parser = new MoFileParser();
                var parsedFile = parser.Parse(stream);
                TestLoadedTranslation(parsedFile.Translations);
            }
        }

        [Fact]
        public void TestBigEndianParsing()
        {
            using (var stream = File.OpenRead(Path.Combine(localesDir, Path.Combine("ru_RU", "Test_BigEndian.mo"))))
            {
                var parser = new MoFileParser();
                var parsedFile = parser.Parse(stream);
                TestLoadedTranslation(parsedFile.Translations);
            }
        }

        [Fact]
        public void TestAutoEncoding()
        {
            using (var stream = File.OpenRead(Path.Combine(localesDir, Path.Combine("ru_RU", "Test_KOI8-R.mo"))))
            {
                var parser = new MoFileParser();
                var parsedFile = parser.Parse(stream);
                TestLoadedTranslation(parsedFile.Translations);
            }
        }

        [Fact]
        public void TestManualEncoding()
        {
            using (var stream = File.OpenRead(Path.Combine(localesDir, Path.Combine("ru_RU", "Test_KOI8-R.mo"))))
            {
                var parser = new MoFileParser(Encoding.GetEncoding("KOI8-R"), false);
                var parsedFile = parser.Parse(stream);
                TestLoadedTranslation(parsedFile.Translations);
            }
        }

        [Theory]
        [InlineData("text/plain; charset=\"KOI8-R\"", "KOI8-R")]
        [InlineData("text/plain; charset = \"KOI8-R\" ", "KOI8-R")]
        [InlineData("text/plain; charset=ANSI_X3.4-1968", "us-ascii")]
        [InlineData("text/plain; charset=KOI8-R", "KOI8-R")]
        [InlineData("text/plain; charset=KOI8-R(comment)", "KOI8-R")]
        public void TestAutoEncodingCharsetValue(string contentType, string encodingName)
        {
            Encoding encoding = Encoding.GetEncoding(encodingName);
            string translation = encodingName == "us-ascii" ? "test" : "тест";
            using (var stream = new MemoryStream(BuildMoFile(encoding, "Content-Type: " + contentType + "\n", translation)))
            {
                var parser = new MoFileParser();
                var parsedFile = parser.Parse(stream);
                Assert.Equal(encoding.WebName, parsedFile.Encoding.WebName);
                Assert.Equal(new[] { translation }, parsedFile.Translations["test"]);
            }
        }

        [Fact]
        public void TestDuplicateHeaderNames()
        {
            string header = "Content-Type: text/plain; charset=UTF-8\n" +
                "Language: ru\n" +
                "Plural-Forms: nplurals=3; plural=(n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2);\n" +
                "language: de\n" +
                "X-Generator: Poedit 3.4\n" +
                "X-Generator: Weblate 5.0\n";
            using (var stream = new MemoryStream(BuildMoFile(Encoding.UTF8, header, "тест")))
            {
                var parser = new MoFileParser();
                var parsedFile = parser.Parse(stream);
                Assert.Equal("ru", parsedFile.Headers["Language"]);
                Assert.Equal("Poedit 3.4", parsedFile.Headers["X-Generator"]);
                Assert.Equal(new[] { "тест" }, parsedFile.Translations["test"]);
            }
        }

        private static byte[] BuildMoFile(Encoding encoding, string header, string translation)
        {
            byte[][] originals = { new byte[0], Encoding.ASCII.GetBytes("test") };
            byte[][] translations = { encoding.GetBytes(header), encoding.GetBytes(translation) };
            int count = originals.Length;
            int stringsOffset = 28 + count * 16;

            using (var stream = new MemoryStream())
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(0x950412de);
                writer.Write(0);
                writer.Write(count);
                writer.Write(28);
                writer.Write(28 + count * 8);
                writer.Write(0);
                writer.Write(stringsOffset);

                int offset = stringsOffset;
                foreach (byte[][] table in new[] { originals, translations })
                {
                    foreach (byte[] value in table)
                    {
                        writer.Write(value.Length);
                        writer.Write(offset);
                        offset += value.Length + 1;
                    }
                }
                foreach (byte[][] table in new[] { originals, translations })
                {
                    foreach (byte[] value in table)
                    {
                        writer.Write(value);
                        writer.Write((byte)0);
                    }
                }
                writer.Flush();
                return stream.ToArray();
            }
        }

        private static void TestLoadedTranslation(IDictionary<string, string[]> dict)
        {
            Assert.Equal(new[] { "тест" }, dict["test"]);
            Assert.Equal(new[] { "тест2" }, dict["test2"]);
            Assert.Equal(new[] { "{0} минута", "{0} минуты", "{0} минут" }, dict["{0} minute"]);
            Assert.Equal(new[] { "тест3контекст1" }, dict["context1" + Catalog.CONTEXTGLUE + "test3"]);
            Assert.Equal(new[] { "тест3контекст2" }, dict["context2" + Catalog.CONTEXTGLUE + "test3"]);
        }
    }
}