using System;
using System.Globalization;
using GetText.Plural;
using Xunit;

namespace GetText.Tests
{
	public class CatalogTest
	{

		#region GetString

		[Fact]
		public void TestGetString()
		{
			var t = new Catalog();
			t.Translations.Add("key1", new[] { "value1" });
			t.Translations.Add("key2", new[] { "value2" });
			t.Translations.Add("key3", new[] { "value3plural1", "value3plural2" });
			t.Translations.Add("", new[] { "emptyIdValue" });

			Assert.Equal("value1", t.GetString("key1"));
			Assert.Equal("value2", t.GetString("key2"));
			Assert.Equal("value3plural1", t.GetString("key3"));
			Assert.Equal("notFoundKey2", t.GetString("notFoundKey2"));
			Assert.Equal("", t.GetString(""));
		}

		[Fact]
		public void TestGetFormattableString()
		{
			var t = new Catalog();
			t.Translations.Add("key1", new[] { "value1" });
			t.Translations.Add("key{0}", new[] { "value{0}" });
			t.Translations.Add("key3", new[] { "value3plural1", "value3plural2" });
			t.Translations.Add("", new[] { "emptyIdValue" });

			Assert.Equal("value1", t.GetString($"key1"));
			Assert.Equal("value2", t.GetString($"key{2}"));
			Assert.Equal("", t.GetString(""));
		}

		[Fact]
		public void TestGetStringFormat()
		{
			var t = new Catalog();

			Assert.Equal("Foo bar", t.GetString("Foo {0}", "bar"));
			Assert.Equal("Foo bar baz", t.GetString("Foo {0} {1}", "bar", "baz"));
			Assert.Equal("Foo 1 2", t.GetString("Foo {0} {1}", 1, 2));
		}

		[Fact]
		public void TestGetFormattableStringFormat()
		{
			var t = new Catalog();

			Assert.Equal("Foo bar", t.GetString($"Foo {"bar"}"));
			Assert.Equal("Foo bar baz", t.GetString($"Foo {"bar"} {"baz"}"));
			Assert.Equal("Foo 1 2", t.GetString($"Foo {1} {2}"));
		}

		[Fact]
		public void TestGetStringFormatCulture()
		{
			var catalogEn = new Catalog(new CultureInfo("en-US"));
			var catalogRu = new Catalog(new CultureInfo("ru-RU"));

			Assert.Equal("Foo 1.23", catalogEn.GetString("Foo {0}", 1.23));
			Assert.Equal("Foo 1,23", catalogRu.GetString("Foo {0}", 1.23));
		}

		[Fact]
		public void TestGetFormattableStringFormatCulture()
		{
			var catalogEn = new Catalog(new CultureInfo("en-US"));
			var catalogRu = new Catalog(new CultureInfo("ru-RU"));

			Assert.Equal("Foo 1.23", catalogEn.GetString($"Foo {1.23}"));
			Assert.Equal("Foo 1,23", catalogRu.GetString($"Foo {1.23}"));
		}

		#endregion

		#region GetPluralString

		[Theory]
		[InlineData(1, "item")]
		[InlineData(2, "items")]
		public void MissingPluralTranslationDoesNotEvaluateCatalogRule(long count, string expected)
		{
			var catalog = new Catalog(new CultureInfo("en-US"))
			{
				PluralRule = new PluralRule(2, _ => throw new InvalidOperationException())
			};
			catalog.Translations.Add("empty", Array.Empty<string>());

			Assert.Equal(expected, catalog.GetPluralStringDefault("missing", "item", "items", count));
			Assert.Equal(expected, catalog.GetPluralStringDefault("empty", "item", "items", count));
		}

		[Fact]
		public void ExistingPluralTranslationStillRejectsInvalidIndex()
		{
			var catalog = new Catalog(new CultureInfo("en-US")) { PluralRule = new PluralRule(2, _ => 2) };
			catalog.Translations.Add("item", new[] { "translated item", "translated items" });

			Assert.Throws<IndexOutOfRangeException>(() => catalog.GetPluralStringDefault("item", "item", "items", 2));
		}

		[Fact]
		public void TestGetPluralString()
		{
			var t = new Catalog(new CultureInfo("en-US"));
			t.Translations.Add("key1", new[] {"value1"});
			t.Translations.Add("key2plural1", new[] {"value2plural1", "value2plural2"});

			Assert.Equal("value2plural1", t.GetPluralString("key2plural1", "key2plural2", 1));
			Assert.Equal("value1", t.GetPluralString("key1", "key1", 1));
			Assert.Equal("key1plural", t.GetPluralString("key1", "key1plural", 2));

			Assert.Equal("key3singular", t.GetPluralString("key3singular", "key3plural", 1));
			Assert.Equal("key3plural", t.GetPluralString("key3singular", "key3plural", 2));
		}

		[Fact]
		public void TestGetPluralStringFormat()
		{
			var t = new Catalog(new CultureInfo("en-US"));

			Assert.Equal("You have 1 apple", t.GetPluralString("You have {0} apple", "You have {0} apples", 1, 1));
			Assert.Equal("You have 2 apples", t.GetPluralString("You have {0} apple", "You have {0} apples", 2, 2));
			Assert.Equal("You have 0 apples", t.GetPluralString("You have {0} apple", "You have {0} apples", 0, 0));

			Assert.Equal("You have 1 apple", t.GetPluralString("{0} have {1} apple", "{0} have {1} apples", 1, "You", 1));
			Assert.Equal("You have 2 apples", t.GetPluralString("{0} have {1} apple", "{0} have {1} apples", 2, "You", 2));
			Assert.Equal("You have 0 apples", t.GetPluralString("{0} have {1} apple", "{0} have {1} apples", 0, "You", 0));
		}

		[Fact]
		public void TestGetPluralStringInternational()
		{
			var t = new Catalog(new CultureInfo("ru-RU"));
			t.Translations.Add("You have {0} apple", new[] { "У Вас {0} яблоко", "У Вас {0} яблока", "У Вас {0} яблок" });

			Assert.Equal("У Вас 1 яблоко", t.GetPluralString("You have {0} apple", "You have {0} apples", 1, 1));
			Assert.Equal("У Вас 2 яблока", t.GetPluralString("You have {0} apple", "You have {0} apples", 2, 2));
			Assert.Equal("У Вас 3 яблока", t.GetPluralString("You have {0} apple", "You have {0} apples", 3, 3));
			Assert.Equal("У Вас 4 яблока", t.GetPluralString("You have {0} apple", "You have {0} apples", 4, 4));
			Assert.Equal("У Вас 5 яблок", t.GetPluralString("You have {0} apple", "You have {0} apples", 5, 5));
			Assert.Equal("У Вас 6 яблок", t.GetPluralString("You have {0} apple", "You have {0} apples", 6, 6));
			Assert.Equal("У Вас 11 яблок", t.GetPluralString("You have {0} apple", "You have {0} apples", 11, 11));
			Assert.Equal("У Вас 21 яблоко", t.GetPluralString("You have {0} apple", "You have {0} apples", 21, 21));

			Assert.Equal("He has 5 apples", t.GetPluralString("He has {0} apple", "He has {0} apples", 5, 5));
		}

		[Fact]
		public void TestGetPluralStringFormatCulture()
		{
			var catalogEn = new Catalog(new CultureInfo("en-US"));
			var catalogRu = new Catalog(new CultureInfo("ru-RU"));

			Assert.Equal("Foo 1.23", catalogEn.GetPluralString("Foo {0}", "Foo {0}", (long)1.23, 1.23));
			Assert.Equal("Foo 1,23", catalogRu.GetPluralString("Foo {0}", "Foo {0}", (long)1.23, 1.23));
		}

		#endregion

		#region GetParticularString

		[Fact]
		public void TestGetParticularString()
		{
			var t = new Catalog();
			t.Translations.Add("key1", new[] { "value1" });
			t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key1", new[] { "value2" });
			t.Translations.Add("context2" + Catalog.CONTEXTGLUE + "key1", new[] { "value3" });

			Assert.Equal("value1", t.GetString("key1"));
			Assert.Equal("value2", t.GetParticularString("context1", "key1"));
			Assert.Equal("value3", t.GetParticularString($"context{2}", "key1"));
			Assert.Equal("key1", t.GetParticularString("context3", "key1"));
		}

		[Fact]
		public void TestGetParticularFormattableString()
		{
			var t = new Catalog();
			t.Translations.Add("key{0}", new[] { "value0_{0}" });
			t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key{0}", new[] { "value1_{0}" });
			t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key2", new[] { "value1_2" });
			t.Translations.Add("context2" + Catalog.CONTEXTGLUE + "key1", new[] { "value2" });

			Assert.Equal("value0_1", t.GetString($"key{1}"));
			Assert.Equal("value1_1", t.GetParticularString("context1", $"key{1}"));
			Assert.Equal("value1_2", t.GetParticularString($"context{1}", $"key{2}"));
			Assert.Equal("value1_2", t.GetParticularString($"context{1}", $"key2"));
			Assert.Equal("key1", t.GetParticularString("context3", "key1"));
		}

		[Fact]
		public void TestGetParticularStringFormat()
		{
			var t = new Catalog();

			Assert.Equal("Foo bar", t.GetParticularString("context", "Foo {0}", "bar"));
			Assert.Equal("Foo bar baz", t.GetParticularString("context", "Foo {0} {1}", "bar", "baz"));
		}

		[Fact]
		public void TestGetParticularFormattableStringFormat()
		{
			var t = new Catalog();

			Assert.Equal("Foo bar", t.GetParticularString("context", $"Foo {"bar"}"));
			Assert.Equal("Foo bar baz", t.GetParticularString("context", $"Foo {"bar"} {"baz"}"));
		}

		[Fact]
		public void TestGetParticularStringFormatCulture()
		{
			var catalogEn = new Catalog(new CultureInfo("en-US"));
			var catalogRu = new Catalog(new CultureInfo("ru-RU"));

			Assert.Equal("Foo 1.23", catalogEn.GetParticularString("context", "Foo {0}", 1.23));
			Assert.Equal("Foo 1,23", catalogRu.GetParticularString("context", "Foo {0}", 1.23));
		}

		[Fact]
		public void TestGetParticularFormattableStringFormatCulture()
		{
			var catalogEn = new Catalog(new CultureInfo("en-US"));
			var catalogRu = new Catalog(new CultureInfo("ru-RU"));

			Assert.Equal("Foo 1.23", catalogEn.GetParticularString("context", $"Foo {1.23}"));
			Assert.Equal("Foo 1,23", catalogRu.GetParticularString("context", $"Foo {1.23}"));
		}

		[Fact]
		public void TestGetParticularStringFormatProvider()
		{
			var t = new Catalog(new CultureInfo("en-US")) { FormatProvider = new CultureInfo("ru-RU") };

			Assert.Equal("Foo 1,23", t.GetString("Foo {0}", 1.23));
			Assert.Equal("Foo 1,23", t.GetParticularString("context", "Foo {0}", 1.23));
		}
		#endregion

		#region GetParticularPluralString

		[Fact]
		public void TestGetParticularPluralString()
		{
			var t = new Catalog(new CultureInfo("en-US"));
			t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key1-1", new[] { "value1-1", "value1-2" });
			t.Translations.Add("context2" + Catalog.CONTEXTGLUE + "key1-1", new[] { "value2-1", "value2-2" });

			Assert.Equal("value1-1", t.GetParticularPluralString("context1", "key1-1", "key1-2", 1));
			Assert.Equal("value1-2", t.GetParticularPluralString("context1", "key1-1", "key1-2", 2));
			Assert.Equal("value2-1", t.GetParticularPluralString("context2", "key1-1", "key1-2", 1));
			Assert.Equal("key1-1", t.GetParticularPluralString("context3", "key1-1", "key1-2", 1));
		}

		[Fact]
		public void TestGetParticularPluralFormattableString()
		{
			var t = new Catalog(new CultureInfo("en-US"));
			t.Translations.Add("context1" + Catalog.CONTEXTGLUE + "key{0}-1", new[] { "value{0}-1", "value{0}-2" });
			t.Translations.Add("context2" + Catalog.CONTEXTGLUE + "key{0}-1", new[] { "value2-1", "value2-2" });

			Assert.Equal("value1-1", t.GetParticularPluralString("context1", $"key{1}-1", $"key{1}-2", 1));
			Assert.Equal("value1-2", t.GetParticularPluralString("context1", $"key{1}-1", $"key{1}-2", 2));
			Assert.Equal("value0-2", t.GetParticularPluralString("context1", $"key{1}-1", $"key{0}-2", 2));
			Assert.Equal("value2-1", t.GetParticularPluralString("context2", $"key{1}-1", $"key{1}-2", 1));
			Assert.Equal("value2-2", t.GetParticularPluralString("context2", $"key{1}-1", $"key{1}-2", 2));
			Assert.Equal("key1-1", t.GetParticularPluralString("context3", $"key1-1", $"key1-2", 1));
			Assert.Equal("key1-1", t.GetParticularPluralString("context3", $"key{1}-1", $"key1-2", 1));
			Assert.Equal("key1-2", t.GetParticularPluralString("context3", $"key1-1", $"key{1}-2", 2));
		}

		[Fact]
		public void TestGetParticularPluralStringFormat()
		{
			var t = new Catalog(new CultureInfo("en-US"));

			Assert.Equal("Foo bar", t.GetParticularPluralString("context", "Foo {0}", "Bar {0}", 1, "bar"));
			Assert.Equal("Bar bar", t.GetParticularPluralString("context", "Foo {0}", "Bar {0}", 2, "bar"));
			Assert.Equal("Foo bar baz", t.GetParticularPluralString("context", "Foo {0} {1}", "Bar {0} {1}", 1, "bar", "baz"));
			Assert.Equal("Bar bar baz", t.GetParticularPluralString("context", "Foo {0} {1}", "Bar {0} {1}", 2, "bar", "baz"));
		}

		[Fact]
		public void TestGetParticularPluralFormattableStringFormat()
		{
			var t = new Catalog(new CultureInfo("en-US"));

			Assert.Equal("Foo bar", t.GetParticularPluralString("context", $"Foo {"bar"}", $"Bar {"bar"}", 1));
			Assert.Equal("Bar bar", t.GetParticularPluralString("context", $"Foo {"bar"}", $"Bar {"bar"}", 2));
			Assert.Equal("Foo bar baz", t.GetParticularPluralString("context", $"Foo {"bar"} {"baz"}", $"Bar {"bar"} {"baz"}", 1));
			Assert.Equal("Bar bar baz", t.GetParticularPluralString("context", $"Foo {"bar"} {"baz"}", $"Bar {"bar"} {"baz"}", 2));
		}

		[Fact]
		public void TestGetParticularPluralStringFormatCulture()
		{
			var catalogEn = new Catalog(new CultureInfo("en-US"));
			var catalogRu = new Catalog(new CultureInfo("ru-RU"));

			Assert.Equal("Foo 1.23", catalogEn.GetParticularPluralString("context", "Foo {0}", "Foo {0}", (long)1.23, 1.23));
			Assert.Equal("Foo 1,23", catalogRu.GetParticularPluralString("context", "Foo {0}", "Foo {0}", (long)1.23, 1.23));
		}

		[Fact]
		public void TestGetParticularPluralFormattableStringFormatCulture()
		{
			var catalogEn = new Catalog(new CultureInfo("en-US"));
			var catalogRu = new Catalog(new CultureInfo("ru-RU"));

			Assert.Equal("Bar 1.23", catalogEn.GetParticularPluralString("context", $"Bar {1.23}", $"Foo {1.23}", 1));
			Assert.Equal("Foo 1,23", catalogRu.GetParticularPluralString("context", $"Bar {1.23}", $"Foo {1.23}", 2));
		}

		[Fact]
		public void TestGetParticularPluralStringFormatsCount()
		{
			var t = new Catalog(new CultureInfo("en-US"));
			t.Translations.Add("context" + Catalog.CONTEXTGLUE + "{0} apple", new[] { "{0} red apple", "{0} red apples" });

			Assert.Equal("2 apples", t.GetPluralString("{0} apple", "{0} apples", 2));
			Assert.Equal("1 red apple", t.GetParticularPluralString("context", "{0} apple", "{0} apples", 1));
			Assert.Equal("2 red apples", t.GetParticularPluralString("context", "{0} apple", "{0} apples", 2));
			Assert.Equal("2 apples", t.GetParticularPluralString("other", "{0} apple", "{0} apples", 2));
		}

		#endregion

		#region *Default methods

		[Fact]
		public void TestProtectedGetString()
		{
			var t = new Catalog();
			t.Translations.Add("key1", new[] { "value1" });

			Assert.Equal("value1", t.GetStringDefault("key1", null));
			Assert.Null(t.GetStringDefault("key2", null));
			Assert.Equal("defaultMessage", t.GetStringDefault("key2", "defaultMessage"));
		}

		[Fact]
		public void TestProtectedGetPluralString()
		{
			var t = new Catalog(new CultureInfo("en-US"));
			t.Translations.Add("key1", new[] { "value1" });

			Assert.Equal("value1", t.GetPluralStringDefault("key1", "defaultSingular", "defaultPlural", 1));
			Assert.Equal("defaultPlural", t.GetPluralStringDefault("key1", "defaultSingular", "defaultPlural", 2));
			Assert.Equal("defaultSingular", t.GetPluralStringDefault("key2", "defaultSingular", "defaultPlural", 1));
			Assert.Equal("defaultPlural", t.GetPluralStringDefault("key2", "defaultSingular", "defaultPlural", 2));
		}

		[Fact]
		public void TestProtectedGetTranslations()
		{
			var t = new Catalog();
			t.Translations.Add("key1", new[] { "value1" });
			t.Translations.Add("key2", new[] { "value2" });
			t.Translations.Add("key3", new[] { "value3plural1", "value3plural2" });

			Assert.Equal(new[] { "value1" }, t.TryGetTranslations("key1"));
			Assert.Equal(new[] { "value2" }, t.TryGetTranslations("key2"));
			Assert.Equal(new[] { "value3plural1", "value3plural2" }, t.TryGetTranslations("key3"));
			Assert.Null(t.TryGetTranslations("key4"));
		}

		#endregion
	}
}