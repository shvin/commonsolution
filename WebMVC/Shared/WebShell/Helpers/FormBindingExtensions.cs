using CS.WebMVC.Shared.UI.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace CS.WebMVC.Shared.UI.Helpers
{
    public static class FormBindingExtensions
    {
        public static void BindValues(this FormDefinition form)
        {
            if (form.DataModel == null)
                return;

            var dataType = form.DataModel.GetType();

            foreach (var section in form.Sections)
            {
                foreach (var row in section.Rows)
                {
                    foreach (var col in row.Columns)
                    {
                        foreach (var field in col.Fields)
                        {
                            var prop = dataType.GetProperty(field.Name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                            if (prop != null)
                            {
                                var value = prop.GetValue(form.DataModel);
                                if (value != null)
                                    field.Value = value.ToString();
                            }
                        }
                    }
                }
            }
        }
    }
}
