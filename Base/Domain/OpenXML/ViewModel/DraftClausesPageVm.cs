using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.OpenXML.ViewModel
{
    public class DraftClausesPageVm
    {
        public string DraftPublicId { get; set; }
        public List<ClauseListItemVm> Clauses { get; set; } = new();
    }
}
