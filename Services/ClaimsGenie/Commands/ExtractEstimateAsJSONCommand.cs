using CS.Base.Domain.Claim;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Workflow;
using CS.Infra.OpenAI.Interfaces;
using CS.Services.ClaimsGenie.Entities;
using CS.Services.ClaimsGenie.Interfaces;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Commands
{
    public class ExtractEstimateAsJSONCommand : BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IOpenAIExtractEstimateClient _openAIExtractEstimateClient;
        private readonly IClaimService _claimService;
        private readonly string _entityPublicId;
        private readonly string _stepDescription; 

        public ExtractEstimateAsJSONCommand(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId
            , string entityPublicId, string stepDescription
            , IWorkflowAuditService workflowAuditService
            , IOpenAIExtractEstimateClient openAIExtractEstimateClient
            , IClaimService claimService
            , IAIExecutionContextAccessor aiContextAccessor
            ) : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _workflowExecutionId = workflowExecutionId;
            _entityPublicId = entityPublicId;
            _stepDescription = stepDescription;
            _openAIExtractEstimateClient = openAIExtractEstimateClient;
            _claimService = claimService;
        }
        public override string Name => nameof(ExtractEstimateAsJSONCommand);
        public override string Description => _stepDescription;

        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            string extractedText = context.Get<string>("EstimateExtractedText");

            extractedText = @"
Insured:
Atlanta, GA 30329-1538
Property:
Home:
Claim Rep .:
Absolute Fire & Flood Restoration
Business:
740 Hembree Place
Roswell, GA 30076
Estimator:
Absolute Fire & Flood Restoration
Business:
740 Hembree Place
Roswell, GA 30076
Claim Number
Atlantan
--------====
Billing:
Atlanta,
Policy Number
Coverage
Deductible
Policy Limit
$1,000.00
$218,500.00
Coverage A - Dwelling
Coverage C - Personal Property
$0.00
$40,000.00
Coverage D - Loss Of Use
$0.00
$16,000.00
Date Contacted:
5/30/2025 12:00 PM
Date of Loss:
5/16/2025 1:00 PM
Date Inspected:
6/2/2025 12:00 PM
Date Est. Completed:
6/7/2025 4:04 PM
Date Received:
5/16/2025 1:00 PM
Date Entered:
5/28/2025 2:57 PM
Price List:
GAAT8X_MAY25
Restoration/Service/Remodel
Estimate:
Cell:
E-mail:
D
Business:
(678) 366-2008
E-mail:
smoses@mosesconstruction.com
Business:
(678) 366-2008
E-mail:
smoses@mosesconstruction.
com
Type of Loss: Water/Plumbing
Depreciate O&P: Yes
Depreciate Taxes: Yes
Depreciate Material:
Yes
Depreciate Non-material:
Yes
Depreciate Removal:
Yes
Main Level
CAT
1. DMO
2. FCW
SEL
CALC
DUMP>
1
1.00 EA
ACCL
1
Total: Main Level
1'5""
Source - 3rd Party
Main Level
ACT DESCRIPTION
QTY
RESET
REMOVE REPLACE
- Dumpster load - Approx. 30 yards, 5-7 tons of debris
850.00+
0.00 =
+ REPLACE Acclimating floor material (Bid Item)
1.00 EA [*]
0.00+
225.00 =
Living Room/ kitchen
TAX
O&P
0.00
170.00
0.00
45.00
0.00
215.00
1,290.00
TOTAL
1,020.00
270.00
Height: 8' 11""
3' 10""
21'1"" 3'31
10' 1""
10' 1""
21'5""
OS
6' 6'
+ 6'9""
Living Room/ kitche
6' 1""
,5' 11"" 5'09
1199.43 SF Walls
1820.27 SF Walls & Ceiling
68.98 SY Flooring
133.91 LF Ceil. Perimeter
620.84 SF Ceiling
620.84 SF Floor
133.91 LF Floor Perimeter
12' 3"" 12' 10""
'9""5'
2'6""
2' 11""
'6'3""
12' 5"" 13'3""
CAT
SEL
3. DRY
4. DRY
1/2
5. INS
6. DRY
7. PNT
MASKLF
+ Mask and prep for paint - plastic, paper, tape (per LF)
8. FNC
B3
9. FNC
SHOE
10. PNT
SP
11. PNT
P
+ Paint part of the walls and ceiling - one coat
12. PNT
CALC
5/8
C
620.84 SF
600
BTF4+
600
PATCHJ
+ Tape joint for new to existing drywall - per LF
PC
133.91 LF
PC
133.91 LF
PF
133.91 LF
PF
133.91 LF
0.23+
1220.84
WC-1220.84
B1SP
PF
ACT DESCRIPTION
QTY
RESET
REMOVE REPLACE
+ REPLACE 5/8"" drywall - hung, taped, floated, ready for paint
0.00+
3.41 =
+ REPLACE 1/2"" drywall - hung, taped, floated, ready for paint
600.00 SF
0.00+
3.27 =
+ REPLACE Batt insulation - 4"" - R13 - paper / foil faced
600.00 SF
0.00+
1.25 =
0.00+
11.46 =
4.33
0.00+
2.03 =
& R&R Baseboard - 3 1/4""
0.61+
4.97 =
& R&R Base shoe
2.09 =
+ Seal/prime (1 coat) then paint (1 coat) the surface area
1220.84 SF
0.00+
1.43 =
599.43 SF
0.00+
0.99 =
+ Seal (1 coat) & paint (1 coat) baseboard
133.91 LF
0.00+
2.29 =
TAX
O&P
45.38
432.50
39.27
400.26
42.33
158.46
307.78
3.07
54.98
22.65
153.98
8.76
63.90
22.83
353.72
8.15
120.32
1.59
61.66
6/7/2025
TOTAL
2,594.94
2,401.53
950.79
1,846.72
329.89
923.85
383.33
2,122.35
721.91
369.90
Page: 2
CONTINUED - Living Room/ kitchen
CAT
SEL
CALC
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
TAX
O&P
TOTAL
13. PNT
SHOE
PF
133.91 LF
14. CAB
LOW+
23
23.00 LF
42"" UPPER CABINETS CROWN MOLD
15. CAB
FH+
4
4.00 LF
12.06+
458.02 =
16. CAB
UP+
18
18.00 LF
10.04+
237.83 =
271.88
17. CAB
CROWN
124
124.00 LF
0.00+
12.14 =
18. CAB
KNPLRS
+ Cabinet knobs or pulls - Detach & reset
20
20.00 EA
0.00+
3.82 =
19. CAB
CTSS++
& R&R Countertop - solid surface - Premium grade
90
90.00 SF
5.77+
101.41 =
556.46
2,040.54
20. PLM
SNKKS
& R&R Kitchen Sink - single basin
1
1.00 EA
25.10+
386.70 =
19.63
21. PLM
FAU
R Detach & Reset Sink faucet - Kitchen
1
1.00 EA
171.90
0.00+
22. PLM
PTRAP
1
1.00 EA
10.04+
23. PLM
SUP
3
3.00 EA
24. APP
GD
1
1.00 EA
229.65
25. APP
MWS
1
1.00 EA
171.12
0.00+
0.00 =
26. APP
RGDL4
1
1.00 EA
279.32
0.00+
0.00 =
27. APP
RFB18
1
1.00 EA
63.73
0.00+
0.00 =
28. FCW
LAMTD-
& R&R Engineered wood flooring - Standard grade
F
620.84 SF
3.14+
29. FCW
GADDC
& Add for glued down wood flooring application over concrete
F
620.84 SF
2.00+
30. FCW
LEVCEM<
+ REPLACE Floor leveling cement - Light
F
620.84 SF
31. DOR
DOR-RS
DOOR1.EA+WO5.
EA+WO4.EA+WO3.
EA
32. CLN
FINALR
F
620.84 SF [N]
+ Seal & paint base shoe or quarter round
0.00+
1.21 =
& R&R Cabinetry - lower (base) units - High grade
10.04+
325.72
& R&R Cabinetry - full height unit - High grade
& R&R Cabinetry - upper (wall) units - High grade
+ Add for prefinished crown molding per LF
0.00 =
& R&R P-trap assembly - ABS (plastic)
86.23 =
& R&R Plumbing fixture supply line
6.69+
26.71 =
1.84
R Detach & Reset Garbage disposal / disposer
0.00+
0.00 =
R Detach & Reset Microwave oven - over range w/built-in hood
R Detach & Reset Range - freestanding double oven - dual - 48""
R Detach & Reset Refrigerator - bottom freezer - 18 to 22 cf
7.66 =
236.42
1.30 =
0.00+
1.99 =
+ Interior door - Detach & reset - slab only
4.00 EA
0.00+
33.40 =
+ Final cleaning - construction - Residential
0.00+
0.38 =
1.48
519.23
129.84
77.47
0.00
0.00
0.71
0.00
0.00
0.00
0.00
58.58
50.13
0.00
0.00
32.70
1,648.34
402.02
946.70
316.58
15.28
86.28
34.38
19.38
20.40
45.94
34.22
55.86
12.74
1,388.28
421.48
257.12
26.72
0.00
196.21
9,890.05
2,412.18
5,680.24
1,899.41
91.68
12,243.20
517.71
206.28
116.36
122.44
275.59
205.34
335.18
76.47
8,329.77
2,528.83
1,542.72
160.32
235.92
6/7/2025
Page: 3
CAT
SEL
CALC
CONTINUED - Living Room/ kitchen
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
TAX
O&P
TOTAL
33. PNT
DORT1
DOOR1.EA+WO3.
EA+WO4.EA+WO5.
EA
34. ELE
OSRS
ELEOSRS_3.
EA+ELEOSRS_2.
EA+ELEOSRS_1.
EA+ELEOSRS_0.EA
35. TIL
AV
30
30.00 SF
36. TIL
CTTLB
30
37. DRY
1/2H
30
30.00 SF
+ Paint door/window trim & jamb - 1 coat (per side)
4.00 EA
0.00+
32.24 =
1.54
26.10
+ Outlet or switch - Detach & reset
4.00 EA
0.00+
26.25 =
0.00
21.00
& R&R Ceramic/porcelain tile
2.68+
+ Add-on for tile backsplash installation
30.00 SF
0.00+
& R&R 1/2"" drywall - hung only (no tape or finish)
0.57+
17.92 =
14.54
126.50
20.63 =
123.78
0.00
1.92 =
1.73
15.28
REPLACE DRYWALL AT BACKSPLASH NO NEED TO TAPE INTO THE EXISTING SHEET ROCK
Totals: Living Room/ kitchen
2,139.84
10,225.18
61,587.14
156.60
126.00
759.04
742.68
91.71
4' 4""
Closet
Height: 8' 10""
102.99 SF Walls
110.95 SF Walls & Ceiling
0.89 SY Flooring
11.71 LF Ceil. Perimeter
7.97 SF Ceiling
7.97 SF Floor
2' 9""
3' 8""
Closet
2' 4""
2'7""
2' 2""
11.71 LF Floor Perimeter
CAT
SEL
CALC
TAX
O&P
TOTAL
38. DRY
39. DRY
PATCHJ
1/2
PF*2
PC
PF*2
PF
11.71 LF
PF
40. INS
BTF4+
41. FNC
B3
42. FNC
SHOE
ACT DESCRIPTION
QTY
RESET
REMOVE REPLACE
+ REPLACE 1/2"" drywall - hung, taped, floated, ready for paint
23.43 SF
0.00+
3.27 =
+ Tape joint for new to existing drywall - per LF
11.71 LF
0.00+
11.46 =
+ REPLACE Batt insulation - 4"" - R13 - paper / foil faced
23.43 SF
0.00+
1.25 =
1.65
+ REPLACE Baseboard - 3 1/4""
0.00+
4.97 =
+ REPLACE Base shoe
11.71 LF
0.00+
2.09 =
1.53
0.38
1.98
0.77
15.62
26.92
6.20
12.04
5.06
6/7/2025
93.77
161.50
37.14
72.22
30.30
Page: 4
CAT
43. FNC
44. PNT
45. PNT
SP
46. PNT
P
47. PNT
48. PNT
SHOE
49. PNT
C
50. PNT
51. FCW
52. FCW
53. FCW
54. DOR
DOR-RS
55. CLN
56. PNT
SEL
CALC
C>
16
16.00 LF
MASKLF
PC
11.71 LF
PF*2
23.43 SF
W-PF*2
79.56 SF
B1SP
+ Seal (1 coat) & paint (1 coat) baseboard
PF
11.71 LF
0.00+
PF
11.71 LF
16
16.00 LF
OP
+ Paint door or window opening - 2 coats (per side)
1
1.00 EA
0.00+
47.72 =
0.52
LAMTD-
F
7.97 SF
3.14+
17.82
106.94
GADDC
F
7.97 SF
2.00+
LEVCEM<
+ REPLACE Floor leveling cement - Light
F
7.97 SF
0.00+
WO6.EA
FINALR
F
7.97 SF [N]
DORT1
WO6.EA
1.00 EA
Totals: Closet
CONTINUED - Closet
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
TAX
& R&R Casing - 3 1/4""
0.68+
4.12 =
3.50
+ Mask and prep for paint - plastic, paper, tape (per LF)
0.00+
2.03 =
0.27
+ Seal/prime (1 coat) then paint (1 coat) more than the floor perimeter
0.00+
1.43 =
0.44
+ Paint part of the walls - one coat
0.00+
0.99 =
1.08
2.29 =
0.14
+ Seal & paint base shoe or quarter round
0.00+
1.21 =
0.13
+ Paint casing - one coat
0.00+
1.49 =
0.19
& R&R Engineered wood flooring - Standard grade
7.66 =
3.04
& Add for glued down wood flooring application over concrete
1.30 =
0.75
1.99 =
0.64
+ Interior door - Detach & reset - slab only
1.00 EA
0.00+
33.40 =
0.00
+ Final cleaning - construction - Residential
0.00+
0.38 =
0.00
+ Paint door/window trim & jamb - 1 coat (per side)
0.00+
32.24 =
0.39
O&P
TOTAL
16.06
96.36
4.82
28.86
6.78
40.72
15.98
95.82
5.38
32.34
2.86
17.16
4.80
28.83
9.64
57.88
5.42
32.47
3.30
19.80
6.68
40.08
0.00
3.03
6.52
39.15
17.40
171.90
4'
loset &
2'2""
3'5""
2' 50 5"" 2'4""
3
Bathroom?
8'3""
-
2'6""
2' 4""
Bathroom
191.55 SF Walls
217.07 SF Walls & Ceiling
2.84 SY Flooring
21.78 LF Ceil. Perimeter
1,034.37
Height: 8' 10""
25.52 SF Ceiling
25.52 SF Floor
21.78 LF Floor Perimeter
3' 10""
6/7/2025
Page: 5
CAT
57. DRY
58. DRY
59. INS
BTF4+
60. FNC
B3
61. FNC
SHOE
+ REPLACE Base shoe
62. FNC
C>
63. PNT
MASKLF
64. PNT
SP
+ Seal/prime (1 coat) then paint (1 coat) more than the floor perimeter
65. PNT
P
+ Paint part of the walls - one coat
66. PNT
B1SP
+ Seal (1 coat) & paint (1 coat) baseboard
67. PNT
SHOE
+ Seal & paint base shoe or quarter round
68. PNT
69. PNT
OP
+ Paint door or window opening - 2 coats (per side)
70. FCW
LAMTD-
& R&R Engineered wood flooring - Standard grade
F
25.52 SF
3.14+
71. FCW
72. FCW
LEVCEM<
+ REPLACE Floor leveling cement - Light
0.00+
73. PLM
PSNK
R Detach & Reset Pedestal sink
74. PLM
PTRAP
& R&R P-trap assembly - ABS (plastic)
75. PLM
SUP
& R&R Plumbing fixture supply line
76. PLM
TLTRS
+ Toilet - Detach & reset
77. FNH
TBARRS
+ REPLACE Towel bar - Detach & reset
78. FNH
TRRS
79. MSD
AVF
80. LIT
SEL
CALC
1/2
PF*2
PATCHJ
PC
21.78 LF
0.00+
11.46 =
0.70
PF*2
43.57 SF
0.00+
1.25 =
3.07
PF
21.78 LF
0.00+
4.97 =
PF
21.78 LF
0.00+
2.09 =
16
16.00 LF
+ Mask and prep for paint - plastic, paper, tape (per LF)
0.00+
2.03 =
PC
21.78 LF
PF*2
43.57 SF
0.00+
W-PF*2
147.98 SF
0.00+
PF
21.78 LF
0.00+
PF
21.78 LF
0.00+
C1SP
+ Seal (1 coat) & paint (1 coat) casing
16
16.00 LF
0.00+
1
1.00 EA
0.00+
47.72 =
0.52
GADDC
& Add for glued down wood flooring application over concrete
F
25.52 SF
2.00+
1.30 =
F
25.52 SF
1
1.00 EA
406.29
0.00+
1
1.00 EA
10.04+
3
3.00 EA
6.69+
1
1.00 EA
0.00+
1
1.00 EA
0.00+
1
1.00 EA
6
6.00 SF
BAR3
1
1.00 EA
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
+ REPLACE 1/2"" drywall - hung, taped, floated, ready for paint
43.57 SF
0.00+
3.27 =
+ Tape joint for new to existing drywall - per LF
+ REPLACE Batt insulation - 4"" - R13 - paper / foil faced
+ REPLACE Baseboard - 3 1/4""
& R&R Casing - 3 1/4""
0.68+
4.12 =
TAX
2.85
3.68
1.43
3.50
0.50
1.43 =
0.82
0.99 =
2.01
2.29 =
0.26
1.21 =
0.24
2.32 =
0.23
7.66 =
9.72
2.41
1.99 =
2.06
0.00 =
0.00
86.23 =
0.71
26.71 =
1.84
349.13 =
0.81
19.24 =
0.00
+ REPLACE Towel ring - Detach & reset
0.00+
20.32 =
0.00
R Detach & Reset Mirror - framed
7.04
0.00+
0.00 =
0.00
R Detach & Reset Light bar - 3 lights
73.18
0.00+
0.00 =
0.00
O&P
29.08
50.06
11.52
69.05
22.40
9.38
16.06
96.36
8.94
53.65
12.62
29.70
10.04
5.32
7.46
9.64
57.06
17.32
10.58
63.42
81.26
19.38
20.40
69.98
3.84
4.06
8.44
14.64
6/7/2025
TOTAL
174.40
300.36
134.33
56.33
75.75
178.21
60.18
31.91
44.81
57.88
342.39
103.95
487.55
116.36
122.44
419.92
23.08
24.38
50.68
87.82
Page: 6
CAT
SEL
CALC
81. CLN
82. DOR
83. ELE
OSRS
FINALR
F
25.52 SF [N]
DOR-RS
1
1.00 EA
CONTINUED - Bathroom
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
TAX
+ Final cleaning - construction - Residential
0.00+
+ Interior door - Detach & reset - slab only
0.00+
33.40 =
0.00
+ Outlet or switch - Detach & reset
0.38 =
0.00
O&P
TOTAL
0.00
9.70
6.68
40.08
ELEOSRS_4.EA
1.00 EA
0.00+
26.25 =
0.00
5.26
31.51
Totals: Bathroom
37.36
541.12
Total: Main Level
15'3""
2,194.60
Level 1
2' 3""
2' 6"" 2'8""
1
14' 5""
3' 9""
3' 3"" 2' 1"" 4'2""
10' 8""
10'3""
Primary Bedroom
116"" 3'5""
10'2""
9' 10""
2' 2'9""
2'4""
3' 11'
3' 2""
""8""
1'3
3'
Primary Bedroom
462.71 SF Walls
673.39 SF Walls & Ceiling
23.41 SY Flooring
58.04 LF Ceil. Perimeter
11,153.20
3,256.50
67,168.01
Height: 8'
210.67 SF Ceiling
210.67 SF Floor
58.04 LF Floor Perimeter
Toilet
CAT
SEL
CALC
84. DRY
1/2
85. DRY
86. INS
87. FNC
B3
88. FNC
89. PNT
MASKLF
90. PNT
SP
91. PNT
PF*2
PATCHJ
PC
BTF4+
PF*2
116.08 SF
PF
58.04 LF
C>
47.51
PC
PF*2
P
W-PF*2
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
TAX
+ REPLACE 1/2"" drywall - hung, taped, floated, ready for paint
116.08 SF
0.00+
3.27 =
7.60
+ Tape joint for new to existing drywall - per LF
58.04 LF
0.00+
11.46 =
1.88
+ REPLACE Batt insulation - 4"" - R13 - paper / foil faced
0.00+
1.25 =
8.19
+ REPLACE Baseboard - 3 1/4""
0.00+
4.97 =
9.82
& R&R Casing - 3 1/4""
47.51 LF
0.68+
4.12 =
10.38
+ Mask and prep for paint - plastic, paper, tape (per LF)
58.04 LF
0.00+
2.03 =
1.33
+ Seal/prime (1 coat) then paint (1 coat) more than the floor perimeter
116.08 SF
+ Paint part of the walls - one coat
346.64 SF
0.00+
1.43 =
2.17
0.00+
0.99 =
4.71
O&P
77.44
133.40
30.66
59.66
47.68
23.82
33.64
69.58
6/7/2025
TOTAL
464.62
800.42
183.95
357.94
286.11
142.97
201.80
417.46
Page: 7
CONTINUED - Primary Bedroom
CAT
SEL
CALC
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
92. PNT
B1SP
PF
58.04 LF
93. PNT
C1SP
47.51
47.51 LF
94. FCC
AV
F
210.67 SF
95. FCC
AV
(F)*1.15
242.27 SF
15 % waste added for Carpet.
96. FCC
PAD
& R&R Carpet pad
F
210.67 SF
0.15+
97. DOR
DOR-RS
WO4.EA+WO3.
3.00 EA
EA+WO5.EA
98. CLN
FINALR
F
210.67 SF [N]
99. PNT
DORT1
WO5.EA+WO3.
3.00 EA
EA+WO4.EA
100. ELE
OSRS
ELEOSRS_3.
EA+ELEOSRS_2.
EA+ELEOSRS_1.
EA+ELEOSRS_0.EA
+ Seal (1 coat) & paint (1 coat) baseboard
0.00+
2.29 =
+ Seal (1 coat) & paint (1 coat) casing
0.00+
2.32 =
- Remove Carpet
0.36+
+ REPLACE Carpet
0.00+
3.23 =
+ Interior door - Detach & reset - slab only
0.00+
+ Final cleaning - construction - Residential
0.00+
0.00 =
0.67 =
33.40 =
0.38 =
+ Paint door/window trim & jamb - 1 coat (per side)
Totals: Primary Bedroom
3' 2'
3'
.9.8
Toilet
6'3""
0.00+
+ Outlet or switch - Detach & reset
4.00 EA
0.00+
Toilet
32.24 =
26.25 =
TAX
O&P
0.69
26.72
0.69
22.18
0.00
15.16
48.39
166.18
9.67
36.50
0.00
20.04
0.00
0.00
1.16
19.58
0.00
21.00
106.68
803.24
TOTAL
160.32
133.09
91.00
997.10
218.92
120.24
80.05
117.46
126.00
4,899.45
Height: 8'
18.02 SF Ceiling
18.02 SF Floor
18.04 LF Floor Perimeter
2' 4""
V
in
3'2""
CAT
SEL
CALC
143.86 SF Walls
161.88 SF Walls & Ceiling
2.00 SY Flooring
18.04 LF Ceil. Perimeter
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
101. DRY
1/2
102. DRY
PATCHJ
PF*2
PC
+ REPLACE 1/2"" drywall - hung, taped, floated, ready for paint
36.09 SF
0.00+
3.27 =
+ Tape joint for new to existing drywall - per LF
18.04 LF
0.00+
11.46 =
TAX
O&P
2.36
24.08
0.58
41.46
6/7/2025
TOTAL
144.45
248.78
Page: 8
CAT
103. INS
BTF4+
104. FNC
B3
105. FNC
SHOE
+ REPLACE Base shoe
106. FNC
C>
107. PNT
MASKLF
+ Mask and prep for paint - plastic, paper, tape (per LF)
108. PNT
SP
109. PNT
P
+ Paint part of the walls - one coat
110. PNT
B1SP
+ Seal (1 coat) & paint (1 coat) baseboard
111. PNT
112. PNT
113. PLM
TLTRS
+ Toilet - Detach & reset
114. FNH
TRRS
+ REPLACE Towel ring - Detach & reset
115. FNH
TPRS
116. CLN
FINALR
117. ELE
OSRS
SEL
CALC
PF*2
36.09 SF
PF
18.04 LF
PF
18.04 LF
0.00+
2.09 =
16
16.00 LF
PC
18.04 LF
0.00+
2.03 =
PF*2
36.09 SF
W-PF*2
107.77 SF
0.00+
PF
18.04 LF
0.00+
2.29 =
SHOE
+ Seal & paint base shoe or quarter round
1.21 =
PF
18.04 LF
C1SP
+ Seal (1 coat) & paint (1 coat) casing
16
16.00 LF
1
1.00 EA
0.00+
1
1.00 EA
0.00+
1
1.00 EA
F
18.02 SF [N]
ELEOSRS_4.EA
Totals: Toilet
CONTINUED - Toilet
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
TAX
+ REPLACE Batt insulation - 4"" - R13 - paper / foil faced
0.00+
1.25 =
2.55
+ REPLACE Baseboard - 3 1/4""
0.00+
4.97 =
3.05
1.18
& R&R Casing - 3 1/4""
0.68+
4.12 =
3.50
0.41
+ Seal/prime (1 coat) then paint (1 coat) more than the floor perimeter
0.99 =
1.47
0.00+
1.43 =
0.67
0.00+
0.00+
2.32 =
0.22
0.20
0.23
349.13 =
0.81
20.32 =
0.00
+ REPLACE Toilet paper holder - Detach & reset
0.00+
20.32 =
4.06
0.00
+ Final cleaning - construction - Residential
+ Outlet or switch - Detach & reset
1.00 EA
0.00+
0.38 =
0.00
0.00+
26.25 =
0.00
O&P
TOTAL
9.54
57.20
18.56
111.27
7.78
46.66
16.06
96.36
7.40
44.43
10.46
62.74
21.64
129.80
8.30
49.83
4.40
26.43
7.46
44.81
69.98
419.92
4.06
24.38
24.38
0.00
6.85
5.26
31.51
17.23
260.50
1,569.80
6/7/2025
Page: 9
L
""2"" 1'5""
3' 11""
3' 10""=
+3'8""
1' 3'
3' 10""
4' 4""
4' 9""
Bathroom
Toilet
2'4""
Bathroom
Height: 8'
105.19 SF Ceiling
105.19 SF Floor
42.06 LF Floor Perimeter
3'9""
3'9"" 5""
11""
11
11' 10'
CAT
118. DRY
119. DRY
120. INS
121. FNC
B3
122. FNC
SHOE
+ REPLACE Base shoe
123. FNC
C>
124. PNT
MASKLF
125. PNT
SP
126. PNT
P
+ Paint part of the walls - one coat
127. PNT
B1SP
+ Seal (1 coat) & paint (1 coat) baseboard
128. PNT
SHOE
129. PNT
130. FNH
TBARRS
+ REPLACE Towel bar - Detach & reset
131. FNH
TRRS
132. MSD
AV
133. LIT
BAR3
134. CLN
FINALR
135. PNT
DORT1
SEL
CALC
1/2
PF*2
84.12 SF
PATCHJ
PC
42.06 LF
BTF4+
PF*2
84.12 SF
PF
42.06 LF
PF
42.06 LF
16
16.00 LF
+ Mask and prep for paint - plastic, paper, tape (per LF)
PC
42.06 LF
0.00+
PF*2
84.12 SF
0.00+
W-PF*2
251.20 SF
0.00+
PF
42.06 LF
0.00+
PF
42.06 LF
0.00+
C1SP
+ Seal (1 coat) & paint (1 coat) casing
16
16.00 LF
0.00+
1
1.00 EA
+ REPLACE Towel ring - Detach & reset
1
1.00 EA
15
15.00 SF
7.04
1
1.00 EA
73.18
F
105.19 SF [N]
WO6.EA
1.00 EA
Totals: Bathroom
335.32 SF Walls
440.51 SF Walls & Ceiling
11.69 SY Flooring
42.06 LF Ceil. Perimeter
ACT DESCRIPTION
QTY
RESET
REMOVE REPLACE
TAX
+ REPLACE 1/2"" drywall - hung, taped, floated, ready for paint
3.27 =
5.51
+ Tape joint for new to existing drywall - per LF
0.00+
0.00+
11.46 =
1.36
+ REPLACE Batt insulation - 4"" - R13 - paper / foil faced
0.00+
1.25 =
5.93
+ REPLACE Baseboard - 3 1/4""
0.00+
4.97 =
7.11
0.00+
2.09 =
2.75
& R&R Casing - 3 1/4""
0.68+
4.12 =
3.50
2.03 =
0.97
+ Seal/prime (1 coat) then paint (1 coat) more than the floor perimeter
+ Seal & paint base shoe or quarter round
0.00+
0.00+
R Detach & Reset Mirror - 1/4"" plate glass
0.00+
R Detach & Reset Light bar - 3 lights
0.00+
+ Final cleaning - construction - Residential
0.00+
1.43 =
1.57
0.99 =
3.42
2.29 =
0.50
1.21 =
0.46
2.32 =
0.23
19.24 =
0.00
20.32 =
0.00
0.00 =
0.00
0.00 =
0.00
0.38 =
0.00
+ Paint door/window trim & jamb - 1 coat (per side)
0.00+
32.24 =
0.39
O&P
TOTAL
56.12
336.70
96.68
580.05
22.22
133.30
43.22
259.37
18.14
108.80
16.06
96.36
17.28
103.63
24.38
146.24
50.42
302.53
19.36
116.18
10.28
61.63
7.46
44.81
3.84
23.08
4.06
24.38
21.12
126.72
14.64
87.82
0.00
39.97
6.52
39.15
33.70
431.80
2,630.72
6/7/2025
Page: 10
om
Hallway
Height: 7' 8""
8' 9""
4' 3""
4'1"" ₹
0.
445.66 SF Walls
637.11 SF Walls & Ceiling
21.27 SY Flooring
58.05 LF Ceil. Perimeter
191.45 SF Ceiling
191.45 SF Floor
58.05 LF Floor Perimeter
2'
Hallway
4'7""
in
Totle
7
3' 7""
2'7""
3' 7""
3' 1""
8' 8""
9'3""
CAT
SEL
CALC
136. DRY
1/2
PF*2
116.10 SF
137. DRY
PATCHJ
PC
58.05 LF
138. INS
BTF4+
PF*2
116.10 SF
139. FNC
B3
PF
58.05 LF
+ REPLACE Casing - 3 1/4""
140. FNC
C>
63.16
141. PNT
MASKLF
+ Mask and prep for paint - plastic, paper, tape (per LF)
PC
58.05 LF
142. PNT
SP
+ Seal/prime (1 coat) then paint (1 coat) more than the floor perimeter
PF*2
116.10 SF
143. PNT
P
+ Paint part of the walls - one coat
0.00+
W-PF*2
329.56 SF
144. PNT
B1SP
+ Seal (1 coat) & paint (1 coat) baseboard
0.00+
2.29 =
PF
58.05 LF
145. PNT
C1SP
+ Seal (1 coat) & paint (1 coat) casing
63.16
63.16 LF
146. FCC
AV
- Remove Carpet
F
191.45 SF
+ REPLACE Carpet
147. FCC
AV
(F)*1.15
220.17 SF
15 % waste added for Carpet.
148. FCC
PAD
F
191.45 SF
149. DOR
DOR-RS
WO9.EA+WO8.
EA+WO10.EA+WO.
EA
150. CLN
FINALR
F
191.45 SF [N]
151. PNT
DORT1
WO10.EA+WO8.
EA+WO9.EA+WO.
EA
ACT DESCRIPTION
QTY
RESET
REMOVE REPLACE
TAX
+ REPLACE 1/2"" drywall - hung, taped, floated, ready for paint
3.27 =
7.60
+ Tape joint for new to existing drywall - per LF
0.00+
0.00+
11.46 =
1.88
+ REPLACE Batt insulation - 4"" - R13 - paper / foil faced
0.00+
1.25 =
8.19
+ REPLACE Baseboard - 3 1/4""
0.00+
4.97 =
9.82
63.16 LF
0.00+
4.12 =
13.80
0.00+
2.03 =
1.33
0.00+
1.43 =
0.00+
2.32 =
0.36+
0.00 =
0.00+
3.23 =
2.17
0.99 =
4.48
0.69
0.91
0.00
43.98
+ REPLACE Carpet pad
0.00+
0.67 =
8.79
+ Interior door - Detach & reset - slab only
4.00 EA
0.00+
33.40 =
0.00
+ Final cleaning - construction - Residential
0.00+
0.38 =
0.00
+ Paint door/window trim & jamb - 1 coat (per side)
4.00 EA
0.00+
32.24 =
1.54
O&P
77.46
133.44
30.66
59.66
54.80
23.82
33.64
66.16
26.72
29.48
13.78
151.04
27.42
26.72
0.00
26.10
6/7/2025
TOTAL
464.71
800.57
183.98
357.99
328.82
142.99
201.83
396.90
160.34
176.92
82.70
906.17
164.48
160.32
72.75
156.60
Page: 11
CONTINUED - Hallway
CAT
SEL
CALC
ACT DESCRIPTION
QTY
RESET
REMOVE
REPLACE
152. ELE
OSRS
ELEOSRS_7.
EA+ELEOSRS_6.
EA+ELEOSRS_5.EA
+ Outlet or switch - Detach & reset
3.00 EA
0.00+
26.25 =
TAX
O&P
0.00
TOTAL
15.76
94.51
Totals: Hallway
Total: Level 1
Total: Source - 3rd Party
Total
Line Item Totals
Grand Total Areas:
2,881.52 SF Walls
1,179.66 SF Floor
0.00 SF Long Wall
1,179.66 SF Ceiling
131.07 SY Flooring
0.00 SF Short Wall
1,179.66 Floor Area
2,594.57 Exterior Wall Area
1,088.83 Total Area
274.76 Exterior Perimeter of
Walls
0.00 Surface Area
0.00 Total Ridge Length
0.00 Number of Squares
0.00 Total Hip Length
105.18
796.66
262.79
2,292.20
2,457.39
13,445.40
2,457.39
13,445.40
2,457.39
13,445.40
4,061.18 SF Walls and Ceiling
343.61 LF Floor Perimeter
343.61 LF Ceil. Perimeter
2,881.52 Interior Wall Area
4,852.58
13,952.55
81,120.56
81,120.56
81,120.56
0.00 Total Perimeter Length
I
6/7/2025
Page: 12
Line Item Total
65,217.77
Material Sales Tax
2,457.39
Subtotal
67,675.16
Overhead
6,722.70
Profit
6,722.70
Replacement Cost Value
$81,120.56
Less Deductible
(1,000.00)
Net Claim
$80,120.56
Summary for Coverage A - Dwelling
Absolute Fire & Flood Restoration
6/7/2025
Page: 13
Recap of Taxes, Overhead and Profit
Line Items
Total
Overhead (10%)
6,722.70
6,722.70
Profit (10%)
6,722.70
6,722.70
Material Sales Tax Storage Rental Tax
(8.5%)
(8.5%)
2,457.39
0.00
2,457.39
0.00
Local Food Tax
(4.5%)
0.00
0.00
6/7/2025
Page: 14
Recap by Room
Estimate:
Area:
Area: Source - 3rd Party
Area: Main Level
Living Room/ kitchen
49,222.12
Closet
Bathroom
Area Subtotal: Main Level
Area: Level 1
Primary Bedroom
Toilet
1,292.07
Bathroom
Hallway
3,950.74
Area Subtotal: Level 1
Area Subtotal: Source - 3rd Party
Area Subtotal:
Subtotal of Areas
Total
1,075.00
845.07
2,678.02
53,820.21
3,989.53
2,165.22
11,397.56
65,217.77
65,217.77
65,217.77
65,217.77
1.65%
75.47%
1.30%
4.11%
82.52%
6.12%
1.98%
3.32%
6.06%
17.48%
100.00%
100.00%
100.00%
100.00%
6/7/2025
Page: 15
Recap by Category
O&P Items
APPLIANCES
743.82
CABINETRY
24,313.24
GENERAL DEMOLITION
DOORS
DRYWALL
ELECTRICAL
FLOOR COVERING - CARPET
FLOOR COVERING - WOOD
FINISH CARPENTRY / TRIMWORK
FINISH HARDWARE
INSULATION
LIGHT FIXTURES
MIRRORS & SHOWER DOORS
PLUMBING
1,995.87
PAINTING
6,855.11
TILE
1,156.50
O&P Items Subtotal
Non-O&P Items
CLEANING
Non-O&P Items Subtotal
O&P Items Subtotal
Material Sales Tax
Overhead
Profit
Total
Total
5,739.94
434.20
9,445.61
341.25
1,763.10
7,389.90
2,902.76
119.76
1,274.24
146.36
147.84
64,769.50
Total
448.27
448.27
0.55%
64,769.50
2,457.39
3.03%
6,722.70
8.29%
6,722.70
81,120.56
%
0.92%
29.97%
7.08%
0.54%
11.64%
0.42%
2.17%
9.11%
3.58%
0.15%
1.57%
0.18%
0.18%
2.46%
8.45%
1.43%
79.84%
%
0.55%
79.84%
8.29%
100.00%
6/7/2025
Page: 16

";

            ExtractedEstimate extractedEstimates =
                await _openAIExtractEstimateClient.ExtractEstimateFromDocumentTextAsync(extractedText);

            //Console.WriteLine(JsonConvert.SerializeObject(extractedEstimates));

            string claimNumber = _entityPublicId;

            List<FlattenedLineItem> flattenedList = 
                await _claimService.CreateClaimEstimateAndLinesAsync(
                    _saaSTenantId, claimNumber, "system", extractedEstimates);

            //var flattenedList = TransformEstimate(extractedEstimates);
            
            var outputJson = JsonConvert.SerializeObject(flattenedList);
            //Console.WriteLine(outputJson);

            context.Set("ClaimEstimates", outputJson);

            // ✅ Update Workflow Execution Log
            // TODO: Why was this done?
            /*await _workflowAuditService.UpdateWorkflowCompletionAsync(
                saaSTenantId: _saaSTenantId,
                workflowExecutionPublicKey: _workflowExecutionId
                , success: true, errorMessage: "", retries: 1);*/
        }
        List<FlattenedLineItem> TransformEstimate(ExtractedEstimate extractedEstimates)
        {
            var output = new List<FlattenedLineItem>();
            
            int slNum = 0;

            foreach (var estimateLevel in extractedEstimates.Estimate)
            {
                foreach (var lineItem in estimateLevel.LineItems)
                {
                    output.Add(new FlattenedLineItem
                    {
                        Level = estimateLevel.Level,
                        Section = estimateLevel.Section,
                        Page = estimateLevel.Page,
                        SlNo = slNum + 1,
                        Category = lineItem.Category,
                        Selector = lineItem.Selector,
                        CalculationFactor = lineItem.CalculationFactor,
                        Description = lineItem.Description,
                        Quantity = lineItem.Quantity,
                        RemoveCost = lineItem.RemoveCost,
                        ReplaceCost = lineItem.ReplaceCost,
                        Tax = lineItem.Tax,
                        OverheadAndProfit = lineItem.OverheadAndProfit,
                        TotalCost = lineItem.TotalCost
                    });
                }
            }

            return output;
        }

    }
}
