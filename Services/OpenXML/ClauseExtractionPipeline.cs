using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Interfaces.OpenXML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.OpenXML
{
    public class ClauseExtractionPipeline
    {
        private readonly IDocumentParser _parser;
        private readonly IClauseDetector _detector;
        private readonly IClauseTreeBuilder _treeBuilder;
        private readonly INumberingNormalizer _normalizer;
        private readonly IClauseRefiner _refiner;

        public ClauseExtractionPipeline(
            IDocumentParser parser,
            IClauseDetector detector,
            IClauseTreeBuilder treeBuilder,
            INumberingNormalizer normalizer,
            IClauseRefiner refiner)
        {
            _parser = parser;
            _detector = detector;
            _treeBuilder = treeBuilder;
            _normalizer = normalizer;
            _refiner = refiner;
        }

        public async Task<List<Clause>> Process(string docPath)
        {
            var paragraphs = _parser.ParseParagraphs(docPath);

            var clauses = _detector.DetectClauses(paragraphs);

            var tree = _treeBuilder.BuildTree(clauses);

            _normalizer.Normalize(tree);

            await _refiner.RefineAsync(tree);

            return tree;
        }
    }
}
