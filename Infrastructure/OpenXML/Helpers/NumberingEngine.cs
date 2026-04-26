using CS.Base.Domain.MicrosoftDocument.Word;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

using ListItem = CS.Base.Domain.MicrosoftDocument.Word.ListItem;

namespace CS.Infra.OpenXML.Helpers
{
    public class NumberingEngine
    {
        private readonly Dictionary<int, AbstractNum> _abstractNums = new();
        private readonly Dictionary<int, int> _numToAbstract = new();

        // 🔥 GLOBAL STATE PER numId (critical fix)
        private readonly Dictionary<int, NumberingState> _states = new();

        public NumberingEngine(NumberingDefinitionsPart numberingPart)
        {
            if (numberingPart?.Numbering == null)
                return;

            foreach (var abs in numberingPart.Numbering.Elements<AbstractNum>())
            {
                if (abs.AbstractNumberId?.Value != null)
                    _abstractNums[abs.AbstractNumberId.Value] = abs;
            }

            foreach (var num in numberingPart.Numbering.Elements<NumberingInstance>())
            {
                if (num.NumberID?.Value != null && num.AbstractNumId?.Val != null)
                {
                    _numToAbstract[num.NumberID.Value] = num.AbstractNumId.Val.Value;
                }
            }
        }

        // =====================================================
        // 🔥 MAIN ENTRY
        // =====================================================
        public void Apply(ListBlock listBlock, ParserContext context)
        {
            if (listBlock?.Items == null || !listBlock.Items.Any())
                return;

            // 🔥 Get numId from block (must be set in accumulator)
            var numId = listBlock.NumId;

            if (numId == null)
                return;

            if (!_states.ContainsKey(numId.Value))
                _states[numId.Value] = new NumberingState();

            var state = _states[numId.Value];

            foreach (var item in listBlock.Items)
            {
                UpdateCounters(state, item.Level);

                var template = item.Metadata?.Prefix ?? "%1";

                var resolved = ResolveLevelText(template, state, context, numId.Value, item.Level);

                item.Metadata.Prefix = resolved;
            }
        }

        // =====================================================
        // 🔢 COUNTER MANAGEMENT
        // =====================================================
        private void UpdateCounters(NumberingState state, int level)
        {
            if (!state.Counters.ContainsKey(level))
                state.Counters[level] = 0;

            state.Counters[level]++;

            // 🔥 reset deeper levels
            var deeper = state.Counters.Keys.Where(l => l > level).ToList();
            foreach (var l in deeper)
                state.Counters.Remove(l);
        }

        // =====================================================
        // 🔤 TEMPLATE RESOLUTION (%1, %2)
        // =====================================================
        private string ResolveLevelText(
            string levelText,
            NumberingState state,
            ParserContext context,
            int numId,
            int currentLevel)
        {
            string result = levelText;

            foreach (var kvp in state.Counters)
            {
                int level = kvp.Key;
                int value = kvp.Value;

                var format = ResolveNumberFormat(numId, level, context);

                string formatted = FormatNumber(value, format);

                result = result.Replace($"%{level + 1}", formatted);
            }

            return result;
        }

        // =====================================================
        // 🔍 CORRECT FORMAT RESOLUTION (CRITICAL FIX)
        // =====================================================
        private NumberFormatValues ResolveNumberFormat(
            int numId,
            int level,
            ParserContext context)
        {
            if (!_numToAbstract.ContainsKey(numId))
                return NumberFormatValues.Decimal;

            var abstractId = _numToAbstract[numId];

            if (!_abstractNums.ContainsKey(abstractId))
                return NumberFormatValues.Decimal;

            var abstractNum = _abstractNums[abstractId];

            var lvl = abstractNum.Elements<Level>()
                .FirstOrDefault(l => l.LevelIndex?.Value == level);

            return lvl?.NumberingFormat?.Val?.Value ?? NumberFormatValues.Decimal;
        }

        // =====================================================
        // 🔢 FORMAT CONVERSION
        // =====================================================
        private string FormatNumber(int value, NumberFormatValues format)
        {
            if (format == NumberFormatValues.Decimal)
                return value.ToString();

            if (format == NumberFormatValues.LowerLetter)
                return ToAlphabet(value, true);

            if (format == NumberFormatValues.UpperLetter)
                return ToAlphabet(value, false);

            if (format == NumberFormatValues.LowerRoman)
                return ToRoman(value).ToLower();

            if (format == NumberFormatValues.UpperRoman)
                return ToRoman(value);

            return value.ToString();
        }

        // =====================================================
        // 🔤 ALPHABET (a, b, c)
        // =====================================================
        private string ToAlphabet(int number, bool lower)
        {
            number--; // 1 → a

            var sb = new StringBuilder();

            while (number >= 0)
            {
                sb.Insert(0, (char)('a' + (number % 26)));
                number = number / 26 - 1;
            }

            var result = sb.ToString();
            return lower ? result : result.ToUpper();
        }

        // =====================================================
        // 🔢 ROMAN (i, ii, iii)
        // =====================================================
        private string ToRoman(int number)
        {
            var map = new[]
            {
                (1000, "M"), (900, "CM"),
                (500, "D"), (400, "CD"),
                (100, "C"), (90, "XC"),
                (50, "L"), (40, "XL"),
                (10, "X"), (9, "IX"),
                (5, "V"), (4, "IV"),
                (1, "I")
            };

            var sb = new StringBuilder();

            foreach (var (val, sym) in map)
            {
                while (number >= val)
                {
                    sb.Append(sym);
                    number -= val;
                }
            }

            return sb.ToString();
        }
    }
}