using CS.Base.Domain.Workflow;
using CS.Base.Interfaces.Workflow;
using CS.Services.LegalGenie.Commands;
using CS.Worker.Workflow.Workflows;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CS.Worker.Workflow.Factory
{
    public class WorkflowConfiguratorFactory : IWorkflowConfiguratorFactory
    {
        private readonly IServiceProvider _serviceProvider;

        public WorkflowConfiguratorFactory(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public WorkflowConfigurator? GetConfigurator(string workflowName)
        {
            return workflowName switch
            {
                "CreateCaseFromDocument" => _serviceProvider.GetRequiredService<CreateCaseFromDocument>(),
                "ProcessCaseDiaryEntry" => _serviceProvider.GetRequiredService<ProcessCaseDairyEntry>(),
                "ProcessDocument" => _serviceProvider.GetRequiredService<IndexDocument>(),
                "ProcessGenericDocument" => _serviceProvider.GetRequiredService<ProcessGenericDocument>(),
                "ProcessCaseDocument" => _serviceProvider.GetRequiredService<IndexCaseDocument>(),
                // Add other workflows here in the future:
                // "ClassifyDocument" => _serviceProvider.GetRequiredService<ClassifyDocumentWorkflowConfigurator>(),
                _ => null
            };
        }
    }
}
