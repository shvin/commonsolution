namespace LegalCoPilot.Models
{
    public class DocumentTreeNodeVm
    {
        public string NodeId { get; set; }
        public int ParagraphIndex { get; set; }
        public string Type { get; set; } // "Heading", "List", "Para"
        public string Prefix { get; set; }
        public string DisplayText { get; set; }
        public string FullText { get; set; }

        // 🔥 This is the magic property that holds the nested items!
        public List<DocumentTreeNodeVm> Children { get; set; } = new List<DocumentTreeNodeVm>();
    }
}
