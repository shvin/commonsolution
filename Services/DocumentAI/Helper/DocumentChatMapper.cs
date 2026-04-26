using CS.Base.Domain.DocumentAI;
using CS.Services.DocumentAI.Entities;
using CS.Services.LegalGenie.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Services.DocumentAI.Helper
{
    public static class DocumentChatMapper
    {
        public static DocumentChatDto ToDto(this DocumentChatEntity entity)
        {
            return new DocumentChatDto
            {
                PublicId = entity.PublicId,
                Title = entity.Title,
                CreatedOn = entity.CreatedOn,
                CreatedBy = entity.CreatedBy
            };
        }
    }
}
