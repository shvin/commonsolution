using CS.Base.Domain.MicrosoftDocument.Word;
using CS.Base.Domain.OpenXML.ViewModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.OpenXML
{
    public class DocumentUiTreeBuilder
    {
        public List<DocumentTreeNode> BuildTree(DocumentModel model)
        {
            var rootNodes = new List<DocumentTreeNode>();

            // We use stacks to keep track of the current hierarchy levels
            DocumentTreeNode currentHeading = null;
            DocumentTreeNode currentListItem = null;

            foreach (var block in model.Blocks)
            {
                if (block is HeadingBlock hb)
                {
                    var node = new DocumentTreeNode
                    {
                        Id = hb.Id,
                        Type = "Heading",
                        Text = hb.Text,
                        ParagraphIndex = -1 // Assuming headings don't have indexes yet
                    };

                    // Headings usually go at the root level (or you can nest H2 under H1 with a deeper stack)
                    rootNodes.Add(node);

                    currentHeading = node;
                    currentListItem = null; // Reset list context under a new heading
                }
                else if (block is ListBlock lb)
                {
                    foreach (var item in lb.Items)
                    {
                        var node = new DocumentTreeNode
                        {
                            Id = item.Id,
                            Type = "ListItem",
                            Prefix = item.Metadata?.Prefix,
                            Text = item.Text,
                            ParagraphIndex = item.ParagraphIndex
                        };

                        // Note: For true multi-level list nesting (1.1 under 1), you'd look at item.Level.
                        // For simplicity, we attach it to the current Heading.
                        if (currentHeading != null)
                            currentHeading.Children.Add(node);
                        else
                            rootNodes.Add(node);

                        // Update the active list item so subsequent paragraphs go inside it
                        currentListItem = node;
                    }
                }
                else if (block is ParagraphBlock pb)
                {
                    var node = new DocumentTreeNode
                    {
                        Id = pb.Id,
                        Type = "Paragraph",
                        Text = pb.Text,
                        ParagraphIndex = pb.ParagraphIndex
                    };

                    // The Magic: Where does this paragraph belong?
                    if (currentListItem != null)
                    {
                        // It came right after a list item (like your Definitions after 1.1.)
                        currentListItem.Children.Add(node);
                    }
                    else if (currentHeading != null)
                    {
                        // It came after a heading but not inside a list
                        currentHeading.Children.Add(node);
                    }
                    else
                    {
                        // Loose paragraph at the very top of the document
                        rootNodes.Add(node);
                    }
                }
            }

            return rootNodes;
        }
    }
}
