using CS.Base.Domain;
using CS.Base.Entities.Workflow;

namespace CS.Services.Shared.Workflows
{
    public interface IWorkflowBuilder
    {
        WorkflowDefinition Build(object context, AuthenticatedUserInfo? authenticatedUserInfo);
    }
}
