using CS.Base.Domain.MicrosoftDocument;
using CS.Base.Interfaces.OpenXML;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CS.Infra.OpenXML.Helpers
{
    /*public class RegexClauseDetector : IClauseDetector
    {
        static Regex numberClause = new(@"^\d+(\.\d+)*");
        static Regex letterClause = new(@"^\([a-z]\)");
        static Regex romanClause = new(@"^\([ivx]+\)");

        public List<Clause> DetectClauses(List<ParagraphInfo> paragraphs)
        {
            var clauses = new List<Clause>();

            foreach (var p in paragraphs)
            {
                string text = p.Text;

                int level = DetectLevel(text);

                var number = ExtractNumber(text);

                clauses.Add(new Clause
                {
                    Number = number,
                    Text = text,
                    Level = level
                });
            }

            return clauses;
        }

        int DetectLevel(string text)
        {
            if (numberClause.IsMatch(text))
            {
                return text.Count(c => c == '.') + 1;
            }

            if (letterClause.IsMatch(text))
                return 3;

            if (romanClause.IsMatch(text))
                return 4;

            return 1;
        }

        string ExtractNumber(string text)
        {
            var m = numberClause.Match(text);
            return m.Success ? m.Value : null;
        }
    }*/
    /*public class RegexClauseDetector : IClauseDetector
    {
        //static Regex numberClause = new(@"^\d+(\.\d+)*\.?");
        static Regex numberClause = new(@"^\s*(\d+(\.\d+)*)(\.)?\s+");

        public List<Clause> DetectClauses(List<ParagraphInfo> paragraphs)
        {
            var clauses = new List<Clause>();

            foreach (var p in paragraphs)
            {
                var match = numberClause.Match(p.Text);

                string number = match.Success ? match.Groups[1].Value : null;

                string text = match.Success
                    ? p.Text.Substring(match.Length).Trim()
                    : p.Text.Trim();

                int level = GetLevel(number);

                clauses.Add(new Clause
                {
                    Number = number,
                    Text = text,
                    Level = level
                });
            }

            return clauses;
        }

        *//*string ExtractNumber(string text)
        {
            var m = numberClause.Match(text);
            return m.Success ? m.Value.TrimEnd('.') : null;
        }*//*
        string ExtractNumber(string text)
        {
            var m = numberClause.Match(text);
            return m.Success ? m.Groups[1].Value : null;
        }

        *//*string RemoveNumberPrefix(string text, string number)
        {
            if (string.IsNullOrEmpty(number)) return text;

            return text.Substring(number.Length).TrimStart('.', ' ', '\t');
        }*//*
        string RemoveNumberPrefix(string text)
        {
            var m = numberClause.Match(text);

            if (!m.Success)
                return text;

            return text.Substring(m.Length).Trim();
        }

        int GetLevel(string number)
        {
            return string.IsNullOrEmpty(number)
                ? 1
                : number.Split('.').Length;
        }
    }*/
    public class RegexClauseDetector : IClauseDetector
    {
        static Regex numberClause = new(@"^\s*(\d+(\.\d+)*)(\.)?\s+");

        public List<Clause> DetectClauses(List<ParagraphInfo> paragraphs)
        {
            var clauses = new List<Clause>();

            foreach (var p in paragraphs)
            {
                string number = p.ResolvedNumber;

                string text;

                if (!string.IsNullOrEmpty(number))
                {
                    text = p.Text; // numbering not in text
                }
                else
                {
                    var match = numberClause.Match(p.Text);

                    number = match.Success ? match.Groups[1].Value : null;

                    text = match.Success
                        ? p.Text.Substring(match.Length).Trim()
                        : p.Text.Trim();
                }

                int level = !string.IsNullOrEmpty(number)
                    ? number.Split('.').Length
                    : 1;

                clauses.Add(new Clause
                {
                    Number = number,
                    Text = text,
                    Level = level
                });
            }

            return clauses;
        }
    }
}
