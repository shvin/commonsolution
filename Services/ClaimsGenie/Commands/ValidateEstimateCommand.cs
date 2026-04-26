using CS.Base.Domain.Claim;
using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.Workflow;
using CS.Infra.OpenAI.Interfaces;
using CS.Services.ClaimsGenie.Entities;
using CS.Services.ClaimsGenie.Interfaces;
using CS.Services.ClaimsGenie.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Commands
{
    public class ValidateEstimateCommand : BaseCommand
    {
        private readonly IWorkflowAuditService _workflowAuditService;
        private readonly string _saaSTenantId;
        private readonly string _workflowExecutionId;
        private readonly IOpenAIValidateEstimateClient _openAIValidateEstimateClient;
        private readonly IClaimService _claimService;
        private readonly string _entityPublicId;
        private readonly string _stepDescription;

        public ValidateEstimateCommand(
            string saaSTenantId, WorkflowTarget target, string workflowExecutionId, string stepDescription
            , string entityPublicId
            , IWorkflowAuditService workflowAuditService
            , IOpenAIValidateEstimateClient openAIValidateEstimateClient
            , IClaimService claimService
            , IAIExecutionContextAccessor aiContextAccessor
            ) : base(saaSTenantId, target, workflowExecutionId, workflowAuditService, aiContextAccessor)
        {
            _workflowAuditService = workflowAuditService;
            _saaSTenantId = saaSTenantId;
            _stepDescription = stepDescription;
            _workflowExecutionId = workflowExecutionId;
            _entityPublicId = entityPublicId;
            _openAIValidateEstimateClient = openAIValidateEstimateClient;
            _claimService = claimService;
        }
        public override string Name => nameof(ValidateEstimateCommand);
        
        public override string Description => _stepDescription;

        protected override async Task ExecuteInternalAsync(WorkflowContext context)
        {
            string estimationGuidelines = @"
Property - Estimating Guidelines
Introduction
The purpose of the Property Estimating Guidelines is to serve as a roadmap for our Property Claims Adjusters. These guidelines are not intended to be exclusive estimating rules, nor is it intended to replace or otherwise alter the terms of the policy. Each claim should be handled on its own merits, according to the terms of the policy, and within the bounds of applicable regulations and specific state requirements. These guidelines are not a substitute for a Property Claims Adjuster’s experience, sound judgment, and common sense. It may be necessary, in certain situations, to handle a file in a manner that differs from these estimating guidelines. File documentation and/or leadership approval should support such decisions. Each claim is unique with many individual intricacies and should be treated as such.
General Guidelines
Headers
Headers are not to be used by any operating companies.
Opening/Closing Statement
Claims should not have Model Opening/Closing Statements (MOS) across the Enterprise. The information that was included in the MOS is included in the Payment Explanation Letter (PAY0014) via Comm Link. The Payment Explanation Letter must be sent with all estimates for all Enterprise Claims.
Overhead and Profit
If complexity of the repairs warrants a general contractor based on substantial coordination, oversight, and supervision; Overhead and Profit should be added to those trades that require coordination, oversight, and supervision. Trades that do not require substantial coordination, oversight and supervision should not include overhead and profit.
Overhead and Profit should not exceed 20% (10% Overhead, 10% Profit), and should not be calculated cumulatively.
Overhead and Profit should not be included on the following types of losses. These types of losses should be broken out into their own separate estimates:
• Water Mitigation/Mold Remediation
• Contents Pack Out/Contents Cleaning
• Dry Cleaning
• Emergency Services
The following trades typically do not require oversight of a general contractor. When making your determination regarding the application of overhead and profit be sure to keep this in mind.
• Appliances
• Cleaning- other than water mitigation, such as post construction clean up
• Content Manipulation
• Demolition
• Fencing
• General Labor
• Roofing
• Siding
• Gutters
• Insulation
• Temporary Repairs
• Permits, Licenses, Fees
If there are other trades involved in the repair that do not warrant a general contractor, overhead and profit will be added only to the line items that require it.
Each claim should be considered on its own merit and complexity of the overall repairs.
Price List
Custom price lists will be used Enterprise wide.
Labor Minimums
No minimum charges should be used as a separate line item on the estimate. If multiple trades are being completed by a tradesman, all labor minimum charges completed by the tradesman must be associated with that trade.
Exceptions below:
• Generally, there should be no labor minimums for: Cleaning, Contents, Demolition, General Labor, Water Mitigation and Bid Items. (The exception would be cleaning of carpet). Adjuster discretion may be used for larger jobs where labor minimums for some of the previous trades may be listed.
• Labor Minimums in Xactimate preferences should remain unchecked – Adjuster needs to review for inclusion if needed.

Bid Items 
A comparable (comp) estimate must be written in Xactimate via the assigned Xactimate estimate or a separate estimate utilizing similar line-item entries with the same price list for any bid that is less than 
$4,000. 
Specialty items are an exception to this rule along with any EMS (emergency service), permits, licenses and/or fees, and any bid item from any <CARRIER> approved vendor. If an adjuster is unable to find similar line items, then a labor and material estimate may be completed. In the event a separate Xactimate estimate 
is utilized, it must be uploaded into ClaimCenter to confirm how the bid item estimate was verified to be 
accurate. The bid item price may then be entered in the original Xactimate estimate as a bid item with the proper Category code and BIDITM as the Selector code. 
Example: HVC BIDITM. The actual cost should be entered and marked as Non-O&P and Exempt (Unless O&P is warranted based on the coordination and supervision of the trade). The description (Desc) should contain the subcontractor information and bid / invoice number. 
Bid items will not be accepted for the following trades, a full line-item entry estimate must always be completed: 
•	• RFG – Roofing 
•	• DRY – Drywall 
•	• PNT – Painting 
•	• FCW – Floor Covering Wood 
•	• Specialty items are also an exception to this rule 

Homeowner Labor Rate 
Homeowner rate is a consideration for any estimate created after July 17th, 2021. 
The Homeowner Labor Rate should only be used as a tool to accurately indemnify the insured for work completed prior to first contact and/or inspection. In cases where the insured performed labor to repair, clean up or prevent further damages, the labor rate used should be set to “Homeowner.” The adjuster should create a line item based on the type of work completed (e.g., mitigation, cleaning, 
content manipulation), change the Selector Code to LAB, and select the “Homeowner” radio button within the Unit Price tab. 
Depreciation 
Apply depreciation following state specific depreciation settings. We will apply a maximum depreciation of 90%. Any deviation should be documented in the claim file.

Depreciation and ACV Settlement 
Depreciate entire estimate based on “Age & Condition” with all replacement items being subject to depreciation. Exception: Claims with a Roof Surface Payment Schedule should be adjusted based on those specific policy provisions in conjunction with state regulations.
NOTE: Under many ISO-based policies, per Loss Settlement language, when RCV falls below $2,500 you still write for depreciation within estimate, but do not deduct for depreciation in payment.
Example: $2,000 RCV, $500 deductible, $200 recoverable depreciation - Depreciation is listed within the estimate, but the check is issued for full RCV less Deductible with payment issued for $1,500. 
California Specific Depreciation Regulations: The state of California has regulations in place to ensure that structural items determined to not typically depreciate over the life of a structure are either not deprecated for purposes of establishing the ACV, or, alternatively, that the file is appropriately documented with the condition of the item and reason it warrants depreciation. Multiple factors should 
be considered when making this determination, including but not limited to, manufacturing processes and material, age, condition, and use. 
Below is a non-exhaustive list of components which generally are considered to NOT depreciate over the life of a structure. Masonry 	Cement/Concrete 	Drywall 
Electrical Wiring 	Insulation 	Interior Lath & Plaster 
Marble/Stone 	Steel/Iron Components 	Floor & Roof Trusses 
Timber Framing 	Plumbing 	Framing & Rough Carpentry 

Code Upgrade 
Code upgrade items should be included within the initial estimate when known and municipality has provided necessary documentation. Code Upgrade line items should be entered in the estimate under Code Upgrade coverage and settled on a ""Paid when incurred"" basis (PWI).
Code Upgrade: Ice and Water Shield 
Ice and Water shield is a requirement in most northern states. Local codes will vary but it is normally calculated as 2’ from the interior of the exterior wall including overhang (excluding unheated buildings). The below states require ice and water shield as a code upgrade; therefore, ice and water shield can be included in estimates upfront. Connecticut 	Minnesota 	Rhode Island 
Idaho 	Montana 	South Dakota 
Illinois 	Nebraska 	Vermont 
Indiana 	New Hampshire 	Washington 
Iowa 	New Jersey 	West Virginia 
Maine 	New York 	Wisconsin 
Maryland 	North Dakota 	Wyoming 
Massachusetts 	Ohio 
Michigan 	Oregon 
Pennsylvania 

Grouping Trees 
A trade-based grouping tree is required for all exterior losses. Interior losses are room based. Adjusters may choose to create their own trade-based tree or utilize the AmFam Grouping tree. 
Report – Print View Estimate 
All enterprise companies will use ""Final Draft w/Age, Life and Condition.”
Interior Guidelines 
Water Mitigation 
Adjusters can write mitigation/clean up portion up to $1,500 if no mitigation company is involved. 
If a mitigation company is onsite or will be involved, do not write the mitigation portion as it will be 
invoiced and reviewed. Water mitigation invoices below applicable thresholds can be reviewed by the adjuster. 
Referrals for water mitigation invoices for Program and Non-Program Vendors should be handled as follows: 
Program Vendors – Enterprise ClaimCenter (ECC) will automatically send a Wardlaw referral 
through ECC services/Xactanalysis when the vendor uploads an estimate that exceeds a 
particular threshold. The threshold is specific to the vendor involved and may vary. 
Breakdown by vendor: 
•	• Alacrity: ≥ $5,000 
•	• ServiceMaster ≥ $5,000 
•	• ServPro ≥ $5,000 
•	• BrightServ ≥ $5,000 

Non-Program Vendors – Invoices received from non-program vendors do NOT create an 
automatic referral and require a manual referral to be sent to Wardlaw. Any non-program invoice 
that equals or exceeds $2,500 must be sent to Wardlaw for review. 
Exception: Sewer Back-Up/Sump Overflow limit of $5,000 or less. If the endorsement limit will clearly be 
exceeded, adjuster can write estimate, including mitigation, up to the $5,000 limit. 
Content Manipulation 
Based on size of room. If additional labor hours are needed due to large contents or number of contents, proper documentation is required. 
Flooring/ITEL Valuation 
Standard grade (AV-) should be used upfront on all flooring claims. All flooring greater than Standard grade (AV-) requires ITEL sample. There is no minimum SF requirement for taking an ITEL sample on flooring. If ITEL sample is taken because grade is greater than STD (AV-), adjuster will use line item ""FC_NFCP"" in initial estimate to account for the removal and install. Material cost will be added once ITEL is received to accurately account for material cost without creating confusion for the customer/contractor.
Flooring Breaks 
Flooring Thresholds: replacement of flooring material stops at door threshold or any ""break"" of flooring material. The only exception would be sanding/refinishing of hardwood flooring. For sanding/refinishing of wood floors, if there is no designated break of flooring (e.g., transition strip, stain color change), adjusters may continue extending the scope of the refinishing to another room or until a break exists. 
Drywall/Texture 
Separate line items should be used for drywall & texture. Additional texturing may be included to account for a uniform appearance necessary to complete the repairs. When needed, the estimate should include only one drywall patch per room. If more than one patch is required, use the necessary SF for repairs. 
Painting/Staining Trim 
The trim should be painted or stained when it is directly damaged or when needed for matching purposes. The painting of new trim should be two coats. When detaching and resetting trim only apply one coat. 
Painting/Masking 
Paint actual damage with PNT SP and all other undamaged walls/ceilings that require painting at PNT P (1 coat). Masking may be used when appropriate based on necessary repairs. Mask using SF of walls (PNT MASKSF) or LF of perimeter of room (PNT MASKLF). Also, can include drop cloth for floor protection, if needed (PNT MASKSF>). If separate masking/covering is required for repair, proper documentation is required within the file. 
Exterior Guidelines 
Ladder Assist and Drone Usage 
Drone or ladder assists can be used when needed based on pitch and height. The minimum pitch for vendor use is 8/12 or greater, and/or unsafe roof or situation exists. When a vendor is used, the field adjuster is required to meet onsite with them to aid in inspections and provide appropriate customer service.
Ladder and Planks 
It is possible a contractor will need to use equipment such as standard ladders, jacks, and planks during repairs. The Xactimate labor yield assumption addresses the average time necessary for normal one- or two-story applications, including the set up and use of this equipment as needed where the ladder scaffold platform does not exceed 20 feet. Adjusters should consider additional estimate line items when platform heights exceed 20 feet. 
Roofing Macros 
Roof macros are available within our Xactimate profile and should be utilized on all applicable claims to support compliance with our estimating guidelines. The appropriate roofing macro should be utilized based on policy and roof material. 
Roofing Thresholds 
HAIL: 8 hits per test SQ to replace the slope. Need 50% or more of the roof damaged to replace the entire roof. If replacement % equals 50% there must be 3 hits in a test SQ on any other slope to exceed the 50% threshold. Replacement of the ridge between slopes should not be considered- ridge does not constitute damage to other slopes. 
WIND: 50% repair vs. replace threshold per facet and 75% of facets being replaced to replace entire roof. (DMG eval & wind calc are only required if needed, however, proper photo/note documentation is required to justify the repair/replace decision). 
Asphalt Shingle Line Items 
The Estimate should include these three-line items: 
1. Tear off (RFG ARMVN, includes no haul off)- separate dumpster line item will be added based on size of roof (See reference chart below) 
2. Material (refer to Roof Waste section) 
3. Install (refer to Roof Waste section) 

Felt and Ice and Water Shield 
When including ice and water shield (IWS) on a roof, the SF of the IWS should be deducted from the felt SF.
Roof Waste & Hip, Ridge, and Starter 
If there is a roof sketch in Xactimate, whether created by the adjuster, vendor or otherwise, the Roof Waste Auto Calculator should be utilized. Please review the Roof Waste Auto Calculator Job Aide for information on the use of this tool. 
If there is no roof sketch in Xactimate, the adjuster should calculate the waste as outlined below: 
•	• 5% waste should be added for roofs with 8 slopes or less 
•	• 10% waste should be added for roofs with more than 8 slopes 

If it is determined more than 10% waste is warranted, the file must be documented to reflect this reasoning.
NOTE: A separate line item for ridge cap shingles will need to be added on estimates involving laminate/architectural shingle roofs as these types of shinglescannot be cut and reused as a ridge cap and are not included in the auto-waste tool.
Vents, Drip Edge, and Flashings 
Vents and Drip Edge are written for replacement if the entire roof is being replaced or on a facet that is being replaced. Vents and Drip Edge are added as replace only, not as R&R as most vents and drip edge will come off with the shingle tear off. Chimney flashing, chimney cap/chase cover, step/counter flashing, skylight flashing, and power attic vents will only be replaced if damaged or will be damaged w/removal (file documentation required). These line items will be included as R&R as they will not be torn off with shingle tear off. 
Document ALL non-damaged and damaged vents/soft metals (roof & exterior) with photos and notes.
Vents, Drip Edge, and Flashings 
Vents and Drip Edge are written for replacement if the entire roof is being replaced or on a facet that is being replaced. Vents and Drip Edge are added as replace only, not as R&R as most vents and drip edge will come off with the shingle tear off. Chimney flashing, chimney cap/chase cover, step/counter flashing, skylight flashing, and power attic vents will only be replaced if damaged or will be damaged w/removal (file documentation required). These line items will be included as R&R as they will not be torn off with shingle tear off. 
Document ALL non-damaged and damaged vents/soft metals (roof & exterior) with photos and notes.
Fanfold Insulation, House Wrap and Rigid Foam Insulation used as Sheathing 
Fanfold insulation should only be replaced if compromised by siding removal or when it is attached to the siding. Tear-off of fanfold is allowed if compromised by tear-off of siding, except when it is attached directly to the aluminum or metal siding. An adjuster is required to document that the fanfold exists. 
House wrap would be replaced if compromised by siding removal due to nail and fastener holes related to the siding. (Replacement Only). 
The Celotex/rigid foam sheathing does not require replacement if it is not directly damaged, or it can no longer function as designed due to tear-off of the siding. If damage exists to the rigid insulation panels, then consider replacement of the damaged area only. 
Obsolete Building Materials 
In the case that obsolete building material requires repair and/or replacement because of a covered loss: 
1. Closely review state regulations and policy language to determine if obsolete building materials can 

be written with modern building materials of like kind and quality. 
2. If the policy and state regulations allow for the repair estimate to include modern building material, the adjuster should ensure this is discussed with the insured at the earliest opportunity and their Xactimate estimate includes “F9” notes further explaining the use of modern building materials. 

Debris Removal 
Based on the amount of debris from repair/replacement. No debris removal should be figured for metal items as there is salvage built into the material. 
Roofing: debris removal not included in roofing line item, add separate line item for roofing debris removal based on roof size & debris. (See below for debris chart) 
Debris Line Items 
DMO_CAR (used for small losses with minimum repairs) 
DMO_PU (Less than 7 SQ shingles, up to ½ ton of debris) 
DMO_DTRUCK (7-15 SQ shingles, ½ to 1 ton of debris) 
DMO_DUMP< (12yards, 16-30 SQ shingles, 1-3 tons of debris) 
DMO_DUMP (20 yards, 31-50 SQ shingles, 4-5 tons of debris) 
DMO_DUMP> (30 yards, 51-75 SQ shingles, 5-7 tons of debris) 
DMO_DUMP>> (40 yards, >75 SQ shingles, 7-8 tons of debris)

";

            string claimEstimates = context.Get<string>("ClaimEstimates");

            List<FlattenedLineItem> cEstList = JsonConvert.DeserializeObject<List<FlattenedLineItem>>(claimEstimates);

            int i = 0;
            foreach (FlattenedLineItem est in cEstList)
            {
                if (i >= 8) 
                    // Exit the loop
                    break;

                i = i + 1;
                ExtractedValidationResult extractedValidationResult =
                await _openAIValidateEstimateClient.ValidateEstimateAgainstGuidelinesAsync(est, estimationGuidelines);

                //Console.WriteLine(JsonConvert.SerializeObject(extractedValidationResult));

                await _claimService.UpdateValidationResultInEstimateLineItemAsync(
                    _saaSTenantId, est.EstimateLineItemRowKey,
                    est.SlNo, est.Category, extractedValidationResult, "system");

                Task.Delay(TimeSpan.FromMinutes(1));
            }

            await _claimService.SetClaimToEstimateValidatedAsync(_saaSTenantId, _entityPublicId);

            /*await _claimService.CreateClaimEstimateAndLinesAsync(_saaSTenantId, "system", extractedEstimates);

            var flattenedList = TransformEstimate(extractedEstimates);
            
            var outputJson = JsonConvert.SerializeObject(flattenedList);
            Console.WriteLine(outputJson);

            context.Set("ClaimEstimates", outputJson);*/

            // ✅ Update Workflow Execution Log
            // TODO: Why was this done?
            /*await _workflowAuditService.UpdateWorkflowCompletionAsync(
                saaSTenantId: _saaSTenantId,
                workflowExecutionPublicKey: _workflowExecutionId
                , success: true, errorMessage: "", retries: 1);*/
        }
    }
}
