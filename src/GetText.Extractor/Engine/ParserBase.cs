using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

using GetText.Extractor.Template;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace GetText.Extractor.Engine
{
    internal abstract class ParserBase
    {
        //hardcoded as we don't have a reference to GetText.ICatalog in this package
        internal readonly HashSet<string> CatalogMethods;
        internal readonly HashSet<string> GetStringAliases;
        internal readonly HashSet<string> GetParticularStringAliases;
        internal readonly HashSet<string> GetPluralStringAliases;
        internal readonly HashSet<string> GetParticularPluralStringAliases;

        internal static readonly List<string> ControlTextProperties = new List<string>() { "Text", "HeaderText", "ToolTipText", };
        internal static readonly List<string> ControlTextMethods = new List<string>() { "SetToolTip" };
        internal static readonly List<string> DescriptionAttributes = new List<string>() { "Description", "DescriptionAttribute" };

        internal int Counter;

        protected CatalogTemplate catalog;
        protected bool verbose;
        protected bool unixStyle;

        public ParserBase(CatalogTemplate catalog, bool unixStyle, bool verbose, Aliases aliases)
        {
            this.catalog = catalog;
            this.verbose = verbose;
            this.unixStyle = unixStyle;

            GetStringAliases = new List<string>() { "GetString" }.Concat(aliases.GetString ?? Enumerable.Empty<string>()).ToHashSet();
            GetParticularStringAliases = new List<string>() { "GetParticularString" }.Concat(aliases.GetParticularString ?? Enumerable.Empty<string>()).ToHashSet();
            GetPluralStringAliases = new List<string>() { "GetPluralString" }.Concat(aliases.GetPluralString ?? Enumerable.Empty<string>()).ToHashSet();
            GetParticularPluralStringAliases = new List<string>() { "GetParticularPluralString" }.Concat(aliases.GetParticularPluralString ?? Enumerable.Empty<string>()).ToHashSet();
            CatalogMethods = GetStringAliases.Concat(GetParticularStringAliases).Concat(GetPluralStringAliases).Concat(GetParticularPluralStringAliases).ToHashSet();
        }

        public abstract Task Parse();

        protected void GetStrings(SyntaxTree tree, CSharpCompilation compilation, CancellationToken cancellationToken)
        {
            Lazy<SemanticModel> semanticModel = new Lazy<SemanticModel>(() => compilation.GetSemanticModel(tree));
            string ExtractText(CSharpSyntaxNode node) => ExtractTextCore(node, semanticModel, cancellationToken);

            string pathRelative = Path.GetRelativePath(Path.GetDirectoryName(catalog.FileName), tree.FilePath);
            if (this.unixStyle)
                pathRelative = pathRelative.Replace(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string messageId, context, plural;
            string methodName = null;
            bool isFormatString;
            CompilationUnitSyntax root = tree.GetCompilationUnitRoot();
            foreach (InvocationExpressionSyntax item in root.DescendantNodes().OfType<InvocationExpressionSyntax>().
                Where((item) => CatalogMethods.Contains(methodName = ((item.Expression as MemberAccessExpressionSyntax)?.Name as IdentifierNameSyntax)?.Identifier.ValueText)
                || CatalogMethods.Contains(methodName = ((item.Expression as IdentifierNameSyntax)?.Identifier.ValueText))))
            {
                List<ArgumentSyntax> arguments = item.ArgumentList.Arguments.ToList();
                if (GetStringAliases.Contains(methodName) && arguments.Count >= 1)    //first argument is message id
                {
                    messageId = ExtractText(arguments[0]);
                    isFormatString = arguments.Count > 1 || arguments[0].DescendantNodes().OfType<InterpolationSyntax>().Any();
                    catalog.AddOrUpdateEntry(null, messageId, $"{pathRelative}:{arguments[0].GetLocation().GetLineSpan().StartLinePosition.Line + 1}", isFormatString);
                }
                else if (GetParticularStringAliases.Contains(methodName) && arguments.Count >= 2)   //first argument is context, second is message id
                {
                    context = ExtractText(arguments[0]);
                    messageId = ExtractText(arguments[1]);
                    isFormatString = arguments.Count > 2 || arguments[1].DescendantNodes().OfType<InterpolationSyntax>().Any();
                    catalog.AddOrUpdateEntry(context, messageId, $"{pathRelative}:{arguments[1].GetLocation().GetLineSpan().StartLinePosition.Line + 1}", isFormatString);
                }
                else if (GetPluralStringAliases.Contains(methodName) && arguments.Count >= 2)   //first argument is message id, second is plural message
                {
                    messageId = ExtractText(arguments[0]);
                    plural = ExtractText(arguments[1]);
                    isFormatString = arguments.Count > 2 || arguments[0].DescendantNodes().OfType<InterpolationSyntax>().Any() || arguments[1].DescendantNodes().OfType<InterpolationSyntax>().Any();
                    catalog.AddOrUpdateEntry(null, messageId, plural, $"{pathRelative}:{arguments[0].GetLocation().GetLineSpan().StartLinePosition.Line + 1}", isFormatString);
                }
                else if (GetParticularPluralStringAliases.Contains(methodName) && arguments.Count >= 3)   //first argument is context, second is message id, third is plural message
                {
                    context = ExtractText(arguments[0]);
                    messageId = ExtractText(arguments[1]);
                    plural = ExtractText(arguments[2]);
                    isFormatString = arguments.Count > 3 || arguments[1].DescendantNodes().OfType<InterpolationSyntax>().Any() || arguments[2].DescendantNodes().OfType<InterpolationSyntax>().Any();
                    catalog.AddOrUpdateEntry(context, messageId, plural, $"{pathRelative}:{arguments[1].GetLocation().GetLineSpan().StartLinePosition.Line + 1}", isFormatString);
                }
            }
            foreach (AssignmentExpressionSyntax item in root.DescendantNodes().OfType<AssignmentExpressionSyntax>().
                Where((item) => ControlTextProperties.Contains(((item.Left as MemberAccessExpressionSyntax)?.Name as IdentifierNameSyntax)?.Identifier.ValueText)))
            {
                if (item.Right.IsKind(SyntaxKind.InvocationExpression)) //maybe log for verbose output?
                {
                    continue;
                }
                if (item.Right.IsKind(SyntaxKind.ConditionalExpression))
                {
                    ExpressionSyntax whenTrue = (item.Right as ConditionalExpressionSyntax).WhenTrue;
                    messageId = ExtractText(whenTrue);
                    isFormatString = whenTrue.DescendantNodes().OfType<ArgumentSyntax>().Any() || whenTrue.DescendantNodes().OfType<InterpolationSyntax>().Any();
                    catalog.AddOrUpdateEntry(null, messageId, $"{pathRelative}:{whenTrue.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", isFormatString);

                    ExpressionSyntax whenFalse = (item.Right as ConditionalExpressionSyntax).WhenFalse;
                    messageId = ExtractText(whenFalse);
                    isFormatString = whenFalse.DescendantNodes().OfType<ArgumentSyntax>().Any() || whenFalse.DescendantNodes().OfType<InterpolationSyntax>().Any();
                    catalog.AddOrUpdateEntry(null, messageId, $"{pathRelative}:{whenFalse.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", isFormatString);
                }
                else
                {
                    messageId = ExtractText(item.Right);
                    isFormatString = item.Right.DescendantNodes().OfType<InterpolationSyntax>().Any();
                    //this skips the case when Windows Forms Controls still have there default text which is set to the control name (identifier) 
                    if (item.Left.DescendantNodes().OfType<IdentifierNameSyntax>().Reverse().ElementAtOrDefault(1)?.Identifier.ValueText.Equals(messageId, StringComparison.OrdinalIgnoreCase) ?? false)
                        continue;

                    catalog.AddOrUpdateEntry(null, messageId, $"{pathRelative}:{item.Right.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", isFormatString);
                }
            }
            foreach (InvocationExpressionSyntax item in root.DescendantNodes().OfType<InvocationExpressionSyntax>().
                Where((item) => ControlTextMethods.Contains(methodName = ((item.Expression as MemberAccessExpressionSyntax)?.Name as IdentifierNameSyntax)?.Identifier.ValueText)))
            {
                List<ArgumentSyntax> arguments = item.ArgumentList.Arguments.ToList();
                switch (methodName)
                {
                    case "SetToolTip":
                        messageId = ExtractText(arguments[1]);
                        isFormatString = arguments[1].DescendantNodes().OfType<InterpolationSyntax>().Any();
                        catalog.AddOrUpdateEntry(null, messageId, $"{pathRelative}:{arguments[1].GetLocation().GetLineSpan().StartLinePosition.Line + 1}", isFormatString);
                        break;
                }
            }
            foreach (EnumDeclarationSyntax item in root.DescendantNodes().OfType<EnumDeclarationSyntax>().
                Where((item) =>
                    item.DescendantNodes().OfType<AttributeSyntax>().
                    SelectMany((attribute) => attribute.DescendantNodes().OfType<IdentifierNameSyntax>()).
                    Select((identifier) => identifier.Identifier.ValueText).Any((identifier) =>
                    DescriptionAttributes.Contains(identifier))))
            {
                // check if there is a description attribute right on the enum declaration itself
                AttributeSyntax descriptionAttribute = item.ChildNodes().OfType<AttributeListSyntax>().FirstOrDefault()?.Attributes.
                    Where((attribute) => attribute.DescendantNodes().OfType<IdentifierNameSyntax>().
                    Any((identifier) => DescriptionAttributes.Contains(identifier.Identifier.ValueText)))?.FirstOrDefault();
                context = (null != descriptionAttribute) ? ExtractText(descriptionAttribute.ArgumentList) : null;

                foreach (EnumMemberDeclarationSyntax member in item.Members)
                {
                    descriptionAttribute = member.ChildNodes().OfType<AttributeListSyntax>().FirstOrDefault()?.Attributes.
                    Where((attribute) => attribute.DescendantNodes().OfType<IdentifierNameSyntax>().
                    Any((identifier) => DescriptionAttributes.Contains(identifier.Identifier.ValueText)))?.FirstOrDefault();
                    messageId = (null != descriptionAttribute) ? ExtractText(descriptionAttribute.ArgumentList) : null;

                    catalog.AddOrUpdateEntry(context, messageId, $"{pathRelative}:{member.GetLocation().GetLineSpan().StartLinePosition.Line + 1}", false);
                }
            }
        }

        protected static string ToLiteral(string valueTextForCompiler)
        {
            string literal = SymbolDisplay.FormatLiteral(valueTextForCompiler, false);
            if (!literal.Contains("\\u", StringComparison.Ordinal))
                return literal;

            // FormatLiteral writes other control characters and line separators as \uXXXX, which is not a PO escape.
            // Write ASCII control characters as octal escapes and keep the other characters as they are.
            StringBuilder builder = new StringBuilder(literal.Length);
            for (int i = 0; i < literal.Length; i++)
            {
                if (literal[i] != '\\' || i + 1 == literal.Length)
                {
                    builder.Append(literal[i]);
                    continue;
                }
                if (literal[i + 1] == 'u' && i + 6 <= literal.Length &&
                    ushort.TryParse(literal.AsSpan(i + 2, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort code))
                {
                    if (code < 0x80)
                        builder.Append('\\').Append(Convert.ToString(code, 8).PadLeft(3, '0'));
                    else
                        builder.Append((char)code);
                    i += 5;
                }
                else
                {
                    builder.Append(literal, i, 2);
                    i++;
                }
            }
            return builder.ToString();
        }

        private string ExtractTextCore(CSharpSyntaxNode syntaxNode, Lazy<SemanticModel> semanticModel, CancellationToken cancellationToken)
        {
            StringBuilder builder = new StringBuilder();

            void ExtractFromStringNode(CSharpSyntaxNode stringNode)
            {
                int i = 0;
                switch (stringNode.Kind())
                {
                    case SyntaxKind.InterpolatedStringExpression:
                        foreach (InterpolatedStringContentSyntax item in (stringNode as InterpolatedStringExpressionSyntax).Contents)
                        {
                            if (item.Kind() == SyntaxKind.InterpolatedStringText)
                                builder.Append(ToLiteral((item as InterpolatedStringTextSyntax)?.TextToken.ValueText));
                            else if (item.Kind() == SyntaxKind.Interpolation)
                            {
                                InterpolationSyntax interpolation = (InterpolationSyntax)item;
                                string alignment = GetAlignment(interpolation, semanticModel, cancellationToken);
                                string format = interpolation.FormatClause is { } formatClause ? ":" + ToLiteral(formatClause.FormatStringToken.ValueText) : null;
                                builder.Append($"{{{i++}{alignment}{format}}}");
                            }
                            else
                                throw new InvalidDataException(item.Kind().ToString());
                        }
                        break;
                    case SyntaxKind.StringLiteralExpression:
                        builder.Append(ToLiteral((stringNode as LiteralExpressionSyntax).Token.Value?.ToString()));
                        break;
                    case SyntaxKind.AddExpression:
                        builder.Append(ExtractTextCore(stringNode, semanticModel, cancellationToken));
                        break;
                }
            }

            switch (syntaxNode.Kind())
            {
                case SyntaxKind.InterpolatedStringExpression:
                case SyntaxKind.StringLiteralExpression:
                    ExtractFromStringNode(syntaxNode);
                    break;
                case SyntaxKind.AttributeArgumentList:
                    {
                        foreach (AttributeArgumentSyntax argument in (syntaxNode as AttributeArgumentListSyntax).Arguments.
                            Where((argumentNode) => argumentNode.Expression.IsKind(SyntaxKind.InterpolatedStringExpression) || argumentNode.Expression.IsKind(SyntaxKind.StringLiteralExpression) 
                            || argumentNode.Expression.IsKind(SyntaxKind.AddExpression)))
                            {
                            ExtractFromStringNode(argument.Expression);
                        }
                    }
                    break;
                default:
                    foreach (CSharpSyntaxNode stringNode in syntaxNode.DescendantNodes((node) => node == syntaxNode || syntaxNode.Parent == syntaxNode).
                        Where((node) => node.IsKind(SyntaxKind.InterpolatedStringExpression) || node.IsKind(SyntaxKind.StringLiteralExpression) || node.IsKind(SyntaxKind.AddExpression)))
                    {
                        ExtractFromStringNode(stringNode);
                    }
                    break;
            }
            return builder.ToString();
        }

        private string GetAlignment(InterpolationSyntax interpolation, Lazy<SemanticModel> semanticModel, CancellationToken cancellationToken)
        {
            if (interpolation.AlignmentClause is not { } alignment)
                return null;

            if (semanticModel.Value.GetOperation(interpolation, cancellationToken) is IInterpolationOperation operation
                && operation.Alignment?.ConstantValue.Value is int width)
                return "," + width.ToString(CultureInfo.InvariantCulture);

            if (verbose)
            {
                var location = alignment.GetLocation().GetLineSpan();
                Console.Error.WriteLine($"{location.Path}:{location.StartLinePosition.Line + 1}: Could not resolve interpolation alignment '{alignment.Value}'; using source text.");
            }

            return "," + string.Concat(alignment.Value.DescendantTokens().Select(token => token.Text));
        }
    }
}
