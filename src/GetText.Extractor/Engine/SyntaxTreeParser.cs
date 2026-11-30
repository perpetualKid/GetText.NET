using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

using GetText.Extractor.Engine.SourceResolver;
using GetText.Extractor.Template;

using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace GetText.Extractor.Engine
{
    internal class SyntaxTreeParser : ParserBase
    {
        private static readonly MetadataReference CoreLibrary = MetadataReference.CreateFromFile(typeof(object).Assembly.Location);
        private readonly IList<FileInfo> sources;

        public SyntaxTreeParser(CatalogTemplate catalog, IList<FileInfo> sources, bool unixStyle, bool verbose, Aliases aliases) :
            base(catalog, unixStyle, verbose, aliases)
        {
            this.sources = sources;
            catalog.Header.ProjectIdVersion = Path.GetFileNameWithoutExtension(catalog.FileName);
        }

        public override async Task Parse()
        {
            await Parallel.ForEachAsync(sources, async (fileInfo, token) =>
            {
                DirectorySourceResolver sourceResolver = new DirectorySourceResolver(fileInfo);
                ConcurrentBag<SyntaxTree> trees = new ConcurrentBag<SyntaxTree>();
                await Parallel.ForEachAsync(sourceResolver.GetInput(), token, async (fileName, token) =>
                {
                    using (StreamReader reader = File.OpenText(fileName))
                    {
                        string sourceCode = await reader.ReadToEndAsync(token).ConfigureAwait(false);
                        trees.Add(CSharpSyntaxTree.ParseText(sourceCode, path: fileName, cancellationToken: token));
                    }
                }).ConfigureAwait(false);

                CSharpCompilation compilation = CSharpCompilation.Create("GetText.Extraction", trees, new[] { CoreLibrary },
                    new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
                await Parallel.ForEachAsync(compilation.SyntaxTrees, token, (tree, token) =>
                {
                    GetStrings(tree, compilation, token);
                    Interlocked.Increment(ref Counter);
                    return ValueTask.CompletedTask;
                }).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
    }
}
