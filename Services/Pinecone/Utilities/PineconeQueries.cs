using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.Pinecone.Utilities
{
    public static class PineconeQueries
    {
        public static string ComprehensiveQuery { get; } = @" 
            Extract all legal case details from this document, including:
            - CaseTitle: The names of the parties involved.
            - CaseNumber: The official case number.
            - CaseType: The type of case (e.g., Civil, Criminal).
            - CourtName: The court where the case was heard.
            - JudgeName: The presiding judge's name.
            - Status: The current status of the case.
            - FilingDate: The date the case was filed.
            - JudgmentDate: The date of the court's judgment.
            - DecretalAmount: The awarded amount in Indian Rupees.
            - InterestRate: The interest rate awarded by the court.
            - CostsAwarded: The costs awarded by the court.

            Please ensure all relevant case details are captured, 
            even if they are spread across multiple paragraphs. 
            Prioritize completeness and accuracy.";

        public static string BroaderQuery { get; } = @" 
            Extract all legal case details from this document, 
            including the names of the parties involved, the case number, type of case, 
            court name, judge name, status, filing date, judgment date, decretal amount, 
            interest rate, and any costs awarded. Make sure to include all 
            relevant details even if they appear scattered throughout the text.";

        public static string FallbackQuery { get; } = @" 
            Extract all legal case details from this document, 
            including the names of the parties involved, the case number, type of case, 
            court name, judge name, status, filing date, judgment date, decretal amount, 
            interest rate, and any costs awarded. Make sure to include all 
            relevant details even if they appear scattered throughout the text.";

        public static string IndexReadinessQuery { get; } = @" 
            Check index readiness for the uploaded document.";
    }
}
