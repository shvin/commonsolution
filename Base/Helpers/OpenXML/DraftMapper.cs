using CS.Base.Domain.OpenXML.Dto;
using CS.Base.Domain.OpenXML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.OpenXML
{
    public static class DraftMapper
    {
        public static DraftDocumentVersionDto MapToVersionDto(
            List<DocumentNode> nodes,
            string versionId,
            int versionNumber,
            string createdBy)
        {
            var dto = new DraftDocumentVersionDto
            {
                VersionId = versionId,
                VersionNumber = versionNumber,
                CreatedBy = createdBy,
                CreatedAtUtc = DateTime.UtcNow
            };

            var flat = Flatten(nodes);

            dto.Nodes = flat.Select(n => new DraftDocumentNodeDto
            {
                NodeId = n.Id.ToString(),
                ParentNodeId = n.ParentId?.ToString(),
                OrderIndex = n.OrderIndex,
                Level = n.Level,
                NodeNumber = n.NodeNumber,
                Heading = n.HeadingText,
                PlainText = n.FullText,
                OpenXmlFragment = BuildFragment(n),
                IsClause = n.Level <= 2 || n.NodeNumber != null
            }).ToList();

            return dto;
        }

        private static List<DocumentNode> Flatten(List<DocumentNode> nodes)
        {
            var result = new List<DocumentNode>();

            foreach (var node in nodes)
            {
                result.Add(node);

                if (node.Children != null && node.Children.Count > 0)
                    result.AddRange(Flatten(node.Children));
            }

            return result;
        }
        private static string BuildFragment(DocumentNode node)
        {
            var fragments = new List<string>();

            if (node.HeadingElement != null)
                fragments.Add(node.HeadingElement.OuterXml);

            if (node.ContentElements != null && node.ContentElements.Any())
            {
                fragments.AddRange(
                    node.ContentElements
                        .Where(e => e != null)
                        .Select(e => e.OuterXml)
                );
            }

            return string.Join("", fragments);
        }
    }
}
