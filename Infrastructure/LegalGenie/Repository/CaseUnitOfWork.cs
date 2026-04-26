using CS.Infra.Repository.LegalGenie;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Infra.LegalGenie.Repository
{
    public class CaseUnitOfWork : ICaseUnitOfWork
    {
        public ICaseRepository Cases { get; }
        /*public IHearingRepository Hearings { get; }*/

        public CaseUnitOfWork(
            ICaseRepository caseRepository/*,
            IHearingRepository hearingRepository*/)
        {
            Cases = caseRepository;
            /*Hearings = hearingRepository;*/
        }
    }
}
