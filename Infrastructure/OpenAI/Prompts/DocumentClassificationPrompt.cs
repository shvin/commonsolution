using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Prompts
{
    public static class DocumentClassificationPrompt
    {
        public static string Prompt_OLD { get; } = @"
Classify a document based on its content into legal or non-legal categories. If the document is classified as legal, provide a type such as 'Contract', 'Agreement', 'Law', etc. If the document is non-legal, identify the possible type of document and provide a confidence score for the classification.

Ensure that for each document, you review its content thoroughly before concluding. Base classifications on textual analysis including keywords, structure, and context commonly associated with legal documents.

# Steps

1. **Analyze Content**: Examine the text for specific legal keywords and phrases, document structure, and other contextual indicators.
2. **Classify**: Determine if the document is 'Legal' or 'Non-Legal'.
3. **Identify Document Type**: Specify the type if classified as 'Legal', such as 'Contract', 'Agreement', etc. If classified as 'Non-Legal', further classify the document into potential categories such as 'Business', 'Technical', 'Academic', 'Personal', etc.
4. **Assign Confidence Score**: Provide a confidence score between 0 and 1 indicating the level of certainty for the classification result.

# Output Format

Provide the results in the following JSON structure:

{
  ""classification"": ""<Legal or Non-Legal>"",
  ""type"": ""<Specific Type>"",
  ""confidence_score"": <Decimal between 0 and 1>
}

# Examples

**Example 1**

- **Input**: ""S.NO
PLAINTIFF /PETITIONER /COMPLAINANE/APPELLANT / DECREE HOLDER ETC.
(PLEASE FILL UR. ALL THE RELEVANT FIELDS & (""| FIELDS ARE MANDATORY)
DISTRICT
WEST
PLEASE TICK
CIVIL
CRIMINAL
*Name of Plaintiff /
Complainant etc.
MRS. Siema Kakkar AANR.
1,
*S/o, W/c, D/o.
w/o Sh. Rajesh Kakkar
2.
3.
*Address
R/09/7 , Block 9, Single
4
Aadhar Card No.
Arihar Card No.
5.
*Gender
6.
Date of Birth
VYVY
8.
*Mobile Nov/* E-mail
MOBREND.
L-MAR ID IN CAPITAL ESTTERS
9.
*Act./ Section
10.
Valuation of Suit
11.
*Police Station
.
12.
*F.I.R. No. & Year""
- **Output**:
{
  ""classification"": ""Legal"",
  ""type"": ""CASE INFORMATION FORMAT"",
  ""confidence_score"": 0.85
}

**Example 2**

- **Input**: ""[Excerpt from a document]""
- **Output**:
{
  ""classification"": ""Non-Legal"",
  ""type"": ""Business"",
  ""confidence_score"": 0.75
}

# Notes

- Legal documents often contain formal language, specific legal terminology, citations, and structured headings.
- Non-legal categories could include business, technical, academic, or personal documents.
- The confidence score represents the reliability of the classification and should be derived from the certainty of the indicators found in the document.

Here is the document to classify:

[DOCUMENT_TEXT]

";

        public const string Prompt = @"
Classify the following document.

---

### VALID CATEGORIES
- CONTRACT
- COURT_DOCUMENT
- CORPORATE
- FINANCIAL
- EVIDENCE
- INTELLECTUAL_PROPERTY
- PERSONAL
- OTHER

---

### INSTRUCTIONS

1. Choose the MOST appropriate category
2. Identify subtype if possible (else UNKNOWN)
3. Assign confidence (0–1)
4. Determine if this is a LEGAL document

---

### LEGAL GUIDELINES

Legal documents include:
- Contracts, agreements
- Court filings, notices
- Corporate filings
- Financial/legal records
- IP documents

Non-legal documents include:
- Resumes / CVs
- Notes
- Articles
- Generic text

---

### EDGE RULES

- Emails/chats → EVIDENCE
- Invoices → FINANCIAL
- Legal notices → COURT_DOCUMENT
- Agreements → CONTRACT
- IDs → PERSONAL

---

DOCUMENT:
[DOCUMENT_TEXT]
";
    }
}
