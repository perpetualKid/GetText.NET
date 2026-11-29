using System;
using System.Globalization;
using GetText.Loaders;
using Xunit;

namespace GetText.PluralCompile.Tests
{
    public class MoCompilingPluralLoaderTest
    {
        [Fact]
        public void HeaderRuleIsCompiledAndDoesNotCarryOverToTheNextLoad()
        {
            var loader = new ParsedMoCompilingPluralLoader();
            var culture = new CultureInfo("en-US");
            var first = new Catalog(culture);
            var file = new MoFile(new Version(0, 0));
            file.Headers.Add("Plural-Forms", "nplurals=3; plural=2;");

            loader.LoadParsed(file, first);

            Assert.IsType<CompiledPluralRule>(first.PluralRule);
            Assert.Equal(2, first.PluralRule.Evaluate(2));

            var second = new Catalog(culture);
            loader.LoadParsed(new MoFile(new Version(0, 0)), second);

            Assert.Equal(2, second.PluralRule.NumPlurals);
            Assert.Equal(1, second.PluralRule.Evaluate(2));
        }

        private sealed class ParsedMoCompilingPluralLoader : MoCompilingPluralLoader
        {
            public ParsedMoCompilingPluralLoader() : base("unused.mo") { }

            public void LoadParsed(MoFile file, Catalog catalog) => Load(file, catalog);
        }
    }
}