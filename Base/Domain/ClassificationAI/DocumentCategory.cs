using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.ClassificationAI
{
    public class DocumentCategory
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Icon { get; set; }
        public string Description { get; set; }
        public List<string> Examples { get; set; }
        public List<string> KeyTraits { get; set; }
    }
}
