using CS.Base.Domain.OpenAI;
using CS.Infra.OpenAI.Entities;
using CS.Infrastructure.AzureTableStorage.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.OpenAI.Helpers
{
    public class OpenAICostLogger
    {
        private readonly IEntityService<OpenAICostLogEntity> _OAICostLogService;
        public OpenAICostLogger(IEntityService<OpenAICostLogEntity> OAICostLogService)
        {
            _OAICostLogService = OAICostLogService;
        }
        public async Task LogAsync(OpenAIUsageDto entity)
        {

        }
    }
}
