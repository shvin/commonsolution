using CS.Base.Domain.Claim;
using CS.Services.ClaimsGenie.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.ClaimsGenie.Interfaces
{
    public interface IOpenAIValidateEstimateClient
    {
        Task<ExtractedValidationResult> ValidateEstimateAgainstGuidelinesAsync(FlattenedLineItem invLineItem, string estimationGuidelines);
    }
}
