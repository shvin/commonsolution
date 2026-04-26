using CS.Base.Domain.MicrosoftDocument.Word;
using LegalCoPilot.Models;

namespace LegalCoPilot.Helpers
{
    public static class DocumentTree
    {
        public static List<DocumentTreeNodeVm> Build(DocumentModel model)
        {
            var rootNodes = new List<DocumentTreeNodeVm>();
            DocumentTreeNodeVm currentHeading = null;
            DocumentTreeNodeVm currentListItem = null;

            foreach (var block in model.Blocks)
            {
                if (block is HeadingBlock hb)
                {
                    var node = new DocumentTreeNodeVm
                    {
                        NodeId = hb.Id,
                        ParagraphIndex = -1,
                        Type = "Heading",
                        DisplayText = hb.Text,
                        FullText = hb.Text
                    };
                    rootNodes.Add(node);
                    currentHeading = node;
                    currentListItem = null; // Reset list context
                }
                else if (block is ListBlock lb)
                {
                    foreach (var item in lb.Items)
                    {
                        string prefix = item.Metadata?.Prefix != null ? item.Metadata.Prefix + " " : "";
                        var node = new DocumentTreeNodeVm
                        {
                            NodeId = item.Id,
                            ParagraphIndex = item.ParagraphIndex,
                            Type = "List",
                            Prefix = prefix,
                            // Truncate snippet for sidebar
                            DisplayText = Truncate($"{prefix}{item.Text}", 50),
                            FullText = item.Text
                        };

                        if (currentHeading != null) currentHeading.Children.Add(node);
                        else rootNodes.Add(node);

                        currentListItem = node;
                    }
                }
                else if (block is ParagraphBlock pb)
                {
                    var node = new DocumentTreeNodeVm
                    {
                        NodeId = pb.Id,
                        ParagraphIndex = pb.ParagraphIndex,
                        Type = "Para",
                        DisplayText = Truncate(pb.Text, 50),
                        FullText = pb.Text
                    };

                    // Nest under list item, or heading, or root
                    if (currentListItem != null) currentListItem.Children.Add(node);
                    else if (currentHeading != null) currentHeading.Children.Add(node);
                    else rootNodes.Add(node);
                }
            }
            return rootNodes;
        }
        static string Truncate(string text, int max)
        {
            if (string.IsNullOrWhiteSpace(text)) return "(Empty)";
            text = text.Replace("\r", " ").Replace("\n", " ");
            return text.Length <= max ? text : text.Substring(0, max) + "...";
        }
    }
}
