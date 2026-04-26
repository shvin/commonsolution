using CS.Base.Domain.SaaS;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Helpers.Tabulator
{
    public static class TabulatorColumnBuilder
    {
        public static object[] Build(AdminEntityMetadata meta)
        {
            return meta.Fields
                .Where(f => !f.Hidden)
                .Select(f => new
                {
                    title = f.Label,
                    field = ToCamelCase(f.Property),

                    // ✅ null → no editor
                    /*editor = f.ReadOnly ? null : MapEditor(f.InputType),*/

                    formatter = MapFormatter(f.Formatter),

                    sorter = f.Formatter == "date" ? "datetime" : "string"
                })
                .ToArray();
        }
        private static string MapEditor(string inputType) => inputType switch
        {
            "checkbox" => "tickCross",
            "date" => "input",
            _ => "input"
        };
        private static string ToCamelCase(string value)
        {
            if (string.IsNullOrEmpty(value))
                return value;

            return char.ToLowerInvariant(value[0]) + value.Substring(1);
        }
        private static object? MapFormatter(string? formatter)
        {
            return formatter switch
            {
                "date" => new RawJs(
                    "function(cell){ return cleanDate(cell.getValue()); }"
                ),
                _ => null
            };
        }

    }
    public sealed class RawJs
    {
        public string Script { get; }
        public RawJs(string script) => Script = script;
    }
}
