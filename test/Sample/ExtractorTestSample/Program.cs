using System.Diagnostics;
using System.Drawing;
using System.Runtime.CompilerServices;

using GetText;

[assembly: InternalsVisibleTo("GetText.Extractor.Tests")]

namespace ExtractorTestSample
{
    // this code is not intendend to do anything useful, but serves as test input for GetText.Extractor tests only.
    // be careful when changing anything such as adding or removing lines, as line numbers are used to map test results,
    // but are hardcoded in GetText.Extractor.Tests.Engine.ParserTests.cs
    internal class Program
    {
        internal static void Main(string[] args)
        {
            Debug.Assert(LineNumberCheck() == 18, "Tested Start line number");

            Catalog catalog = CatalogManager.Catalog;
            
            catalog.GetString("Simple literal string");//Expected: line 22 : "Simple literal string"
            catalog.GetString("Simple literal string with param {0}", 123456);//Expected: line 23 : "Simple literal string with param"
            catalog.GetString($"Simple interpolated string", 123456);//Expected: line 24 : "Simple interpolated string"
            catalog.GetString($"Simple {123456} interpolated string");//Expected: line 25 : "Simple {0} interpolated string"
            catalog.GetString($"{1} and {2} params interpolated string");//Expected: line 26 : "{0} and {1} params interpolated string"
            catalog.GetString($"Nested interpolated string {"Literal string"} literal param");//Expected: line 27 : "Nested interpolated string {0} literal param"
            catalog.GetString($"0 - Nested interpolated string {catalog.GetString("1 - Literal string")} param");//Expected: line 28 : "0 - Nested interpolated string {0} param", "1 - Literal string"
            catalog.GetString($"0 - Another nested interpolated string with {catalog.GetString("1 - one literal string")} and {catalog.GetString("2 - another literal string")} param");//Expected: line 29 : "0 - Another nested interpolated string with {0} and {1} param", "1 - one literal string", "2 - another literal string"
            catalog.GetString($"0 - Triple nested {catalog.GetString($"1 - double nested {catalog.GetString($"2 - single nested {catalog.GetString("3 - Inner literal string")}")}")}");//Expected: line 30 : "0 - Triple nested {0}", "1 - double nested {0}", "2 - single nested {0}", "3 - Inner literal string"
            catalog.GetString($"Simple" + " concatenation");//Expected: line 31 : "Simple concatenation"
            catalog.GetString($"first part" + " and " + "another part");//Expected: line 32 : "first part and another part"
            //Test case to cover issue #44 https://github.com/perpetualKid/GetText.NET/issues/44
            string Specifier = "Specifier";
            catalog.GetString($"{Specifier}login {"username".Color(Color.White)} {"password".Color(Color.Green)} - Logs in using your username and password.");//Expected: line 35 : "{0}login {1} {2} - Logs in using your username and password."
            Debug.Assert(LineNumberCheck() == 36, "Tested End line number");
        }

        internal static void InterpolationClauses(Catalog catalog)
        {
            catalog.GetString($"Aligned {123456, 10} value");//Expected: line 41 : "Aligned {0,10} value"
            catalog.GetString($"Aligned {123456 , -10:N2} value");//Expected: line 42 : "Aligned {0,-10:N2} value"
            catalog.GetString($"Outer {catalog.GetString($"inner {123456,10:N2}")} value");//Expected: line 43 : "Outer {0} value", "inner {0,10:N2}"
        }

        private static int LineNumberCheck([System.Runtime.CompilerServices.CallerLineNumber] int lineNumber = 0)
        {
            return lineNumber;
        }

        internal static void ConstantAlignments(Catalog catalog)
        {
            const short width = 8;
            catalog.GetString($"Constant alignment hex: {123,0xA}");
            catalog.GetString($"Constant alignment expression: {123, -(width + 2):N2}");
            catalog.GetString($"Constant alignment other file: {123,AlignmentWidths.Standard}");
            catalog.GetString($"Constant alignment zero: {123,width - 8:N2}");
            catalog.GetString($"Constant alignment conversion: {123,width}");
        }
    }

    static class StringExtension
    {
        public static string Color(this string value, Color color)
        {
            return value;
        }
    }
}