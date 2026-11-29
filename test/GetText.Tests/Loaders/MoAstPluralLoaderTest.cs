using System.Globalization;
using System.IO;
using Xunit;
using GetText.Loaders;
using GetText.Plural;
using GetText.Plural.Ast;
using System;
using System.Collections.Generic;

namespace GetText.Tests.Loaders
{
    public class MoAstPluralLoaderTest
	{
		private string localesDir;

		public MoAstPluralLoaderTest()
		{
			this.localesDir = Path.Combine(Directory.GetCurrentDirectory(), Path.Combine("TestResources", "locales"));
		}

		[Theory]
		[InlineData(null, 2, 1)]
		[InlineData("nplurals=4; plural=3;", 4, 3)]
		public void HeaderRuleDoesNotReplaceConfiguredRuleForNextLoad(string configured, int expectedCount, int expectedIndex)
		{
			var loader = new ParsedMoLoader(new AstPluralRuleGenerator(configured));
			var culture = new CultureInfo("en-US");
			var first = new Catalog(culture);
			var file = new MoFile(new Version(0, 0));
			file.Headers.Add("Plural-Forms", "nplurals=3; plural=2;");
			loader.LoadParsed(file, first);
			Assert.Equal(2, first.PluralRule.Evaluate(2));

			var second = new Catalog(culture);
			loader.LoadParsed(new MoFile(new Version(0, 0)), second);
			Assert.Equal(expectedCount, second.PluralRule.NumPlurals);
			Assert.Equal(expectedIndex, second.PluralRule.Evaluate(2));
		}

		[Fact]
		public void InvalidRuleLeavesCatalogAndConfiguredRuleUnchanged()
		{
			var generator = new AstPluralRuleGenerator("nplurals=3; plural=2;");
			var loader = new ParsedMoLoader(generator);
			var culture = new CultureInfo("en-US");
			var formatProvider = new CultureInfo("de-DE");
			var catalog = new Catalog(culture) { FormatProvider = formatProvider };
			var originalRule = catalog.PluralRule;
			catalog.Translations.Add("existing", new[] { "original" });
			var file = new MoFile(new Version(0, 0));
			file.Headers.Add("Language", "fr-FR");
			file.Headers.Add("Plural-Forms", "nplurals=2; plural=(n;");
			file.Translations.Add("new", new[] { "translated" });

			Assert.Throws<ParserException>(() => loader.LoadParsed(file, catalog));
			Assert.Same(culture, catalog.CultureInfo);
			Assert.Same(formatProvider, catalog.FormatProvider);
			Assert.Same(originalRule, catalog.PluralRule);
			Assert.Equal("existing", Assert.Single(catalog.Translations).Key);
			Assert.Equal(2, generator.CreateRule(culture).Evaluate(2));
		}

		private sealed class ParsedMoLoader : MoLoader
		{
			public ParsedMoLoader(IPluralRuleGenerator generator) : base("unused.mo", generator) { }

			public void LoadParsed(MoFile file, Catalog catalog) => Load(file, catalog);
		}

		public static IEnumerable<object[]> GetTestAstPluralRuleGeneratorData()
		{
			yield return new object[] { 1, "1 минута" };
			yield return new object[] { 2, "2 минуты" };
			yield return new object[] { 3, "3 минуты" };
			yield return new object[] { 4, "4 минуты" };
			yield return new object[] { 5, "5 минут" };
			yield return new object[] { 6, "6 минут" };
			yield return new object[] { 7, "7 минут" };
			yield return new object[] { 8, "8 минут" };
			yield return new object[] { 9, "9 минут" };
			yield return new object[] { 10, "10 минут" };
			yield return new object[] { 11, "11 минут" };
			yield return new object[] { 21, "21 минута" };
			yield return new object[] { 22, "22 минуты" };
			yield return new object[] { 25, "25 минут" };
			yield return new object[] { 101, "101 минута" };
		}

		[Fact]
		public void TestAstPluralRuleGenerator()
		{
			using (var stream = File.OpenRead(Path.Combine(localesDir, Path.Combine("ru_RU", "Test.mo"))))
			{
				var ignoredConflictingCulture = new CultureInfo("en-US");
				var t = new Catalog(new MoAstPluralLoader(stream), ignoredConflictingCulture);

				foreach (object[] mapping in GetTestAstPluralRuleGeneratorData())
				{
					Assert.Equal((string)mapping[1], t.GetPluralString("{0} minute", "{0} minutes", (int)mapping[0], (int)mapping[0]));
				}
			}
		}
	}
}
