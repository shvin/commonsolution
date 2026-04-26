using CS.Base.Domain.Claim;
using CS.Base.Helpers.OpenAI;
using CS.Base.Interfaces.Llm;
using CS.Base.Interfaces.OpenAI;
using CS.Base.Settings;
using CS.Infra.OpenAI.Helpers;
using CS.Infra.OpenAI.Interfaces;
using CS.Infra.OpenAI.Models;
using CS.Infrastructure.Http.Interfaces;
using Microsoft.Extensions.Options;
using Microsoft.Graph.Models;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Clients
{
    public class OpenAIExtractFNOLClient : OpenAIClientBase, IOpenAIExtractFNOLClient
    {
        string enrichmentJson = @"
[
	{
		""Loss Description"": ""Krish slipped and fell at Ramanathan PLC"",
		""Cause of loss claimed"": ""Uneven floor"",
		""Weather Conditions"": ""Clear"",
		""Lighting Conditions"": ""Adequate"",
		""Surface Type"": ""Tile"",
		""Surface Conditions"": ""Slippery"",
		""Indoors or Outdoors"": ""Outdoors"",
		""Day or Night"": ""Night"",
		""Date of Loss"": ""2024-03-29 00:00:00"",
		""Time of Loss"": ""15:58"",
		""Footwear worn"": ""Work boots"",
		""Activity at time of loss"": ""Walking to car"",
		""Witnesses"": ""Yes"",
		""When was loss reported"": ""23 hours later"",
		""Attorney Represented?"": ""No"",
		""Name_of_attorney_Claimant"": ""Samantha Bennett"",
		""Name_of_Law_Firm_Claimant"": ""Golden Gate Premises Law Group"",
		""Loss_Location"": ""3368 Elm St, San Francisco, CA 89042"",
		""Insured"": ""Galleria Mall  - Sacramento #001"",
		""Maintenance schedule"": ""Monthly"",
		""Safety_protocols_in_place"": 0,
		""Surveillance_footage_available"": 1,
		""History_of_losses"": ""None recorded"",
		""Full_time_cleaning_staff"": 1,
		""Claimant Age"": 65,
		""Claimant Height"": ""6'7\""\"""",
		""Claimant Weight"": ""69 kg"",
		""Glasses?"": ""No"",
		""Mobility devices?"": ""No"",
		""Alcohol_or_Drug_impairment"": 0,
		""Prior_claim_history"": 0,
		""Pre_existing_conditions"": 0,
		""Prior_injuries"": 0,
		""Ambulance_Called"": 1,
		""Transported_to_Hospital"": 1,
		""Left_scene_under_own_care"": 0,
		""Extent_of_injuries_claimed"": ""Severe"",
		""Treatment provided on scene"": ""First aid"",
		""Post injury treatments"": ""Hospitalization"",
		""Timeline of treatment"": ""9 months"",
		""Causation of injuries"": ""Injury consistent with dislocated shoulder after fall"",
		""Employed_at_time_of_loss"": 1,
		""Current_work_status"": ""On leave"",
		""Any ensuing disability"": ""Temporary partial disability"",
		""Date_of_Loss"": ""2024-09-09 00:00:00"",
		""Report_Date"": ""2024-09-19 00:00:00"",
		""Lag_Days_Loss_to_Report"": 20,
		""Jurisdiction"": ""CA"",
		""Loss_State"": ""CA"",
		""Venue_Type"": ""Mall"",
		""Injury_Type"": ""Head Injury"",
		""Injury_Severity"": ""Severe"",
		""Surgery_Required"": 1,
		""Hospital_Days"": 9,
		""Lost_Work_Days"": 39,
		""Admitted_Liability"": 1,
		""Witness_Count"": 4,
		""CCTV_Available"": 1,
		""Attorney_Represented"": 1,
		""Prior_Claims_Count"": 2,
		""Medical_Provider"": ""ER / Trauma Center"",
		""Medical_Expenses"": 4746.051978,
		""Final_Settlement_Amount"": 5170.083377,
		""Legal_Fees_and_Expenses"": 8497.592748,
		""Initial_Claim_Amount"": 28339.07861,
		""Reserve_Changes_Count"": 5,
		""Reserve_Spike_Q1"": 130.3,
		""Reserve_Spike_Q2"": 106.8,
		""Reserve_Spike_Q3"": 42.3,
		""Reserve_Spike_Q4"": 178,
		""State_Historical_Litigation_Rate"": 0.21,
		""Jurisdiction_Litigiousness_Score"": 0.65,
		""Provider_Historical_Litigation_Rate"": 0.25,
		""Provider_Historical_Severity_Rate"": 0.3,
		""Loss_Description"": ""Shopper struck by falling display item. The incident occurred in the morning at the escalator landing. Nearby, CCTV coverage was limited. ambulance transported to ER. Claimant reported swelling developing overnight."",
		""Causation_of_injuries"": ""Unsafe display arrangement"",
		""TXT_Fall_From_Height"": 0,
		""TXT_Head_Injury"": 0,
		""TXT_Fracture"": 0,
		""TXT_Major_Treatment"": 0,
		""TXT_Negligence"": 1,
		""TXT_Footwear_Mention"": 0,
		""Claim_ID"": ""C0001"",
		""Venue_Risk"": 0.55,
		""Injury_Weight"": 0.85,
		""Extent_Weight"": 1,
		""Treatment_provided_on_scene"": ""Security assisted, EMT applied neck brace, transported to trauma center."",
		""Post_injury_treatments"": ""CT scan, admitted for head injury observation, later discharged."",
		""Treatment_Scene_Weight"": 0.3,
		""Post_Treatment_Weight"": 0.4,
		""Litigation_Score_0_100"": 74.8,
		""Severity_Score_0_100"": 74.2,
		""High_Litigation_Flag"": 0,
		""High_Severity_Flag"": 0,
		""Reserve_Changes_Bin"": ""5+ (very high)"",
		""Reserve_Spikes_Pct_List"": ""130%, 107%, 42%, 178%"",
		""Type_of_Loss"": ""Falling Merchandise"",
		""Medical_Provider_Name"": ""Baylor University Medical Center"",
		""Claimant_Name"": ""Betty White"",
		""Fraud_Alert_Score_0_100"": 0,
		""Fraud_Alert_Flag"": 0,
		""Initial_Reserve_Amount"": 130676,
		""Claims_Settlement_Amount"": 241935,
		""Medical_Expenses_Total"": 86431,
		""Legal_Expenses_Total"": 100069,
		""Other_Expenses_Total"": 15997,
		""Reserve_Spike_Q1_pct"": 24.8,
		""Reserve_Spike_Q2_pct"": 14.8,
		""Reserve_Spike_Q3_pct"": 80.3,
		""Reserve_Spike_Q4_pct"": 36.6,
		""Total_Claim_Cost"": 366878,
		""Litigated_Historically"": 1,
		""Policy_Number"": ""GV-PL-7828"",
		""Name_of_attorney_Defense"": ""James Quinn"",
		""Name_of_Law_Firm_Defense"": ""Golden Gate Retail Defense Group"",
		""EXT_Claimant_Prior_Claims_Count"": 4,
		""EXT_Claimant_Prior_Litigation_Flag"": """",
		""EXT_Provider_Fraud_Flag"": 0,
		""EXT_Provider_Avg_Billing_Index"": 1.12,
		""EXT_Attorney_Litigation_Frequency_Index"": 0.71,
		""EXT_Attorney_Fraud_Alert_Flag"": """",
		""EXT_State_Fraud_Intensity_Index"": 0.84,
		""EXT_Weather_Match_Flag"": """",
		""EXT_OSINT_Contradiction_Flag"": """",
		""EXT_External_Fraud_Risk_Score"": 46.3,
		""Fraud_Ensemble_Score_0_100"": 18.5,
		""Fraud_Ensemble_Flag"": 0
	},
	{
		""Loss Description"": ""Indrans slipped and fell at Sangha, Raman and Tailor"",
		""Cause of loss claimed"": ""Uneven floor"",
		""Weather Conditions"": ""Clear"",
		""Lighting Conditions"": ""Bright fluorescent"",
		""Surface Type"": ""Vinyl"",
		""Surface Conditions"": ""Dry"",
		""Indoors or Outdoors"": ""Indoors"",
		""Day or Night"": ""Day"",
		""Date of Loss"": ""2024-09-12 00:00:00"",
		""Time of Loss"": ""19:05"",
		""Footwear worn"": ""Sneakers"",
		""Activity at time of loss"": ""Walking to car"",
		""Witnesses"": ""No"",
		""When was loss reported"": ""17 hours later"",
		""Attorney Represented?"": ""Yes"",
		""Name_of_attorney_Claimant"": """",
		""Name_of_Law_Firm_Claimant"": """",
		""Loss_Location"": ""9781 Maple Ave, Chicago, IL 55178"",
		""Insured"": ""UPS Supply Chain  - Springfield #001"",
		""Maintenance schedule"": ""Monthly"",
		""Safety_protocols_in_place"": 1,
		""Surveillance_footage_available"": 1,
		""History_of_losses"": ""None recorded"",
		""Full_time_cleaning_staff"": 0,
		""Claimant Age"": 61,
		""Claimant Height"": ""6'2\""\"""",
		""Claimant Weight"": ""86 kg"",
		""Glasses?"": ""No"",
		""Mobility devices?"": ""No"",
		""Alcohol_or_Drug_impairment"": 0,
		""Prior_claim_history"": 1,
		""Pre_existing_conditions"": 0,
		""Prior_injuries"": 0,
		""Ambulance_Called"": 1,
		""Transported_to_Hospital"": 0,
		""Left_scene_under_own_care"": 1,
		""Extent_of_injuries_claimed"": ""Moderate"",
		""Treatment provided on scene"": ""Bandaging"",
		""Post injury treatments"": ""Bandaging"",
		""Timeline of treatment"": ""1 month"",
		""Causation of injuries"": ""Injury consistent with fractured wrist after fall"",
		""Employed_at_time_of_loss"": 1,
		""Current_work_status"": ""Working"",
		""Any ensuing disability"": ""Permanent disability"",
		""Date_of_Loss"": ""2024-09-09 00:00:00"",
		""Report_Date"": ""2024-09-13 00:00:00"",
		""Lag_Days_Loss_to_Report"": 15,
		""Jurisdiction"": ""IL"",
		""Loss_State"": ""IL"",
		""Venue_Type"": ""Warehouse"",
		""Injury_Type"": ""Back Strain"",
		""Injury_Severity"": ""Moderate"",
		""Surgery_Required"": 0,
		""Hospital_Days"": 1,
		""Lost_Work_Days"": 16,
		""Admitted_Liability"": 1,
		""Witness_Count"": 0,
		""CCTV_Available"": 1,
		""Attorney_Represented"": 0,
		""Prior_Claims_Count"": 1,
		""Medical_Provider"": ""Urgent Care"",
		""Medical_Expenses"": 1183.774681,
		""Final_Settlement_Amount"": 1577.290603,
		""Legal_Fees_and_Expenses"": 5998.829578,
		""Initial_Claim_Amount"": 4655.118197,
		""Reserve_Changes_Count"": 2,
		""Reserve_Spike_Q1"": 42.1,
		""Reserve_Spike_Q2"": 74.8,
		""Reserve_Spike_Q3"": 43.1,
		""Reserve_Spike_Q4"": 68.8,
		""State_Historical_Litigation_Rate"": 0.14,
		""Jurisdiction_Litigiousness_Score"": 0.4,
		""Provider_Historical_Litigation_Rate"": 0.13,
		""Provider_Historical_Severity_Rate"": 0.27,
		""Loss_Description"": ""Worker tripped in loading dock. The incident occurred in the late evening in the loading dock. Nearby, CCTV coverage was limited. claimant self-transported to urgent care. Claimant reported loss of work for several days."",
		""Causation_of_injuries"": ""Obstructed walkway"",
		""TXT_Fall_From_Height"": 0,
		""TXT_Head_Injury"": 0,
		""TXT_Fracture"": 0,
		""TXT_Major_Treatment"": 0,
		""TXT_Negligence"": 0,
		""TXT_Footwear_Mention"": 0,
		""Claim_ID"": ""C0002"",
		""Venue_Risk"": 0.55,
		""Injury_Weight"": 0.85,
		""Extent_Weight"": 0.2,
		""Treatment_provided_on_scene"": ""On-site medic provided first aid, EMT transported claimant for safety."",
		""Post_injury_treatments"": ""Back strain treated conservatively, physical therapy prescribed."",
		""Treatment_Scene_Weight"": 0.6,
		""Post_Treatment_Weight"": 0.4,
		""Litigation_Score_0_100"": 14.6,
		""Severity_Score_0_100"": 23.1,
		""High_Litigation_Flag"": 0,
		""High_Severity_Flag"": 0,
		""Reserve_Changes_Bin"": ""2–3 (moderate)"",
		""Reserve_Spikes_Pct_List"": ""42%, 75%, 43%, 69%"",
		""Type_of_Loss"": ""Slip/Trip"",
		""Medical_Provider_Name"": ""NextCare Urgent Care"",
		""Claimant_Name"": ""Robert Hernandez"",
		""Fraud_Alert_Score_0_100"": 16.1,
		""Fraud_Alert_Flag"": 0,
		""Initial_Reserve_Amount"": 21150,
		""Claims_Settlement_Amount"": 13287,
		""Medical_Expenses_Total"": 31967,
		""Legal_Expenses_Total"": 0,
		""Other_Expenses_Total"": 1897,
		""Reserve_Spike_Q1_pct"": 19.4,
		""Reserve_Spike_Q2_pct"": 18.1,
		""Reserve_Spike_Q3_pct"": 43.3,
		""Reserve_Spike_Q4_pct"": 25.6,
		""Total_Claim_Cost"": 55389,
		""Litigated_Historically"": 0,
		""Policy_Number"": ""GV-PL-2679"",
		""Name_of_attorney_Defense"": """",
		""Name_of_Law_Firm_Defense"": """",
		""EXT_Claimant_Prior_Claims_Count"": 0,
		""EXT_Claimant_Prior_Litigation_Flag"": """",
		""EXT_Provider_Fraud_Flag"": """",
		""EXT_Provider_Avg_Billing_Index"": 1.18,
		""EXT_Attorney_Litigation_Frequency_Index"": 0.34,
		""EXT_Attorney_Fraud_Alert_Flag"": 0,
		""EXT_State_Fraud_Intensity_Index"": 0.58,
		""EXT_Weather_Match_Flag"": 0,
		""EXT_OSINT_Contradiction_Flag"": 0,
		""EXT_External_Fraud_Risk_Score"": 18.6,
		""Fraud_Ensemble_Score_0_100"": 17.1,
		""Fraud_Ensemble_Flag"": 0
	},
	{
		""Loss Description"": ""Aarush slipped and fell at Sachdeva Group"",
		""Cause of loss claimed"": ""Ripped carpet"",
		""Weather Conditions"": ""Clear"",
		""Lighting Conditions"": ""Dim"",
		""Surface Type"": ""Gravel"",
		""Surface Conditions"": ""Wet"",
		""Indoors or Outdoors"": ""Indoors"",
		""Day or Night"": ""Day"",
		""Date of Loss"": ""2024-12-19 00:00:00"",
		""Time of Loss"": ""12:18"",
		""Footwear worn"": ""Sandals"",
		""Activity at time of loss"": ""Talking on phone"",
		""Witnesses"": ""Yes"",
		""When was loss reported"": ""11 hours later"",
		""Attorney Represented?"": ""Yes"",
		""Name_of_attorney_Claimant"": """",
		""Name_of_Law_Firm_Claimant"": """",
		""Loss_Location"": ""7046 Elm St, Cleveland, OH 93220"",
		""Insured"": ""AvalonBay Communities  - Akron #001"",
		""Maintenance schedule"": ""Hourly"",
		""Safety_protocols_in_place"": 1,
		""Surveillance_footage_available"": 1,
		""History_of_losses"": ""None recorded"",
		""Full_time_cleaning_staff"": 0,
		""Claimant Age"": 52,
		""Claimant Height"": ""5'7\""\"""",
		""Claimant Weight"": ""74 kg"",
		""Glasses?"": ""Yes"",
		""Mobility devices?"": ""Yes"",
		""Alcohol_or_Drug_impairment"": 0,
		""Prior_claim_history"": 1,
		""Pre_existing_conditions"": 0,
		""Prior_injuries"": 1,
		""Ambulance_Called"": 0,
		""Transported_to_Hospital"": 1,
		""Left_scene_under_own_care"": 0,
		""Extent_of_injuries_claimed"": ""Severe"",
		""Treatment provided on scene"": ""Bandaging"",
		""Post injury treatments"": ""Hospitalization"",
		""Timeline of treatment"": ""9 months"",
		""Causation of injuries"": ""Injury consistent with dislocated shoulder after fall"",
		""Employed_at_time_of_loss"": 1,
		""Current_work_status"": ""Working"",
		""Any ensuing disability"": ""Permanent disability"",
		""Date_of_Loss"": ""2024-05-19 00:00:00"",
		""Report_Date"": ""2024-05-21 00:00:00"",
		""Lag_Days_Loss_to_Report"": 2,
		""Jurisdiction"": ""OH"",
		""Loss_State"": ""OH"",
		""Venue_Type"": ""Apartment"",
		""Injury_Type"": ""Broken Arm"",
		""Injury_Severity"": ""Severe"",
		""Surgery_Required"": 1,
		""Hospital_Days"": 12,
		""Lost_Work_Days"": 25,
		""Admitted_Liability"": 1,
		""Witness_Count"": 1,
		""CCTV_Available"": 1,
		""Attorney_Represented"": 0,
		""Prior_Claims_Count"": 0,
		""Medical_Provider"": ""Urgent Care"",
		""Medical_Expenses"": 1138.962651,
		""Final_Settlement_Amount"": 1155.625091,
		""Legal_Fees_and_Expenses"": 4473.588207,
		""Initial_Claim_Amount"": 8258.096003,
		""Reserve_Changes_Count"": 1,
		""Reserve_Spike_Q1"": 0,
		""Reserve_Spike_Q2"": 8.5,
		""Reserve_Spike_Q3"": 12.2,
		""Reserve_Spike_Q4"": 7.3,
		""State_Historical_Litigation_Rate"": 0.12,
		""Jurisdiction_Litigiousness_Score"": 0.45,
		""Provider_Historical_Litigation_Rate"": 0.07,
		""Provider_Historical_Severity_Rate"": 0.12,
		""Loss_Description"": ""Tenant fell on broken stair. The incident occurred in the evening in the stairwell. Nearby, staff response was delayed. on-site first aid provided. Claimant reported lacerations requiring stitches."",
		""Causation_of_injuries"": ""Poor building maintenance"",
		""TXT_Fall_From_Height"": 1,
		""TXT_Head_Injury"": 0,
		""TXT_Fracture"": 0,
		""TXT_Major_Treatment"": 0,
		""TXT_Negligence"": 0,
		""TXT_Footwear_Mention"": 0,
		""Claim_ID"": ""C0003"",
		""Venue_Risk"": 0.65,
		""Injury_Weight"": 0.9,
		""Extent_Weight"": 0.45,
		""Treatment_provided_on_scene"": ""Building security and EMT immobilized limb before transport."",
		""Post_injury_treatments"": ""X-rays confirmed fracture, orthopedic surgery followed by physiotherapy."",
		""Treatment_Scene_Weight"": 0.1,
		""Post_Treatment_Weight"": 0.1,
		""Litigation_Score_0_100"": 8.3,
		""Severity_Score_0_100"": 56.1,
		""High_Litigation_Flag"": 0,
		""High_Severity_Flag"": 0,
		""Reserve_Changes_Bin"": ""0–1 (very low)"",
		""Reserve_Spikes_Pct_List"": ""0%, 8%, 12%, 7%"",
		""Type_of_Loss"": ""Stairway Fall"",
		""Medical_Provider_Name"": ""Urgent Care of America"",
		""Claimant_Name"": ""John Perez"",
		""Fraud_Alert_Score_0_100"": 51.6,
		""Fraud_Alert_Flag"": 0,
		""Initial_Reserve_Amount"": 14482,
		""Claims_Settlement_Amount"": 8657,
		""Medical_Expenses_Total"": 91113,
		""Legal_Expenses_Total"": 0,
		""Other_Expenses_Total"": 1519,
		""Reserve_Spike_Q1_pct"": 30.8,
		""Reserve_Spike_Q2_pct"": 45.8,
		""Reserve_Spike_Q3_pct"": 7.7,
		""Reserve_Spike_Q4_pct"": 47.5,
		""Total_Claim_Cost"": 103524,
		""Litigated_Historically"": 0,
		""Policy_Number"": ""GV-PL-7177"",
		""Name_of_attorney_Defense"": """",
		""Name_of_Law_Firm_Defense"": """",
		""EXT_Claimant_Prior_Claims_Count"": 4,
		""EXT_Claimant_Prior_Litigation_Flag"": """",
		""EXT_Provider_Fraud_Flag"": 0,
		""EXT_Provider_Avg_Billing_Index"": 0.79,
		""EXT_Attorney_Litigation_Frequency_Index"": """",
		""EXT_Attorney_Fraud_Alert_Flag"": """",
		""EXT_State_Fraud_Intensity_Index"": 0.44,
		""EXT_Weather_Match_Flag"": 1,
		""EXT_OSINT_Contradiction_Flag"": """",
		""EXT_External_Fraud_Risk_Score"": 26,
		""Fraud_Ensemble_Score_0_100"": 41.4,
		""Fraud_Ensemble_Flag"": 0
	},
	{
		""Loss Description"": ""Drishya slipped and fell at Balan LLC"",
		""Cause of loss claimed"": ""Wet marble"",
		""Weather Conditions"": ""Humid"",
		""Lighting Conditions"": ""Adequate"",
		""Surface Type"": ""Tile"",
		""Surface Conditions"": ""Uneven"",
		""Indoors or Outdoors"": ""Outdoors"",
		""Day or Night"": ""Night"",
		""Date of Loss"": ""2025-01-27 00:00:00"",
		""Time of Loss"": ""19:32"",
		""Footwear worn"": ""Sandals"",
		""Activity at time of loss"": ""Pushing cart"",
		""Witnesses"": ""No"",
		""When was loss reported"": ""32 hours later"",
		""Attorney Represented?"": ""Yes"",
		""Name_of_attorney_Claimant"": """",
		""Name_of_Law_Firm_Claimant"": """",
		""Loss_Location"": ""829 Broadway, Springfield, CO 13192"",
		""Insured"": ""CBRE Offices  - Denver #001"",
		""Maintenance schedule"": ""Monthly"",
		""Safety_protocols_in_place"": 0,
		""Surveillance_footage_available"": 1,
		""History_of_losses"": ""None recorded"",
		""Full_time_cleaning_staff"": 0,
		""Claimant Age"": 68,
		""Claimant Height"": ""5'10\""\"""",
		""Claimant Weight"": ""70 kg"",
		""Glasses?"": ""No"",
		""Mobility devices?"": ""No"",
		""Alcohol_or_Drug_impairment"": 0,
		""Prior_claim_history"": 0,
		""Pre_existing_conditions"": 1,
		""Prior_injuries"": 0,
		""Ambulance_Called"": 1,
		""Transported_to_Hospital"": 1,
		""Left_scene_under_own_care"": 0,
		""Extent_of_injuries_claimed"": ""Severe"",
		""Treatment provided on scene"": ""First aid"",
		""Post injury treatments"": ""Physiotherapy"",
		""Timeline of treatment"": ""1 month"",
		""Causation of injuries"": ""Injury consistent with fractured wrist after fall"",
		""Employed_at_time_of_loss"": 1,
		""Current_work_status"": ""Working"",
		""Any ensuing disability"": ""Temporary partial disability"",
		""Date_of_Loss"": ""2024-06-27 00:00:00"",
		""Report_Date"": ""2024-07-07 00:00:00"",
		""Lag_Days_Loss_to_Report"": 1,
		""Jurisdiction"": ""CO"",
		""Loss_State"": ""CO"",
		""Venue_Type"": ""Office"",
		""Injury_Type"": ""Head Injury"",
		""Injury_Severity"": ""Severe"",
		""Surgery_Required"": 1,
		""Hospital_Days"": 6,
		""Lost_Work_Days"": 59,
		""Admitted_Liability"": 0,
		""Witness_Count"": 0,
		""CCTV_Available"": 1,
		""Attorney_Represented"": 0,
		""Prior_Claims_Count"": 0,
		""Medical_Provider"": ""ER / Trauma Center"",
		""Medical_Expenses"": 467.8612283,
		""Final_Settlement_Amount"": 398.2086978,
		""Legal_Fees_and_Expenses"": 2431.468468,
		""Initial_Claim_Amount"": 5154.802786,
		""Reserve_Changes_Count"": 1,
		""Reserve_Spike_Q1"": 6.5,
		""Reserve_Spike_Q2"": 13.5,
		""Reserve_Spike_Q3"": 11.4,
		""Reserve_Spike_Q4"": 7.2,
		""State_Historical_Litigation_Rate"": 0,
		""Jurisdiction_Litigiousness_Score"": 0.5,
		""Provider_Historical_Litigation_Rate"": 0.08,
		""Provider_Historical_Severity_Rate"": 0.12,
		""Loss_Description"": ""Employee hit by falling ceiling tile. The incident occurred in the morning at the main entrance walkway. Nearby, staff response was delayed. EMT called to scene. Claimant reported loss of work for several days."",
		""Causation_of_injuries"": ""Poor maintenance oversight"",
		""TXT_Fall_From_Height"": 0,
		""TXT_Head_Injury"": 0,
		""TXT_Fracture"": 0,
		""TXT_Major_Treatment"": 0,
		""TXT_Negligence"": 1,
		""TXT_Footwear_Mention"": 0,
		""Claim_ID"": ""C0004"",
		""Venue_Risk"": 0.55,
		""Injury_Weight"": 0.9,
		""Extent_Weight"": 0.2,
		""Treatment_provided_on_scene"": ""Colleagues called EMT, neck brace applied on scene."",
		""Post_injury_treatments"": ""Head trauma evaluated with CT scan, short observation at hospital."",
		""Treatment_Scene_Weight"": 0.1,
		""Post_Treatment_Weight"": 0.6,
		""Litigation_Score_0_100"": 24.1,
		""Severity_Score_0_100"": 54.4,
		""High_Litigation_Flag"": 0,
		""High_Severity_Flag"": 0,
		""Reserve_Changes_Bin"": ""0–1 (very low)"",
		""Reserve_Spikes_Pct_List"": ""6%, 14%, 11%, 7%"",
		""Type_of_Loss"": ""Falling Object"",
		""Medical_Provider_Name"": ""Tampa General Hospital"",
		""Claimant_Name"": ""Matthew Brown"",
		""Fraud_Alert_Score_0_100"": 51.6,
		""Fraud_Alert_Flag"": 0,
		""Initial_Reserve_Amount"": 12010,
		""Claims_Settlement_Amount"": 7763,
		""Medical_Expenses_Total"": 97347,
		""Legal_Expenses_Total"": 0,
		""Other_Expenses_Total"": 969,
		""Reserve_Spike_Q1_pct"": 38.6,
		""Reserve_Spike_Q2_pct"": 29.3,
		""Reserve_Spike_Q3_pct"": 41.1,
		""Reserve_Spike_Q4_pct"": 14.6,
		""Total_Claim_Cost"": 115215,
		""Litigated_Historically"": 0,
		""Policy_Number"": ""GV-PL-8856"",
		""Name_of_attorney_Defense"": """",
		""Name_of_Law_Firm_Defense"": """",
		""EXT_Claimant_Prior_Claims_Count"": 1,
		""EXT_Claimant_Prior_Litigation_Flag"": 0,
		""EXT_Provider_Fraud_Flag"": 0,
		""EXT_Provider_Avg_Billing_Index"": 1.1,
		""EXT_Attorney_Litigation_Frequency_Index"": 0.41,
		""EXT_Attorney_Fraud_Alert_Flag"": 0,
		""EXT_State_Fraud_Intensity_Index"": 0.47,
		""EXT_Weather_Match_Flag"": 1,
		""EXT_OSINT_Contradiction_Flag"": 0,
		""EXT_External_Fraud_Risk_Score"": 16.8,
		""Fraud_Ensemble_Score_0_100"": 37.7,
		""Fraud_Ensemble_Flag"": 0
	},
	{
		""Loss Description"": ""Drishya slipped and fell at Balan LLC"",
		""Cause of loss claimed"": ""Wet marble"",
		""Weather Conditions"": ""Humid"",
		""Lighting Conditions"": ""Adequate"",
		""Surface Type"": ""Tile"",
		""Surface Conditions"": ""Uneven"",
		""Indoors or Outdoors"": ""Outdoors"",
		""Day or Night"": ""Night"",
		""Date of Loss"": ""2025-01-27 00:00:00"",
		""Time of Loss"": ""19:32"",
		""Footwear worn"": ""Sandals"",
		""Activity at time of loss"": ""Pushing cart"",
		""Witnesses"": ""No"",
		""When was loss reported"": ""32 hours later"",
		""Attorney Represented?"": ""Yes"",
		""Name_of_attorney_Claimant"": """",
		""Name_of_Law_Firm_Claimant"": """",
		""Loss_Location"": ""6325 Park Ave, Springfield, NC 41352"",
		""Insured"": ""Boston Properties  - Raleigh #001"",
		""Maintenance schedule"": ""Monthly"",
		""Safety_protocols_in_place"": 0,
		""Surveillance_footage_available"": 1,
		""History_of_losses"": ""None recorded"",
		""Full_time_cleaning_staff"": 0,
		""Claimant Age"": 68,
		""Claimant Height"": ""5'10\""\"""",
		""Claimant Weight"": ""70 kg"",
		""Glasses?"": ""No"",
		""Mobility devices?"": ""No"",
		""Alcohol_or_Drug_impairment"": 0,
		""Prior_claim_history"": 1,
		""Pre_existing_conditions"": 0,
		""Prior_injuries"": 0,
		""Ambulance_Called"": 0,
		""Transported_to_Hospital"": 1,
		""Left_scene_under_own_care"": 0,
		""Extent_of_injuries_claimed"": ""Moderate"",
		""Treatment provided on scene"": ""First aid"",
		""Post injury treatments"": ""Physiotherapy"",
		""Timeline of treatment"": ""1 month"",
		""Causation of injuries"": ""Injury consistent with fractured wrist after fall"",
		""Employed_at_time_of_loss"": 1,
		""Current_work_status"": ""Working"",
		""Any ensuing disability"": ""Temporary partial disability"",
		""Date_of_Loss"": ""2024-06-23 00:00:00"",
		""Report_Date"": ""2024-06-30 00:00:00"",
		""Lag_Days_Loss_to_Report"": 3,
		""Jurisdiction"": ""NC"",
		""Loss_State"": ""NC"",
		""Venue_Type"": ""Office"",
		""Injury_Type"": ""Knee Injury"",
		""Injury_Severity"": ""Moderate"",
		""Surgery_Required"": 0,
		""Hospital_Days"": 3,
		""Lost_Work_Days"": 11,
		""Admitted_Liability"": 1,
		""Witness_Count"": 1,
		""CCTV_Available"": 1,
		""Attorney_Represented"": 0,
		""Prior_Claims_Count"": 0,
		""Medical_Provider"": ""Urgent Care"",
		""Medical_Expenses"": 454.7476379,
		""Final_Settlement_Amount"": 446.7496,
		""Legal_Fees_and_Expenses"": 2400.000786,
		""Initial_Claim_Amount"": 5154.802786,
		""Reserve_Changes_Count"": 1,
		""Reserve_Spike_Q1"": 10.5,
		""Reserve_Spike_Q2"": 0.5,
		""Reserve_Spike_Q3"": 8,
		""Reserve_Spike_Q4"": 15.3,
		""State_Historical_Litigation_Rate"": 0,
		""Jurisdiction_Litigiousness_Score"": 0.5,
		""Provider_Historical_Litigation_Rate"": 0.07,
		""Provider_Historical_Severity_Rate"": 0.12,
		""Loss_Description"": ""Employee slipped outside office. The incident occurred in the evening at the main entrance walkway. Nearby, no warning signage was posted. on-site first aid provided. Claimant reported lacerations requiring stitches."",
		""Causation_of_injuries"": ""Lot not cleared of snow"",
		""TXT_Fall_From_Height"": 0,
		""TXT_Head_Injury"": 0,
		""TXT_Fracture"": 0,
		""TXT_Major_Treatment"": 0,
		""TXT_Negligence"": 1,
		""TXT_Footwear_Mention"": 0,
		""Claim_ID"": ""C0005"",
		""Venue_Risk"": 0.55,
		""Injury_Weight"": 0.9,
		""Extent_Weight"": 0.2,
		""Treatment_provided_on_scene"": ""On-site medic applied ice pack, EMT transported."",
		""Post_injury_treatments"": ""Hospital ER confirmed ligament damage, therapy prescribed."",
		""Treatment_Scene_Weight"": 0.3,
		""Post_Treatment_Weight"": 0.1,
		""Litigation_Score_0_100"": 11.6,
		""Severity_Score_0_100"": 16,
		""High_Litigation_Flag"": 0,
		""High_Severity_Flag"": 0,
		""Reserve_Changes_Bin"": ""0–1 (very low)"",
		""Reserve_Spikes_Pct_List"": ""10%, 0%, 8%, 15%"",
		""Type_of_Loss"": ""Slip on Ice"",
		""Medical_Provider_Name"": ""NextCare Urgent Care"",
		""Claimant_Name"": ""James Lopez"",
		""Fraud_Alert_Score_0_100"": 16.1,
		""Fraud_Alert_Flag"": 0,
		""Initial_Reserve_Amount"": 12303,
		""Claims_Settlement_Amount"": 11856,
		""Medical_Expenses_Total"": 12202,
		""Legal_Expenses_Total"": 0,
		""Other_Expenses_Total"": 38,
		""Reserve_Spike_Q1_pct"": 15.4,
		""Reserve_Spike_Q2_pct"": 13.4,
		""Reserve_Spike_Q3_pct"": 16.6,
		""Reserve_Spike_Q4_pct"": 20.5,
		""Total_Claim_Cost"": 30528,
		""Litigated_Historically"": 0,
		""Policy_Number"": ""GV-PL-3048"",
		""Name_of_attorney_Defense"": """",
		""Name_of_Law_Firm_Defense"": """",
		""EXT_Claimant_Prior_Claims_Count"": 1,
		""EXT_Claimant_Prior_Litigation_Flag"": 0,
		""EXT_Provider_Fraud_Flag"": 0,
		""EXT_Provider_Avg_Billing_Index"": 1.1,
		""EXT_Attorney_Litigation_Frequency_Index"": 0.32,
		""EXT_Attorney_Fraud_Alert_Flag"": """",
		""EXT_State_Fraud_Intensity_Index"": 0.41,
		""EXT_Weather_Match_Flag"": 1,
		""EXT_OSINT_Contradiction_Flag"": """",
		""EXT_External_Fraud_Risk_Score"": 18.4,
		""Fraud_Ensemble_Score_0_100"": 17,
		""Fraud_Ensemble_Flag"": 0
	},
	{
		""Loss Description"": ""Keya slipped and fell at Kata-Sidhu"",
		""Cause of loss claimed"": ""Ripped carpet"",
		""Weather Conditions"": ""Sunny"",
		""Lighting Conditions"": ""Adequate"",
		""Surface Type"": ""Marble"",
		""Surface Conditions"": ""Slippery"",
		""Indoors or Outdoors"": ""Outdoors"",
		""Day or Night"": ""Night"",
		""Date of Loss"": ""2024-08-18 00:00:00"",
		""Time of Loss"": ""23:44"",
		""Footwear worn"": ""Slippers"",
		""Activity at time of loss"": ""Carrying package"",
		""Witnesses"": ""Yes"",
		""When was loss reported"": ""33 hours later"",
		""Attorney Represented?"": ""Yes"",
		""Name_of_attorney_Claimant"": ""Samantha Gibson"",
		""Name_of_Law_Firm_Claimant"": ""Sunshine Premises Injury Group"",
		""Loss_Location"": ""8912 Park Ave, Orlando, FL 55964"",
		""Insured"": ""King of Prussia Mall  - Jacksonville #001"",
		""Maintenance schedule"": ""Daily"",
		""Safety_protocols_in_place"": 0,
		""Surveillance_footage_available"": 1,
		""History_of_losses"": ""None recorded"",
		""Full_time_cleaning_staff"": 1,
		""Claimant Age"": 52,
		""Claimant Height"": ""6'3\""\"""",
		""Claimant Weight"": ""78 kg"",
		""Glasses?"": ""No"",
		""Mobility devices?"": ""No"",
		""Alcohol_or_Drug_impairment"": 0,
		""Prior_claim_history"": 0,
		""Pre_existing_conditions"": 0,
		""Prior_injuries"": 0,
		""Ambulance_Called"": 1,
		""Transported_to_Hospital"": 1,
		""Left_scene_under_own_care"": 0,
		""Extent_of_injuries_claimed"": ""Severe"",
		""Treatment provided on scene"": ""Ice pack"",
		""Post injury treatments"": ""Physiotherapy"",
		""Timeline of treatment"": ""9 months"",
		""Causation of injuries"": ""Injury consistent with sprained ankle after fall"",
		""Employed_at_time_of_loss"": 0,
		""Current_work_status"": ""On leave"",
		""Any ensuing disability"": ""Temporary partial disability"",
		""Date_of_Loss"": ""2024-06-27 00:00:00"",
		""Report_Date"": ""2024-06-21 00:00:00"",
		""Lag_Days_Loss_to_Report"": 23,
		""Jurisdiction"": ""FL"",
		""Loss_State"": ""FL"",
		""Venue_Type"": ""Mall"",
		""Injury_Type"": ""Head Injury"",
		""Injury_Severity"": ""Severe"",
		""Surgery_Required"": 1,
		""Hospital_Days"": 15,
		""Lost_Work_Days"": 29,
		""Admitted_Liability"": 1,
		""Witness_Count"": 4,
		""CCTV_Available"": 1,
		""Attorney_Represented"": 1,
		""Prior_Claims_Count"": 1,
		""Medical_Provider"": ""ER / Trauma Center"",
		""Medical_Expenses"": 14317.75711,
		""Final_Settlement_Amount"": 17510.97253,
		""Legal_Fees_and_Expenses"": 4017.920758,
		""Initial_Claim_Amount"": 43615.67947,
		""Reserve_Changes_Count"": 5,
		""Reserve_Spike_Q1"": 96.5,
		""Reserve_Spike_Q2"": 412,
		""Reserve_Spike_Q3"": 102.8,
		""Reserve_Spike_Q4"": 91.2,
		""State_Historical_Litigation_Rate"": 0.24,
		""Jurisdiction_Litigiousness_Score"": 0.45,
		""Provider_Historical_Litigation_Rate"": 0.28,
		""Provider_Historical_Severity_Rate"": 0.3,
		""Loss_Description"": ""Shopper struck by falling display item. The incident occurred in the late evening at the escalator landing. Nearby, area was poorly lit. ambulance transported to ER. Claimant reported swelling developing overnight."",
		""Causation_of_injuries"": ""Unsafe display arrangement"",
		""TXT_Fall_From_Height"": 0,
		""TXT_Head_Injury"": 0,
		""TXT_Fracture"": 0,
		""TXT_Major_Treatment"": 0,
		""TXT_Negligence"": 1,
		""TXT_Footwear_Mention"": 0,
		""Claim_ID"": ""C0006"",
		""Venue_Risk"": 0.6,
		""Injury_Weight"": 0.75,
		""Extent_Weight"": 0.8,
		""Treatment_provided_on_scene"": ""Security assisted, EMT applied neck brace, transported to trauma center."",
		""Post_injury_treatments"": ""CT scan, admitted for head injury observation, later discharged."",
		""Treatment_Scene_Weight"": 0.1,
		""Post_Treatment_Weight"": 0.1,
		""Litigation_Score_0_100"": 77.8,
		""Severity_Score_0_100"": 90.4,
		""High_Litigation_Flag"": 1,
		""High_Severity_Flag"": 1,
		""Reserve_Changes_Bin"": ""5+ (very high)"",
		""Reserve_Spikes_Pct_List"": ""96%, 412%, 103%, 91%"",
		""Type_of_Loss"": ""Falling Merchandise"",
		""Medical_Provider_Name"": ""Johns Hopkins Hospital"",
		""Claimant_Name"": ""Lisa Martin"",
		""Fraud_Alert_Score_0_100"": 0,
		""Fraud_Alert_Flag"": 0,
		""Initial_Reserve_Amount"": 76817,
		""Claims_Settlement_Amount"": 116362,
		""Medical_Expenses_Total"": 125965,
		""Legal_Expenses_Total"": 61758,
		""Other_Expenses_Total"": 2254,
		""Reserve_Spike_Q1_pct"": 42.5,
		""Reserve_Spike_Q2_pct"": 48.7,
		""Reserve_Spike_Q3_pct"": 60.3,
		""Reserve_Spike_Q4_pct"": 53.3,
		""Total_Claim_Cost"": 258658,
		""Litigated_Historically"": 1,
		""Policy_Number"": ""GV-PL-9062"",
		""Name_of_attorney_Defense"": ""Michael Quinn"",
		""Name_of_Law_Firm_Defense"": ""Sunshine Retail Defense Group"",
		""EXT_Claimant_Prior_Claims_Count"": 2,
		""EXT_Claimant_Prior_Litigation_Flag"": 1,
		""EXT_Provider_Fraud_Flag"": 0,
		""EXT_Provider_Avg_Billing_Index"": 1.41,
		""EXT_Attorney_Litigation_Frequency_Index"": 0.69,
		""EXT_Attorney_Fraud_Alert_Flag"": """",
		""EXT_State_Fraud_Intensity_Index"": 0.8,
		""EXT_Weather_Match_Flag"": 0,
		""EXT_OSINT_Contradiction_Flag"": """",
		""EXT_External_Fraud_Risk_Score"": 48.9,
		""Fraud_Ensemble_Score_0_100"": 19.6,
		""Fraud_Ensemble_Flag"": 0
	},
	{
		""Loss Description"": ""Gatik slipped and fell at Mammen, De and Saha"",
		""Cause of loss claimed"": ""Icy surface"",
		""Weather Conditions"": ""Snowy"",
		""Lighting Conditions"": ""Adequate"",
		""Surface Type"": ""Tile"",
		""Surface Conditions"": ""Dry"",
		""Indoors or Outdoors"": ""Outdoors"",
		""Day or Night"": ""Night"",
		""Date of Loss"": ""2024-05-22 00:00:00"",
		""Time of Loss"": ""09:15"",
		""Footwear worn"": ""Slippers"",
		""Activity at time of loss"": ""Pushing cart"",
		""Witnesses"": ""No"",
		""When was loss reported"": ""35 hours later"",
		""Attorney Represented?"": ""Yes"",
		""Name_of_attorney_Claimant"": ""Nicholas Murray"",
		""Name_of_Law_Firm_Claimant"": ""Keystone Injury Law Group LLP"",
		""Loss_Location"": ""405 Park Ave, Pittsburgh, PA 74504"",
		""Insured"": ""Amazon Fulfillment Center  - Philadelphia #001"",
		""Maintenance schedule"": ""Daily"",
		""Safety_protocols_in_place"": 0,
		""Surveillance_footage_available"": 1,
		""History_of_losses"": ""None recorded"",
		""Full_time_cleaning_staff"": 1,
		""Claimant Age"": 58,
		""Claimant Height"": ""6'6\""\"""",
		""Claimant Weight"": ""59 kg"",
		""Glasses?"": ""No"",
		""Mobility devices?"": ""No"",
		""Alcohol_or_Drug_impairment"": 0,
		""Prior_claim_history"": 0,
		""Pre_existing_conditions"": 0,
		""Prior_injuries"": 1,
		""Ambulance_Called"": 1,
		""Transported_to_Hospital"": 0,
		""Left_scene_under_own_care"": 1,
		""Extent_of_injuries_claimed"": ""Minor"",
		""Treatment provided on scene"": ""None"",
		""Post injury treatments"": ""Hospitalization"",
		""Timeline of treatment"": ""3 months"",
		""Causation of injuries"": ""Injury consistent with head injury after fall"",
		""Employed_at_time_of_loss"": 1,
		""Current_work_status"": ""Working"",
		""Any ensuing disability"": ""Permanent disability"",
		""Date_of_Loss"": ""2024-09-03 00:00:00"",
		""Report_Date"": ""2024-09-16 00:00:00"",
		""Lag_Days_Loss_to_Report"": 13,
		""Jurisdiction"": ""PA"",
		""Loss_State"": ""PA"",
		""Venue_Type"": ""Warehouse"",
		""Injury_Type"": ""Crush Injury"",
		""Injury_Severity"": ""Severe"",
		""Surgery_Required"": 1,
		""Hospital_Days"": 11,
		""Lost_Work_Days"": 23,
		""Admitted_Liability"": 0,
		""Witness_Count"": 1,
		""CCTV_Available"": 1,
		""Attorney_Represented"": 1,
		""Prior_Claims_Count"": 0,
		""Medical_Provider"": ""ER / Trauma Center"",
		""Medical_Expenses"": 1602.928885,
		""Final_Settlement_Amount"": 1574.202734,
		""Legal_Fees_and_Expenses"": 3671.28726,
		""Initial_Claim_Amount"": 11323.78712,
		""Reserve_Changes_Count"": 2,
		""Reserve_Spike_Q1"": 21.8,
		""Reserve_Spike_Q2"": 41.1,
		""Reserve_Spike_Q3"": 30.5,
		""Reserve_Spike_Q4"": 76,
		""State_Historical_Litigation_Rate"": 0.09,
		""Jurisdiction_Litigiousness_Score"": 0.45,
		""Provider_Historical_Litigation_Rate"": 0.06,
		""Provider_Historical_Severity_Rate"": 0.27,
		""Loss_Description"": ""Worker struck by forklift. The incident occurred in the evening in the loading dock. Nearby, area was poorly lit. claimant self-transported to urgent care. Claimant reported immediate pain and limited mobility."",
		""Causation_of_injuries"": ""Improper vehicle protocols"",
		""TXT_Fall_From_Height"": 0,
		""TXT_Head_Injury"": 0,
		""TXT_Fracture"": 0,
		""TXT_Major_Treatment"": 0,
		""TXT_Negligence"": 1,
		""TXT_Footwear_Mention"": 1,
		""Claim_ID"": ""C0007"",
		""Venue_Risk"": 0.6,
		""Injury_Weight"": 0.3,
		""Extent_Weight"": 0.2,
		""Treatment_provided_on_scene"": ""On-site occupational nurse provided stabilization, EMT transported to trauma center."",
		""Post_injury_treatments"": ""Surgery required for crush injury, inpatient rehab initiated."",
		""Treatment_Scene_Weight"": 0.1,
		""Post_Treatment_Weight"": 0.9,
		""Litigation_Score_0_100"": 62.1,
		""Severity_Score_0_100"": 55.8,
		""High_Litigation_Flag"": 0,
		""High_Severity_Flag"": 0,
		""Reserve_Changes_Bin"": ""2–3 (moderate)"",
		""Reserve_Spikes_Pct_List"": ""22%, 41%, 30%, 76%"",
		""Type_of_Loss"": ""Forklift Accident"",
		""Medical_Provider_Name"": ""Northwestern Memorial Hospital"",
		""Claimant_Name"": ""Christopher Hernandez"",
		""Fraud_Alert_Score_0_100"": 35.5,
		""Fraud_Alert_Flag"": 0,
		""Initial_Reserve_Amount"": 30462,
		""Claims_Settlement_Amount"": 25032,
		""Medical_Expenses_Total"": 74136,
		""Legal_Expenses_Total"": 63023,
		""Other_Expenses_Total"": 1474,
		""Reserve_Spike_Q1_pct"": 44.2,
		""Reserve_Spike_Q2_pct"": 7,
		""Reserve_Spike_Q3_pct"": 23.8,
		""Reserve_Spike_Q4_pct"": 15.5,
		""Total_Claim_Cost"": 103786,
		""Litigated_Historically"": 1,
		""Policy_Number"": ""GV-PL-2642"",
		""Name_of_attorney_Defense"": ""Brittany Ellis"",
		""Name_of_Law_Firm_Defense"": ""Keystone Defense Law LLP"",
		""EXT_Claimant_Prior_Claims_Count"": 2,
		""EXT_Claimant_Prior_Litigation_Flag"": 0,
		""EXT_Provider_Fraud_Flag"": """",
		""EXT_Provider_Avg_Billing_Index"": 1.08,
		""EXT_Attorney_Litigation_Frequency_Index"": 0.62,
		""EXT_Attorney_Fraud_Alert_Flag"": """",
		""EXT_State_Fraud_Intensity_Index"": 0.6,
		""EXT_Weather_Match_Flag"": 1,
		""EXT_OSINT_Contradiction_Flag"": """",
		""EXT_External_Fraud_Risk_Score"": 35.1,
		""Fraud_Ensemble_Score_0_100"": 35.3,
		""Fraud_Ensemble_Flag"": 0
	},
	{
		""Loss Description"": ""Trisha slipped and fell at Devi-Sama"",
		""Cause of loss claimed"": ""Snowy walkway"",
		""Weather Conditions"": ""Sunny"",
		""Lighting Conditions"": ""Natural light"",
		""Surface Type"": ""Wood"",
		""Surface Conditions"": ""Wet"",
		""Indoors or Outdoors"": ""Indoors"",
		""Day or Night"": ""Night"",
		""Date of Loss"": ""2024-11-26 00:00:00"",
		""Time of Loss"": ""04:47"",
		""Footwear worn"": ""Sandals"",
		""Activity at time of loss"": ""Entering lobby"",
		""Witnesses"": ""Yes"",
		""When was loss reported"": ""41 hours later"",
		""Attorney Represented?"": ""No"",
		""Name_of_attorney_Claimant"": """",
		""Name_of_Law_Firm_Claimant"": """",
		""Loss_Location"": ""9337 Park Ave, Newark, NJ 40843"",
		""Insured"": ""Olive Garden  - Hoboken #001"",
		""Maintenance schedule"": ""Daily"",
		""Safety_protocols_in_place"": 0,
		""Surveillance_footage_available"": 0,
		""History_of_losses"": ""None recorded"",
		""Full_time_cleaning_staff"": 0,
		""Claimant Age"": 38,
		""Claimant Height"": ""5'9\""\"""",
		""Claimant Weight"": ""84 kg"",
		""Glasses?"": ""No"",
		""Mobility devices?"": ""No"",
		""Alcohol_or_Drug_impairment"": 0,
		""Prior_claim_history"": 0,
		""Pre_existing_conditions"": 1,
		""Prior_injuries"": 0,
		""Ambulance_Called"": 0,
		""Transported_to_Hospital"": 0,
		""Left_scene_under_own_care"": 1,
		""Extent_of_injuries_claimed"": ""Severe"",
		""Treatment provided on scene"": ""None"",
		""Post injury treatments"": ""Physiotherapy"",
		""Timeline of treatment"": ""9 months"",
		""Causation of injuries"": ""Injury consistent with head injury after fall"",
		""Employed_at_time_of_loss"": 1,
		""Current_work_status"": ""Working"",
		""Any ensuing disability"": ""Permanent disability"",
		""Date_of_Loss"": ""2024-07-05 00:00:00"",
		""Report_Date"": ""2024-07-29 00:00:00"",
		""Lag_Days_Loss_to_Report"": 15,
		""Jurisdiction"": ""NJ"",
		""Loss_State"": ""NJ"",
		""Venue_Type"": ""Restaurant"",
		""Injury_Type"": ""Fracture"",
		""Injury_Severity"": ""Severe"",
		""Surgery_Required"": 1,
		""Hospital_Days"": 13,
		""Lost_Work_Days"": 23,
		""Admitted_Liability"": 1,
		""Witness_Count"": 2,
		""CCTV_Available"": 0,
		""Attorney_Represented"": 0,
		""Prior_Claims_Count"": 1,
		""Medical_Provider"": ""ER / Orthopedic Clinic"",
		""Medical_Expenses"": 157.2432967,
		""Final_Settlement_Amount"": 185.1539374,
		""Legal_Fees_and_Expenses"": 5900.50627,
		""Initial_Claim_Amount"": 8050.723479,
		""Reserve_Changes_Count"": 3,
		""Reserve_Spike_Q1"": 43.6,
		""Reserve_Spike_Q2"": 66.3,
		""Reserve_Spike_Q3"": 56.6,
		""Reserve_Spike_Q4"": 35.4,
		""State_Historical_Litigation_Rate"": 0.05,
		""Jurisdiction_Litigiousness_Score"": 0.55,
		""Provider_Historical_Litigation_Rate"": 0.04,
		""Provider_Historical_Severity_Rate"": 0.27,
		""Loss_Description"": ""Customer slipped on wet floor near kitchen entrance. The incident occurred in the morning near the kitchen/serving line. Nearby, staff response was delayed. ambulance transported to ER. Claimant reported lacerations requiring stitches."",
		""Causation_of_injuries"": ""Wet floor not mopped promptly"",
		""TXT_Fall_From_Height"": 0,
		""TXT_Head_Injury"": 0,
		""TXT_Fracture"": 0,
		""TXT_Major_Treatment"": 0,
		""TXT_Negligence"": 1,
		""TXT_Footwear_Mention"": 0,
		""Claim_ID"": ""C0008"",
		""Venue_Risk"": 0.4,
		""Injury_Weight"": 0.2,
		""Extent_Weight"": 0.2,
		""Treatment_provided_on_scene"": ""Staff applied ice pack and called EMT for transport."",
		""Post_injury_treatments"": ""X-rays at ER, fracture treated with cast, physical therapy prescribed."",
		""Treatment_Scene_Weight"": 0.3,
		""Post_Treatment_Weight"": 0.6,
		""Litigation_Score_0_100"": 35,
		""Severity_Score_0_100"": 67,
		""High_Litigation_Flag"": 0,
		""High_Severity_Flag"": 0,
		""Reserve_Changes_Bin"": ""2–3 (moderate)"",
		""Reserve_Spikes_Pct_List"": ""44%, 66%, 57%, 35%"",
		""Type_of_Loss"": ""Slip and Fall"",
		""Medical_Provider_Name"": ""Cleveland Clinic"",
		""Claimant_Name"": ""Mark Johnson"",
		""Fraud_Alert_Score_0_100"": 62.9,
		""Fraud_Alert_Flag"": 0,
		""Initial_Reserve_Amount"": 28797,
		""Claims_Settlement_Amount"": 26461,
		""Medical_Expenses_Total"": 56686,
		""Legal_Expenses_Total"": 0,
		""Other_Expenses_Total"": 2939,
		""Reserve_Spike_Q1_pct"": 43.1,
		""Reserve_Spike_Q2_pct"": 7.7,
		""Reserve_Spike_Q3_pct"": 6.5,
		""Reserve_Spike_Q4_pct"": 48.3,
		""Total_Claim_Cost"": 89043,
		""Litigated_Historically"": 0,
		""Policy_Number"": ""GV-PL-4867"",
		""Name_of_attorney_Defense"": """",
		""Name_of_Law_Firm_Defense"": """",
		""EXT_Claimant_Prior_Claims_Count"": 1,
		""EXT_Claimant_Prior_Litigation_Flag"": 0,
		""EXT_Provider_Fraud_Flag"": 0,
		""EXT_Provider_Avg_Billing_Index"": 1.61,
		""EXT_Attorney_Litigation_Frequency_Index"": 0.46,
		""EXT_Attorney_Fraud_Alert_Flag"": """",
		""EXT_State_Fraud_Intensity_Index"": 0.64,
		""EXT_Weather_Match_Flag"": """",
		""EXT_OSINT_Contradiction_Flag"": 0,
		""EXT_External_Fraud_Risk_Score"": 27.4,
		""Fraud_Ensemble_Score_0_100"": 48.7,
		""Fraud_Ensemble_Flag"": 1
	},
	{
		""Loss Description"": ""Jiya slipped and fell at Johal, Madan and Sankaran"",
		""Cause of loss claimed"": ""Wet marble"",
		""Weather Conditions"": ""Sunny"",
		""Lighting Conditions"": ""Dim"",
		""Surface Type"": ""Cement"",
		""Surface Conditions"": ""Uneven"",
		""Indoors or Outdoors"": ""Indoors"",
		""Day or Night"": ""Night"",
		""Date of Loss"": ""2024-03-18 00:00:00"",
		""Time of Loss"": ""15:58"",
		""Footwear worn"": ""Sneakers"",
		""Activity at time of loss"": ""Walking to car"",
		""Witnesses"": ""No"",
		""When was loss reported"": ""23 hours later"",
		""Attorney Represented?"": ""Yes"",
		""Name_of_attorney_Claimant"": """",
		""Name_of_Law_Firm_Claimant"": """",
		""Loss_Location"": ""4204 Maple Ave, Newark, NJ 17331"",
		""Insured"": ""Chipotle Mexican Grill  - Trenton #001"",
		""Maintenance schedule"": ""Monthly"",
		""Safety_protocols_in_place"": 0,
		""Surveillance_footage_available"": 1,
		""History_of_losses"": ""None recorded"",
		""Full_time_cleaning_staff"": 0,
		""Claimant Age"": 31,
		""Claimant Height"": ""6'10\""\"""",
		""Claimant Weight"": ""66 kg"",
		""Glasses?"": ""No"",
		""Mobility devices?"": ""No"",
		""Alcohol_or_Drug_impairment"": 0,
		""Prior_claim_history"": 1,
		""Pre_existing_conditions"": 0,
		""Prior_injuries"": 0,
		""Ambulance_Called"": 1,
		""Transported_to_Hospital"": 0,
		""Left_scene_under_own_care"": 0,
		""Extent_of_injuries_claimed"": ""Moderate"",
		""Treatment provided on scene"": ""None"",
		""Post injury treatments"": ""First aid only"",
		""Timeline of treatment"": ""9 months"",
		""Causation of injuries"": ""Injury consistent with head injury after fall"",
		""Employed_at_time_of_loss"": 1,
		""Current_work_status"": ""Working"",
		""Any ensuing disability"": ""Permanent disability"",
		""Date_of_Loss"": ""2024-01-30 00:00:00"",
		""Report_Date"": ""2024-02-02 00:00:00"",
		""Lag_Days_Loss_to_Report"": 11,
		""Jurisdiction"": ""NJ"",
		""Loss_State"": ""NJ"",
		""Venue_Type"": ""Restaurant"",
		""Injury_Type"": ""Burn Injury"",
		""Injury_Severity"": ""Moderate"",
		""Surgery_Required"": 0,
		""Hospital_Days"": 3,
		""Lost_Work_Days"": 7,
		""Admitted_Liability"": 0,
		""Witness_Count"": 4,
		""CCTV_Available"": 1,
		""Attorney_Represented"": 0,
		""Prior_Claims_Count"": 1,
		""Medical_Provider"": ""Urgent Care"",
		""Medical_Expenses"": 1819.005901,
		""Final_Settlement_Amount"": 2200.118263,
		""Legal_Fees_and_Expenses"": 7116.596691,
		""Initial_Claim_Amount"": 12213.80676,
		""Reserve_Changes_Count"": 2,
		""Reserve_Spike_Q1"": 26.2,
		""Reserve_Spike_Q2"": 59.6,
		""Reserve_Spike_Q3"": 72.2,
		""Reserve_Spike_Q4"": 57.6,
		""State_Historical_Litigation_Rate"": 0.03,
		""Jurisdiction_Litigiousness_Score"": 0.4,
		""Provider_Historical_Litigation_Rate"": 0.06,
		""Provider_Historical_Severity_Rate"": 0.27,
		""Loss_Description"": ""Customer burned by spilled hot soup. The incident occurred in the evening near the kitchen/serving line. Nearby, area was poorly lit. ambulance transported to ER. Claimant reported immediate pain and limited mobility."",
		""Causation_of_injuries"": ""Improper food handling and service"",
		""TXT_Fall_From_Height"": 0,
		""TXT_Head_Injury"": 0,
		""TXT_Fracture"": 0,
		""TXT_Major_Treatment"": 0,
		""TXT_Negligence"": 1,
		""TXT_Footwear_Mention"": 0,
		""Claim_ID"": ""C0009"",
		""Venue_Risk"": 0.6,
		""Injury_Weight"": 0.2,
		""Extent_Weight"": 0.45,
		""Treatment_provided_on_scene"": ""First aid with cold water and burn ointment applied by staff, EMT called."",
		""Post_injury_treatments"": ""ER burn care, pain management, topical ointments, follow-up with burn clinic."",
		""Treatment_Scene_Weight"": 0.1,
		""Post_Treatment_Weight"": 0.4,
		""Litigation_Score_0_100"": 28.9,
		""Severity_Score_0_100"": 22,
		""High_Litigation_Flag"": 0,
		""High_Severity_Flag"": 0,
		""Reserve_Changes_Bin"": ""2–3 (moderate)"",
		""Reserve_Spikes_Pct_List"": ""26%, 60%, 72%, 58%"",
		""Type_of_Loss"": ""Burn from Hot Food"",
		""Medical_Provider_Name"": ""NextCare Urgent Care"",
		""Claimant_Name"": ""Jessica Wilson"",
		""Fraud_Alert_Score_0_100"": 16.1,
		""Fraud_Alert_Flag"": 0,
		""Initial_Reserve_Amount"": 43788,
		""Claims_Settlement_Amount"": 45963,
		""Medical_Expenses_Total"": 17039,
		""Legal_Expenses_Total"": 0,
		""Other_Expenses_Total"": 395,
		""Reserve_Spike_Q1_pct"": 37.2,
		""Reserve_Spike_Q2_pct"": 5.1,
		""Reserve_Spike_Q3_pct"": 31.8,
		""Reserve_Spike_Q4_pct"": 4,
		""Total_Claim_Cost"": 72995,
		""Litigated_Historically"": 0,
		""Policy_Number"": ""GV-PL-5221"",
		""Name_of_attorney_Defense"": """",
		""Name_of_Law_Firm_Defense"": """",
		""EXT_Claimant_Prior_Claims_Count"": """",
		""EXT_Claimant_Prior_Litigation_Flag"": 0,
		""EXT_Provider_Fraud_Flag"": 0,
		""EXT_Provider_Avg_Billing_Index"": 1.11,
		""EXT_Attorney_Litigation_Frequency_Index"": 0.45,
		""EXT_Attorney_Fraud_Alert_Flag"": """",
		""EXT_State_Fraud_Intensity_Index"": 0.56,
		""EXT_Weather_Match_Flag"": 0,
		""EXT_OSINT_Contradiction_Flag"": """",
		""EXT_External_Fraud_Risk_Score"": 20,
		""Fraud_Ensemble_Score_0_100"": 17.7,
		""Fraud_Ensemble_Flag"": 0
	}
]
";
        public OpenAIExtractFNOLClient(ICSHttpClient csHttpClient, IOptions<OpenAISettings> options, IAIExecutionContextAccessor aiContext, IOpenAIUsageTracker OAIUsageTracker)
            : base(csHttpClient, options, aiContext, OAIUsageTracker) { }
        public async Task<FNOLClaimEntity> ExtractClaimFromDocumentTextAsync(string documentText)
        {
            var payload = new
            {
                model = "gpt-4o",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are an insurance assistant that reads First Notice of Loss (FNOL) claim forms and extracts structured claim data. For each field, provide both the extracted value and detailed notes explaining how and where the information was found in the text."
                    },
                    new
                    {
                        role = "user",
                        content = documentText // Replace with actual FNOL form text
                    }
                },
                functions = new[]
                {
                    new
                    {
                        name = "populate_fnol_claim_entity",
                        description = "Populate the FNOLClaimEntity object from the provided claim form text, including notes explaining how each field was derived.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                // Claimant Information
                                ["FullName"] = CreateProperty("The full name of the claimant."),
                                ["DateOfBirth"] = CreateDateProperty("The claimant’s date of birth."),
                                ["Company"] = CreateProperty("The claimant's employer, if any."),
                                ["Occupation"] = CreateProperty("The claimant’s occupation."),
                                ["Address"] = CreateProperty("The claimant's full mailing address."),
                                ["PhoneNumber"] = CreateProperty("The claimant's phone number."),
                                ["EmailAddress"] = CreateProperty("The claimant's email address."),

                                // Policy / Insurance
                                ["PolicyNumber"] = CreateProperty("The insurance policy number."),
                                ["Insured"] = CreateProperty("The name of the insured entity (e.g., company)."),

                                // Incident
                                ["DateOfIncident"] = CreateDateProperty("The date when the incident occurred."),
                                ["TimeOfIncident"] = CreateProperty("The time when the incident occurred."),
                                ["LocationOfIncident"] = CreateProperty("The location where the incident took place."),
                                ["LossLocationAddress"] = CreateProperty("Full address of the loss location."),
                                ["DescriptionOfIncident"] = CreateProperty("A brief description of the incident."),

                                // Injuries (array of objects)
                                ["Injuries"] = new
                                {
                                    type = "array",
                                    description = "List of injuries sustained by claimant.",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["InjuryComplaint"] = CreateProperty("Specific injury complaint."),
                                            ["MedicalCareAtScene"] = CreateProperty("Medical care provided at the scene."),
                                            ["EmergencyServicesCalled"] = new { type = "boolean", description = "Whether EMS was called." },
                                            ["TakenToHospital"] = new { type = "boolean", description = "Whether the claimant was taken to a hospital." },
                                            ["HospitalName"] = CreateProperty("Hospital name, if taken.")
                                        }
                                    }
                                },

                                // Witnesses (array of objects)
                                ["Witnesses"] = new
                                {
                                    type = "array",
                                    description = "List of witnesses to the incident.",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["WitnessName"] = CreateProperty("Witness's full name."),
                                            ["WitnessAddress"] = CreateProperty("Witness's mailing address."),
                                            ["WitnessPhoneNumber"] = CreateProperty("Witness's phone number.")
                                        }
                                    }
                                },

                                // Items Involved
                                ["ItemsInvolved"] = new
                                {
                                    type = "array",
                                    description = "List of items involved in the claim.",
                                    items = new
                                    {
                                        type = "object",
                                        properties = new Dictionary<string, object>
                                        {
                                            ["ItemDescription"] = CreateProperty("A short name/description of the item."),
                                            ["ModelOrSerialNumber"] = CreateProperty("Model or serial number if mentioned."),
                                            ["PurchaseDate"] = CreateProperty("Approximate date when the item was purchased."),
                                            ["ValueOrCost"] = CreateProperty("Claimed value or cost of the item.")
                                        }
                                    }
                                },

                                // Attachments
                                ["PhotosAttached"] = new { type = "boolean", description = "Whether photos are attached." },
                                ["InvoiceAttached"] = new { type = "boolean", description = "Whether invoice/receipt is attached." },
                                ["PoliceReportAttached"] = new { type = "boolean", description = "Whether police report is attached." },

                                // Claim Classification
                                ["ClaimType"] = CreateProperty("Type of claim filed (e.g., Slip and Fall, Property Damage, Theft)."),
                                ["CoverageCategory"] = CreateProperty("Coverage category, e.g., Business Personal Property."),
                                ["PreferredContactMethod"] = CreateProperty("User's preferred method of communication."),

                                // Declaration
                                ["DeclarationSignature"] = CreateProperty("The name provided as the signature."),
                                ["DeclarationDate"] = CreateDateProperty("Date when the form was signed.")
                            },
                            required = new[]
                            {
                                "FullName", "DateOfBirth", "Address", "PhoneNumber", "PolicyNumber",
                                "Insured", "DateOfIncident", "LocationOfIncident", "DescriptionOfIncident",
                                "Injuries", "ClaimType", "CoverageCategory", "DeclarationSignature", "DeclarationDate"
                            }
                        }
                    }
                },
                function_call = new
                {
                    name = "populate_fnol_claim_entity"
                },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            //Console.WriteLine($"claim extracted by llm: \n {rawJson}");

            var extractClaimResponse = OpenAIResponseParser.ParseExtractClaimResponse(rawJson);

            return extractClaimResponse;
        }
        public async Task<ClaimScore> ScoreClaimAsync(string claimText)
        {
            var payload = new
            {
                model = "gpt-4o",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are an insurance claims assistant. Based on the FNOL document text, assess claim metrics. For each metric, return both a calculated value and detailed reasoning."
                    },
                    new
                    {
                        role = "user",
                        content = claimText // Replace with actual FNOL form text
                    }
                },
                functions = new[]
                {
                    new
                    {
                        name = "assess_claim_metrics",
                        description = "Assess key metrics for the claim including severity, settlement cost, litigation propensity, fraud indications, and complexity.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                ["AtFault"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Who is at fault and why" },
                                        ["notes"] = new { type = "string", description = "Reasoning for Who is at fault and why." }
                                    }
                                },
                                ["NextSteps"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "What is the suggested next step for the adjuster" },
                                        ["notes"] = new { type = "string", description = "Reasoning What is the suggested next step for the adjuster." }
                                    }
                                },
                                ["SeverityOfLoss"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Estimated severity level (e.g., Low, Medium, High)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for severity assessment." },
                                        ["reasoning"] = new { type = "string", description = "Explain each point: [1] Internal factors (injury type, treatment escalation, reserve dynamics, state-level severity trends, provider type), [2] External enrichment (provider billing index, NICB/CMS fraud flag)" }
                                    }
                                },
                                ["LikelySettlementCost"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Estimated likely settlement cost (numeric or range)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for settlement cost estimate, referencing historic data if possible." }
                                    }
                                },
                                ["LitigationPropensity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Litigation propensity level (e.g., Low, Medium, High)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for litigation propensity." }
                                    }
                                },
                                ["FraudIndication"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "boolean", description = "Whether fraud indicators are present." },
                                        ["notes"] = new { type = "string", description = "Reasoning or evidence for fraud suspicion." },
                                        ["reasoning"] = new { type = "string", description = "Explain each point: [1] o\tInternal factors (lag to report, reserve volatility, injury/provider clustering, state fraud rates), [2] o\tExternal enrichment (prior claims, provider billing index, NICB/CMS fraud flag, OSINT/weather alignment)" }
                                    }
                                },
                                ["ClaimComplexity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Complexity level (e.g., Simple, Moderate, Complex)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for complexity assessment." }
                                    }
                                }
                            },
                            required = new[]
                            {
                                "AtFault",
                                "NextSteps",
                                "SeverityOfLoss",
                                "LikelySettlementCost",
                                "LitigationPropensity",
                                "FraudIndication",
                                "ClaimComplexity"
                            }
                        }
                    }
                },
                function_call = new
                {
                    name = "assess_claim_metrics"
                },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            //Console.WriteLine($"claim extracted by llm: \n {rawJson}");

            var extractClaimScore = OpenAIResponseParser.ParseExtractClaimScore(rawJson);

            return extractClaimScore;
        }
        public async Task<ClaimScore> CoverageCheckAsync(string claimText/*, Dictionary<string, object> metricSchemas*/)
        {
            var payload = new
            {
                model = "gpt-4o",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are an insurance claims assistant. Based on the FNOL document text, assess claim metrics. For each metric, return both a calculated value and detailed reasoning."
                    },
                    new
                    {
                        role = "system",
                        content = $" Also provide reasoning, wherever required, based on historical data provided. {JsonConvert.SerializeObject(enrichmentJson)}"
                    },
                    new
                    {
                        role = "user",
                        content = claimText // Replace with actual FNOL form text
                    }
                },
                functions = new[]
                {
                    new
                    {
                        name = "assess_claim_metrics",
                        description = "Assess key metrics for the claim including severity, settlement cost, litigation propensity, fraud indications, complexity, and policy coverage checks.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                // --- Existing properties ---
                                ["AtFault"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Who is at fault and why" },
                                        ["notes"] = new { type = "string", description = "Reasoning for Who is at fault and why." }
                                    }
                                },
                                ["NextSteps"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "What is the suggested next step for the adjuster" },
                                        ["notes"] = new { type = "string", description = "Reasoning What is the suggested next step for the adjuster." }
                                    }
                                },
                                ["SeverityOfLoss"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Estimated severity level (e.g., Low, Medium, High)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for severity assessment." },
                                        ["reasoning"] = new { type = "string", description = "Explain each point: [1] Internal factors (injury type, treatment escalation, reserve dynamics, state-level severity trends, provider type), [2] External enrichment (provider billing index, NICB/CMS fraud flag)" }
                                    }
                                },
                                ["LikelySettlementCost"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Estimated likely settlement cost (numeric or range)." },
                                        ["notes"] = new { type = "string", description = "Detailed Reasoning for settlement cost estimate, referencing historic data if possible.Give at least 3 reasons" }
                                    }
                                },
                                ["LitigationPropensity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Litigation propensity level (e.g., Low, Medium, High)." },
                                        ["notes"] = new { type = "string", description = "Detailed Reasoning for litigation propensity. Give at least 3 reasons" }
                                    }
                                },
                                ["FraudIndication"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "boolean", description = "Whether fraud indicators are present." },
                                        ["notes"] = new { type = "string", description = "Detailed Reasoning or evidence for fraud suspicion.Give at least 3 reasons" },
                                        ["reasoning"] = new { type = "string", description = "Explain each point: [1] o\tInternal factors (lag to report, reserve volatility, injury/provider clustering, state fraud rates), [2] o\tExternal enrichment (prior claims, provider billing index, NICB/CMS fraud flag, OSINT/weather alignment)" }
                                    }
                                },
                                ["ClaimComplexity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Complexity level (e.g., Simple, Moderate, Complex)." },
                                        ["notes"] = new { type = "string", description = "Detailed Reasoning for complexity assessment.Give at least 3 reasons" }
                                    }
                                },

                                // --- New policy checks ---
                                ["PolicyCoverageSummary"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Summary of policy coverage including policy period and whether this loss is covered." },
                                        ["notes"] = new { type = "string", description = "Detailed Reasoning for coverage decision based on policy period and terms.Give at least 3 reasons" }
                                    }
                                },
                                ["PolicyPeriodCheck"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "boolean", description = "Does the claim fall within the policy period?" },
                                        ["notes"] = new { type = "string", description = "Detailed Reasoning with start/end dates of policy and incident date.Give at least 3 reasons" }
                                    }
                                },
                                ["InsuredNameMatch"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "boolean", description = "Is the insured name in the claim matching the policy records?" },
                                        ["notes"] = new { type = "string", description = "Detailed easoning or discrepancies if any.Give at least 3 reasons" }
                                    }
                                },
                                ["PolicyPremiumPaid"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "boolean", description = "Was the policy premium paid and policy active at time of loss?" },
                                        ["notes"] = new { type = "string", description = "Reasoning for premium status." }
                                    }
                                }
                            },
                            required = new[]
                            {
                                "AtFault",
                                "NextSteps",
                                "SeverityOfLoss",
                                "LikelySettlementCost",
                                "LitigationPropensity",
                                "FraudIndication",
                                "ClaimComplexity",
                                "PolicyCoverageSummary",
                                "PolicyPeriodCheck",
                                "InsuredNameMatch",
                                "PolicyPremiumPaid"
                            }
                        }
                    }
                },
                function_call = new
                {
                    name = "assess_claim_metrics"
                },
                temperature = 0.2
            };

            var payload_1stPass_ADDITIONAL_FIELDS = new
            {
                model = "gpt-4o",
                messages = new[]
				{
					new
					{
						role = "system",
						content = "You are an insurance claims assistant. Based on the FNOL document text, assess claim metrics. For each metric, return: Value, Notes, Reasoning, Evidence, and ConfidenceScore."
					},
					new
					{
						role = "system",
						content = $" Also use historical data and enrichment for reasoning. {JsonConvert.SerializeObject(enrichmentJson)}"
					},
					new
					{
						role = "user",
						content = claimText
					}
				},
                functions = new[]
				{
					new
					{
						name = "assess_claim_metrics",
						description = "Assess key metrics for the claim including severity, settlement cost, litigation propensity, fraud indications, complexity, and policy coverage checks.",
						parameters = new
						{
							type = "object",
							properties = new Dictionary<string, object>
							{
								["AtFault"] = MetricSchema("Who is at fault and why"),
								["NextSteps"] = MetricSchema("Suggested next steps for the adjuster"),
                                ["SeverityOfLoss"] = MetricSchema("Estimated severity level (Low, Medium, High)"),
								["LikelySettlementCost"] = MetricSchema("Estimated likely settlement cost"),
								["LitigationPropensity"] = MetricSchema("Likelihood of litigation (Low, Medium, High)"),
                                ["FraudIndication"] = MetricSchema("Fraud indicators assessment", isBoolean: true),
                                ["ClaimComplexity"] = MetricSchema("Complexity level (Simple, Moderate, Complex)"),
                                ["PolicyCoverageSummary"] = MetricSchema("Summary of policy coverage and whether loss is covered"),
                                ["PolicyPeriodCheck"] = MetricSchema("Does the claim fall within the policy period?", isBoolean: true),
                                ["InsuredNameMatch"] = MetricSchema("Does the insured name match policy records?", isBoolean: true),
                                ["PolicyPremiumPaid"] = MetricSchema("Was the policy premium paid at the time of loss?", isBoolean: true),
                            },
							required = new[]
							{
								"AtFault",
								"NextSteps",
								"SeverityOfLoss",
								"LikelySettlementCost",
								"LitigationPropensity",
								"FraudIndication",
								"ClaimComplexity",
								"PolicyCoverageSummary",
								"PolicyPeriodCheck",
								"InsuredNameMatch",
								"PolicyPremiumPaid"
							}
						}
					}
				},
                function_call = new { name = "assess_claim_metrics" },
                temperature = 0.2
            };

            var payload_METRICS = new
            {
                model = "gpt-4o",
                messages = new[]
				{
					new
					{
						role = "system",
						content = "You are an insurance claims assistant. Based on the FNOL document text, assess claim metrics. For each metric, return both a calculated value and detailed reasoning."
					},
					new
					{
						role = "system",
						content = $"Also provide reasoning, wherever required, based on historical data provided. {JsonConvert.SerializeObject(enrichmentJson)}"
					},
					new
					{
						role = "user",
						content = claimText
					}
				},
                functions = new[]
				{
					new
					{
						name = "assess_claim_metrics",
						description = "Assess key metrics for the claim including severity, settlement cost, litigation propensity, fraud indications, complexity, and policy coverage checks.",
						parameters = new
						{
							type = "object",
							properties = "",//metricSchemas,   // 🔑 Injected from JSON
							required = ""//metricSchemas.Keys.ToArray() // all metric names required
						}
					}
				},
                function_call = new
                {
                    name = "assess_claim_metrics"
                },
                temperature = 0.2
            };


            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            //Console.WriteLine($"claim extracted by llm: \n {rawJson}");

            var extractClaimScore = OpenAIResponseParser.ParseExtractClaimScore(rawJson);

            return extractClaimScore;
        }
        public async Task<ClaimScore> CalculateClaimMetricsAsync(string claimText, Dictionary<string, object> metricSchemas)
        {
            var payload = new
            {
                model = "gpt-4o",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are an insurance claims assistant. Based on the FNOL document text, assess claim metrics. For each metric, return both a calculated value and detailed reasoning."
                    },
                    new
                    {
                        role = "system",
                        content = $"Also provide reasoning, wherever required, based on historical data provided. {JsonConvert.SerializeObject(enrichmentJson)}"
                    },
                    new
                    {
                        role = "user",
                        content = claimText
                    }
                },
                functions = new[]
                {
                    new
                    {
                        name = "assess_claim_metrics",
                        description = "Assess key metrics for the claim including severity, settlement cost, litigation propensity, fraud indications, complexity, and policy coverage checks.",
                        parameters = new
                        {
                            type = "object",
                            properties = metricSchemas,   // 🔑 Injected from JSON
							required = metricSchemas.Keys.ToArray() // all metric names required
						}
                    }
                },
                function_call = new
                {
                    name = "assess_claim_metrics"
                },
                temperature = 0.2
            };


            string rawResponseJson = await PostOpenAIAsync("chat/completions", payload);

            //Console.WriteLine($"claim extracted by llm: \n {rawJson}");

            var claimScore = OpenAiFunctionParser.ParseFunctionArguments<ClaimScore>(rawResponseJson);
            
            return claimScore;
        }
        public async Task<ClaimScore> WitnessStatementAssessmentAsync(string claimText)
        {
            var payload = new
            {
                model = "gpt-4o",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are an insurance claims assistant. Based on the FNOL document text, assess claim metrics. For each metric, return both a calculated value and detailed reasoning."
                    },
                    new
                    {
                        role = "user",
                        content = claimText // Replace with actual FNOL form text
                    }
                },
                functions = new[]
                {
                    new
                    {
                        name = "assess_claim_metrics",
                        description = "Assess key metrics for the claim including severity, settlement cost, litigation propensity, fraud indications, complexity, and policy coverage checks.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                // --- Existing properties ---
                                ["AtFault"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Who is at fault and why" },
                                        ["notes"] = new { type = "string", description = "Reasoning for Who is at fault and why." }
                                    }
                                },
                                ["NextSteps"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "What is the suggested next step for the adjuster" },
                                        ["notes"] = new { type = "string", description = "Reasoning What is the suggested next step for the adjuster." }
                                    }
                                },
                                ["SeverityOfLoss"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Estimated severity level (e.g., Low, Medium, High)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for severity assessment." }
                                    }
                                },
                                ["LikelySettlementCost"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Estimated likely settlement cost (numeric or range)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for settlement cost estimate, referencing historic data if possible." }
                                    }
                                },
                                ["LitigationPropensity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Litigation propensity level (e.g., Low, Medium, High)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for litigation propensity." }
                                    }
                                },
                                ["FraudIndication"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "boolean", description = "Whether fraud indicators are present." },
                                        ["notes"] = new { type = "string", description = "Reasoning or evidence for fraud suspicion." }
                                    }
                                },
                                ["ClaimComplexity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Complexity level (e.g., Simple, Moderate, Complex)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for complexity assessment." }
                                    }
                                },

                                // --- New policy checks ---
                                ["WitnessStatementSummary"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Summarize witness statement and identify (if) any inconsistency between witness statement and FNOL document." },
                                        ["notes"] = new { type = "string", description = "Reasoning for (if) any inconsistency between witness statement and FNOL document." }
                                    }
                                }
                            },
                            required = new[]
                            {
                                "AtFault",
                                "NextSteps",
                                "SeverityOfLoss",
                                "LikelySettlementCost",
                                "LitigationPropensity",
                                "FraudIndication",
                                "ClaimComplexity",
                                "WitnessStatementSummary"
                            }
                        }
                    }
                },
                function_call = new
                {
                    name = "assess_claim_metrics"
                },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            //Console.WriteLine($"claim extracted by llm: \n {rawJson}");

            var extractClaimScore = OpenAIResponseParser.ParseExtractClaimScore(rawJson);

            return extractClaimScore;
        }
        public async Task<ClaimScore> SubrogationAssessmentAsync(string claimText)
        {
            var payload = new
            {
                model = "gpt-4o",
                messages = new[]
                {
                    new
                    {
                        role = "system",
                        content = "You are an insurance claims assistant. Based on the FNOL document text, assess claim metrics. For each metric, return both a calculated value and detailed reasoning."
                    },
                    new
                    {
                        role = "user",
                        content = claimText // Replace with actual FNOL form text
                    }
                },
                functions = new[]
                {
                    new
                    {
                        name = "assess_claim_metrics",
                        description = "Assess key metrics for the claim including severity, settlement cost, litigation propensity, fraud indications, complexity, policy coverage, attorney demand insights, and expenses.",
                        parameters = new
                        {
                            type = "object",
                            properties = new Dictionary<string, object>
                            {
                                // --- Existing properties ---
                                ["AtFault"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Who is at fault and why" },
                                        ["notes"] = new { type = "string", description = "Reasoning for Who is at fault and why." }
                                    }
                                },
                                ["NextSteps"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "What is the suggested next step for the adjuster" },
                                        ["notes"] = new { type = "string", description = "Reasoning What is the suggested next step for the adjuster." }
                                    }
                                },
                                ["SeverityOfLoss"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Estimated severity level (e.g., Low, Medium, High)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for severity assessment." }
                                    }
                                },
                                ["LikelySettlementCost"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Estimated likely settlement cost (numeric or range)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for settlement cost estimate, referencing historic data if possible." }
                                    }
                                },
                                ["LitigationPropensity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Litigation propensity level (e.g., Low, Medium, High)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for litigation propensity." }
                                    }
                                },
                                ["FraudIndication"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "boolean", description = "Whether fraud indicators are present." },
                                        ["notes"] = new { type = "string", description = "Reasoning or evidence for fraud suspicion." }
                                    }
                                },
                                ["ClaimComplexity"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Complexity level (e.g., Simple, Moderate, Complex)." },
                                        ["notes"] = new { type = "string", description = "Reasoning for complexity assessment." }
                                    }
                                },

                                // --- New attorney & expense checks ---
                                ["AttorneyDemandSummary"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Summary of information submitted as part of the attorney demand document." },
                                        ["notes"] = new { type = "string", description = "Details of what was submitted and its relevance." }
                                    }
                                },
                                ["WitnessAttorneyConsistency"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "boolean", description = "Are there inconsistencies between witness statement, FNOL document, and attorney statement?" },
                                        ["notes"] = new { type = "string", description = "Explain inconsistencies, if any, and potential fraud concerns." }
                                    }
                                },
                                ["ClaimedExpensesSummary"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Summarize the expenses claimed as part of this document." },
                                        ["notes"] = new { type = "string", description = "List and reasoning of expenses included." }
                                    }
                                },
                                ["UncoveredExpenses"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Identify any expenses that are not covered by the policy." },
                                        ["notes"] = new { type = "string", description = "Reasoning why these expenses are excluded." }
                                    }
                                },
                                ["UnrelatedExpenses"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Identify any expenses that are unrelated to this claim." },
                                        ["notes"] = new { type = "string", description = "Reasoning why these expenses are unrelated." }
                                    }
                                },
                                ["ExpenseDiscrepancies"] = new
                                {
                                    type = "object",
                                    properties = new Dictionary<string, object>
                                    {
                                        ["value"] = new { type = "string", description = "Summarize any discrepancies between expenses claimed and supporting invoices." },
                                        ["notes"] = new { type = "string", description = "Details of mismatches or missing documentation." }
                                    }
                                }
                            },
                            required = new[]
                            {
                                "AtFault",
                                "NextSteps",
                                "SeverityOfLoss",
                                "LikelySettlementCost",
                                "LitigationPropensity",
                                "FraudIndication",
                                "ClaimComplexity",
                                "AttorneyDemandSummary",
                                "WitnessAttorneyConsistency",
                                "ClaimedExpensesSummary",
                                "UncoveredExpenses",
                                "UnrelatedExpenses",
                                "ExpenseDiscrepancies"
                            }
                        }
                    }
                },
                function_call = new
                {
                    name = "assess_claim_metrics"
                },
                temperature = 0.2
            };

            string rawJson = await PostOpenAIAsync("chat/completions", payload);

            //Console.WriteLine($"claim extracted by llm: \n {rawJson}");

            var extractClaimScore = OpenAIResponseParser.ParseExtractClaimScore(rawJson);

            return extractClaimScore;
        }
        private static object CreateProperty(string description)
        {
            return new
            {
                type = "object",
                description,
                properties = new Dictionary<string, object>
                {
                    ["value"] = new
                    {
                        type = "string",
                        description = "Extracted value for this field."
                    },
                    ["notes"] = new
                    {
                        type = "string",
                        description = "Explanation of where and how this field was extracted from the text."
                    }
                }
            };
        }
        private static object CreateDateProperty(string description)
        {
            return new
            {
                type = "object",
                description,
                properties = new Dictionary<string, object>
                {
                    ["value"] = new
                    {
                        type = "string",
                        format = "date",
                        description = "The date in 'yyyy-mm-dd' format.",
                        @default = "" // ensure we get at least an empty string
                    },
                    ["notes"] = new
                    {
                        type = "string",
                        description = "Explanation of where and how this date was extracted from the text.",
                        @default = ""
                    }
                },
                required = new[] { "value", "notes" }
            };
        }
        private static object CreateNumberProperty(string description)
        {
            return new
            {
                type = "object",
                description,
                properties = new Dictionary<string, object>
                {
                    ["value"] = new
                    {
                        type = "number",
                        description = "Extracted numeric value."
                    },
                    ["notes"] = new
                    {
                        type = "string",
                        description = "Explanation of where and how this value was extracted from the text."
                    }
                }
            };
        }

        // Helper schema generator
        static object MetricSchema(string desc, bool isBoolean = false)
        {
            var valueSchema = isBoolean
                ? new { type = "boolean", description = "True/False value" }
                : new { type = "string", description = "Concise output value (e.g., Low, Medium, High, or range)" };

            return new
            {
                type = "object",
                description = desc,
                properties = new Dictionary<string, object>
                {
                    ["Value"] = valueSchema,
                    ["Notes"] = new { type = "string", description = "Readable summary for adjusters" },
                    ["Reasoning"] = new { type = "string", description = "Detailed structured reasoning with at least 3 points" },
                    ["Evidence"] = new { type = "string", description = "Supporting evidence (documents, witness, enrichment, etc.)" },
                    ["ConfidenceLabel"] = new { type = "string", description = "Confidence bucket (Low, Medium, High)" },
                    ["ConfidenceValue"] = new { type = "number", description = "Confidence score as float between 0 and 1" }
                }
            };
        }
    }
}
