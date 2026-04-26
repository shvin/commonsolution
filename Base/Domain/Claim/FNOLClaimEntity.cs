using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CS.Base.Domain.Claim
{
    using CS.Base.Common;
    using System;
    using System.Collections.Generic;
    using System.Text.Json.Serialization;

    public class FNOLClaimEntity
    {
        [JsonPropertyName("FullName")]
        public StringField FullName { get; set; }
        
        [JsonPropertyName("DateOfBirth")]
        public StringField DateOfBirth { get; set; }

        [JsonPropertyName("Company")]
        public StringField Company { get; set; }

        [JsonPropertyName("Occupation")]
        public StringField Occupation { get; set; }

        [JsonPropertyName("Address")]
        public StringField Address { get; set; }

        [JsonPropertyName("PhoneNumber")]
        public StringField PhoneNumber { get; set; }

        [JsonPropertyName("EmailAddress")]
        public StringField EmailAddress { get; set; } = new StringField();

        [JsonPropertyName("PolicyNumber")]
        public StringField PolicyNumber { get; set; }

        [JsonPropertyName("DateOfIncident")]
        public DateField DateOfIncident { get; set; }

        [JsonPropertyName("TimeOfIncident")]
        public StringField TimeOfIncident { get; set; }

        [JsonPropertyName("LocationOfIncident")]
        public StringField LocationOfIncident { get; set; }

        [JsonPropertyName("DescriptionOfIncident")]
        public StringField DescriptionOfIncident { get; set; }

        [JsonPropertyName("Injuries")]
        public List<Injury> Injuries { get; set; } = new();
        
        [JsonPropertyName("Witnesses")]
        public List<Witness> Witnesses { get; set; } = new();

        [JsonPropertyName("ItemsInvolved")]
        public List<ClaimItem> ItemsInvolved { get; set; }

        [JsonPropertyName("PhotosAttached")]
        public bool PhotosAttached { get; set; }

        [JsonPropertyName("InvoiceAttached")]
        public bool InvoiceAttached { get; set; }

        [JsonPropertyName("PoliceReportAttached")]
        public bool PoliceReportAttached { get; set; }

        [JsonPropertyName("ClaimType")]
        public StringField ClaimType { get; set; }

        [JsonPropertyName("CoverageCategory")]
        public StringField CoverageCategory { get; set; }

        [JsonPropertyName("PreferredContactMethod")]
        public StringField PreferredContactMethod { get; set; }

        [JsonPropertyName("DeclarationSignature")]
        public StringField DeclarationSignature { get; set; }

        [JsonPropertyName("DeclarationDate")]
        public DateField DeclarationDate { get; set; }
    }

    public class ClaimItem
    {
        [JsonPropertyName("ItemDescription")]
        public StringField ItemDescription { get; set; }

        [JsonPropertyName("ModelOrSerialNumber")]
        public StringField ModelOrSerialNumber { get; set; }

        [JsonPropertyName("PurchaseDate")]
        public StringField PurchaseDate { get; set; }

        [JsonPropertyName("ValueOrCost")]
        public StringField ValueOrCost { get; set; }
    }
    public class Injury
    {
        [JsonPropertyName("InjuryComplaint")]
        public StringField InjuryComplaint { get; set; }

        [JsonPropertyName("MedicalCareAtScene")]
        public StringField MedicalCareAtScene { get; set; }

        [JsonPropertyName("EmergencyServicesCalled")]
        public bool EmergencyServicesCalled { get; set; }

        [JsonPropertyName("TakenToHospital")]
        public bool TakenToHospital { get; set; }

        [JsonPropertyName("HospitalName")]
        public StringField HospitalName { get; set; }
    }
    public class Witness
    {
        [JsonPropertyName("WitnessName")]
        public StringField WitnessName { get; set; }

        [JsonPropertyName("WitnessAddress")]
        public StringField WitnessAddress { get; set; }

        [JsonPropertyName("WitnessPhoneNumber")]
        public StringField WitnessPhoneNumber { get; set; }
    }

}
