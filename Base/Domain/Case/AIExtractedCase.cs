using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Base.Domain.Case
{
    public class AIExtractedCase
    {
        public ExtractedCaseDetails CaseIdentity { get; set; } = new();
        public CourtInfo Court { get; set; } = new();
        public CaseClassification Classification { get; set; } = new();
        public List<Party> Parties { get; set; } = new();
        public List<PartyPerson> PartyPersons { get; set; } = new();
        public CaseOutcome Outcome { get; set; } = new();
        public List<string> Warnings { get; set; } = new();
        public ExtractionMeta ExtractionMeta { get; set; } = new();
    }

    public class ExtractedCaseDetails
    {
        public ValueWithConfidenceAndPage CaseNumber { get; set; } = new();
        public ValueWithConfidenceAndPage CaseYear { get; set; } = new();
        public ValueWithConfidenceAndPage CaseTitle { get; set; } = new();
        public ValueWithConfidenceAndPage CauseTitle { get; set; } = new();
        public List<string> LinkedCases { get; set; } = new();
    }

    public class CourtInfo
    {
        public ValueWithConfidenceAndPage? Name { get; set; } = new();
        public ValueWithConfidenceAndPage? Location { get; set; } = new();
        public ValueWithConfidenceAndPage? Level { get; set; } = new();
        public ValueWithConfidenceAndPage? JurisdictionType { get; set; }
    }

    public class CaseClassification
    {
        public ValueWithConfidenceAndPage? Category { get; set; } = new();
        public ValueWithConfidenceAndPage? SubType { get; set; } = new();
        public ValueWithConfidenceAndPage? Stage { get; set; } = new();
    }

    public class Party
    {
        public ValueWithConfidenceAndPage PartyId { get; set; } = new();
        public ValueWithConfidenceAndPage Role { get; set; } = new();
        public ValueWithConfidenceAndPage Name { get; set; } = new();
        public ValueWithConfidenceAndPage Type { get; set; } = new();
        public ValueWithConfidenceAndPage? Representation { get; set; } = new();
    }

    public class PartyPerson
    {
        public ValueWithConfidenceAndPage Name { get; set; } = new();
        public ValueWithConfidenceAndPage AssociatedPartyId { get; set; } = new();
        public ValueWithConfidenceAndPage Capacity { get; set; } = new();
    }

    public class CaseOutcome
    {
        public ValueWithConfidenceAndPage Status { get; set; } =  new(); //"Unknown";
        public ValueWithConfidenceAndPage  ReliefGranted { get; set; } = new();
        public ValueWithConfidenceAndPage CostsAwarded { get; set; } = new();
    }
    public class ValueWithConfidenceAndPage
    {
        /*public ExtractedValue Value { get; set; } = new();*/
        public ExtractedValue? Value { get; set; }
        public double Confidence { get; set; }
        public SourceSnippet? SourceSnippet { get; set; }
    }
    public class ExtractedValue
    {
        public string? Value { get; set; }
        public string? Notes { get; set; }
    }
    public class SourceSnippet
    {
        public string? Text { get; set; }
        public int? Page { get; set; }
    }
    public class ExtractionMeta
    {
        public ExtractedValue ExtractionStatus { get; set; } = new ExtractedValue { Value = "Insufficient"};
        public double ConfidenceScore { get; set; }
        public List<string> BlockingIssues { get; set; } = new();
        public ExtractedValue RecommendedAction { get; set; } = new ExtractedValue { Value = "Require human review" };
    }
}
