using CS.Utilities.EmailTemplates.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Utilities.EmailTemplates.Interfaces
{
    public interface IEmailRenderer
    {
        Task<RenderedEmail> RenderAsync<TModel>(string templateName, TModel model, string locale);
    }
}
