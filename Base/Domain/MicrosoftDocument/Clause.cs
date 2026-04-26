using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.MicrosoftDocument
{
    public class Clause
    {
        public string Number { get; set; }
        public string Text { get; set; }
        public int Level { get; set; }

        public List<Clause> Children { get; set; } = new();
    }
}
