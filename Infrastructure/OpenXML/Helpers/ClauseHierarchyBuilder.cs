using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Interfaces.OpenXML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenXML.Helpers
{
    public class ClauseHierarchyBuilder : IClauseTreeBuilder
    {
        public List<Clause> BuildTree(List<Clause> flat)
        {
            var root = new List<Clause>();
            var stack = new Stack<Clause>();

            foreach (var clause in flat)
            {
                while (stack.Count > 0 && stack.Peek().Level >= clause.Level)
                    stack.Pop();

                if (stack.Count == 0)
                    root.Add(clause);
                else
                    stack.Peek().Children.Add(clause);

                stack.Push(clause);
            }

            return root;
        }
    }
}
