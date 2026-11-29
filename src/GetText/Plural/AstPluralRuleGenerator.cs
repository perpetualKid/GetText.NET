using System;
using System.Globalization;

using GetText.Plural.Ast;

namespace GetText.Plural
{
    /// <summary>
    /// Plural rule generator that can parse a string that contains a plural rule and generate an AstPluralRule from it.
    /// </summary>
    public class AstPluralRuleGenerator : DefaultPluralRuleGenerator, IPluralRuleTextParser
    {
        private static readonly char[] FieldSeparators = { ';', '\r', '\n' };

        /// <summary>
        /// Gets a plural rule text.
        /// </summary>
        protected string PluralRuleText { get; private set; }

        /// <summary>
        /// An instance of the <see cref="AstTokenParser"/> class that will be used to parse a plural rule string into an abstract syntax tree.
        /// </summary>
        public AstTokenParser Parser { get; protected set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="AstPluralRuleGenerator"/> class with no plural rule text using default AstTokenParser.
        /// </summary>
        public AstPluralRuleGenerator()
            : this(new AstTokenParser())
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AstPluralRuleGenerator"/> class with no plural rule text using given AstTokenParser.
        /// </summary>
        public AstPluralRuleGenerator(AstTokenParser parser)
        {
            Parser = parser;
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AstPluralRuleGenerator"/> class using default AstTokenParser and sets a plural rule text.
        /// </summary>
        /// <param name="pluralRuleText"></param>
        public AstPluralRuleGenerator(string pluralRuleText)
            : this()
        {
            SetPluralRuleText(pluralRuleText);
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="AstPluralRuleGenerator"/> class using given AstTokenParser and sets a plural rule text.
        /// </summary>
        /// <param name="pluralRuleText"></param>
        /// <param name="parser"></param>
        public AstPluralRuleGenerator(string pluralRuleText, AstTokenParser parser)
            : this(parser)
        {
            SetPluralRuleText(pluralRuleText);
        }

        /// <summary>
        /// Sets a plural rule text representation that needs to be parsed.
        /// </summary>
        /// <param name="pluralRuleText">Plural rule text representation.</param>
        public void SetPluralRuleText(string pluralRuleText)
        {
            PluralRuleText = pluralRuleText;
        }

        internal IPluralRule CreateRuleForHeader(CultureInfo cultureInfo, string pluralForms)
        {
            // Keep the configured rule and honor overrides of CreateRule, including the compiler.
            string configuredRule = PluralRuleText;
            try
            {
                PluralRuleText = pluralForms;
                return CreateRule(cultureInfo);
            }
            finally
            {
                PluralRuleText = configuredRule;
            }
        }

        /// <summary>
        /// Creates a plural rule for given culture.
        /// </summary>
        /// <param name="cultureInfo"></param>
        /// <returns></returns>
        public override IPluralRule CreateRule(CultureInfo cultureInfo)
        {
            if (PluralRuleText != null)
            {
                int numPlurals = ParseNumPlurals(PluralRuleText);
                string plural = ParsePluralFormulaText(PluralRuleText);
                Token astRoot = Parser.Parse(plural);

                return new AstPluralRule(numPlurals, astRoot);
            }

            return base.CreateRule(cultureInfo);
        }

        /// <summary>
        /// Parses the positive integer value of the 'nplurals' assignment from the plural rule text.
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static int ParseNumPlurals(string input)
        {
            string value = GetAssignmentValue(input, "nplurals");
            if (!int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out int numPlurals) || numPlurals <= 0)
                throw new FormatException("The 'nplurals' parameter must be a positive integer.");

            return numPlurals;
        }

        /// <summary>
        /// Extracts the non-empty 'plural' assignment from the plural rule text, without parsing the expression.
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public static string ParsePluralFormulaText(string input)
        {
            return GetAssignmentValue(input, "plural");
        }

        private static string GetAssignmentValue(string input, string name)
        {
            if (input == null)
                throw new ArgumentNullException(nameof(input));

            string value = null;
            foreach (string field in input.Split(FieldSeparators))
            {
                int equals = field.IndexOf('=');
                if (equals < 0 || !string.Equals(field.Substring(0, equals).Trim(), name, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (value != null)
                    throw new FormatException($"Duplicate '{name}' parameter in the plural rule text.");

                value = field.Substring(equals + 1).Trim();
            }

            if (string.IsNullOrEmpty(value) || value.IndexOf('\0') >= 0)
                throw new FormatException($"Failed to parse '{name}' parameter from the plural rule text: invalid format.");

            return value;
        }
    }
}