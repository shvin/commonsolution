using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Interfaces.OpenXML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenXML.Helpers
{
    public class LLMClauseRefiner : IClauseRefiner
    {
        public async Task RefineAsync(List<Clause> clauses)
        {
            foreach (var clause in clauses)
            {
                if (clause.Text.Length > 800)
                {
                    // send to LLM for segmentation
                    // example placeholder
                    clause.Text = await CallLLM(clause.Text);
                }

                await RefineAsync(clause.Children);
            }
        }

        async Task<string> CallLLM(string text)
        {
            await Task.Delay(10);
            return text;
        }
    }
}
