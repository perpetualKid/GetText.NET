using System;
using Xunit;
using GetText.Plural;

namespace GetText.Tests.Plural
{
    public class AstPluralRuleGeneratorTest
	{

		[Fact]
		public void ParseNumPluralsTest()
		{
			Assert.Equal(9, AstPluralRuleGenerator.ParseNumPlurals("nplurals=9; plural=n"));
		}

		[Fact]
		public void ParsePluralFormulaTextTest()
		{
			var formulaString = "n%10==1 && n%100!=11 ? 0 : n%10>=2 && n%10<=4 && (n%100<10 || n%100>=20) ? 1 : 2";
			Assert.Equal(formulaString, AstPluralRuleGenerator.ParsePluralFormulaText("nplurals=9; plural=" + formulaString));
		}

		[Fact]
		public void ParsesAssignmentsWithWhitespaceAndEitherOrder()
		{
			const string header = " Plural \t= n == 1 ? 0 : 1;\r\n NPLURALS = 2 ";
			Assert.Equal(2, AstPluralRuleGenerator.ParseNumPlurals(header));
			Assert.Equal("n == 1 ? 0 : 1", AstPluralRuleGenerator.ParsePluralFormulaText(header));
		}

		[Theory]
		[InlineData("nplurals=2garbage; plural=n != 1;")]
		[InlineData("xnplurals=2; plural=n != 1;")]
		[InlineData("nplurals=0; plural=n != 1;")]
		[InlineData("nplurals=2147483648; plural=n != 1;")]
		[InlineData("nplurals=2; nplurals=3; plural=n != 1;")]
		public void RejectsInvalidPluralCountAssignments(string header)
		{
			Assert.Throws<FormatException>(() => AstPluralRuleGenerator.ParseNumPlurals(header));
		}

		[Theory]
		[InlineData("nplurals=2; xplural=n != 1;")]
		[InlineData("nplurals=2; plural= ;")]
		[InlineData("nplurals=2; plural=n\0garbage;")]
		[InlineData("nplurals=2; plural=n != 1; plural=0;")]
		public void RejectsInvalidPluralFormulaAssignments(string header)
		{
			Assert.Throws<FormatException>(() => AstPluralRuleGenerator.ParsePluralFormulaText(header));
		}
	}
}
