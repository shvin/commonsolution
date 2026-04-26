using CS.Base.Enums;
using CS.Base.Interfaces.DocumentPreProcessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentPreProcessing.Factory
{
    public class DocumentPreProcessorFactory : IDocumentPreProcessorFactory
    {
        private readonly IReadOnlyList<IDocumentPreProcessor> _processors;

        public DocumentPreProcessorFactory(IEnumerable<IDocumentPreProcessor> processors)
        {
            _processors = processors.ToList();
        }

        public IDocumentPreProcessor Get(DocumentType documentType)
        {
            var processor = _processors
                .FirstOrDefault(p => p.CanHandle(documentType));

            if (processor == null)
            {
                throw new InvalidOperationException(
                    $"No document pre-processor registered for type '{documentType}'.");
            }

            return processor;
        }
    }
}
