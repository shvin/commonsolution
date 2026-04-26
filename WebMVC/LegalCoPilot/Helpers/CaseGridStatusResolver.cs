using CS.Base.Domain.Case;
using CS.Base.Enums;

namespace LegalCoPilot.Helpers
{
    public static class CaseGridStatusResolver
    {
        public static CaseGridStatusDto Resolve(CaseLifecycleStatus caseStatus, CaseSetupWorkflowStatus? setupStatus)
        {
            // 🔴 Workflow-driven states FIRST
            if (setupStatus.HasValue)
            {
                return setupStatus.Value switch
                {
                    CaseSetupWorkflowStatus.Queued => new()
                    {
                        Code = "QUEUED",
                        Label = "Queued",
                        BadgeClass = "badge-queued",
                        Icon = "fa-clock"
                    },

                    CaseSetupWorkflowStatus.InProgress => new()
                    {
                        Code = "IN_PROGRESS",
                        Label = "Extracting",
                        BadgeClass = "badge-processing",
                        Icon = "fa-spinner fa-spin"
                    },

                    CaseSetupWorkflowStatus.Failed => new()
                    {
                        Code = "SETUP_FAILED",
                        Label = "Setup Failed",
                        BadgeClass = "badge-error",
                        Icon = "fa-exclamation-circle"
                    },

                    CaseSetupWorkflowStatus.NeedsReview => new()
                    {
                        Code = "NEEDS_REVIEW",
                        Label = "Needs Review",
                        BadgeClass = "badge-warning",
                        Icon = "fa-exclamation-triangle"
                    },

                    CaseSetupWorkflowStatus.Success => new()
                    {
                        Code = "READY",
                        Label = "Ready",
                        BadgeClass = "badge-success",
                        Icon = "fa-check-circle"
                    },

                    _ => ResolveCaseOnly(caseStatus)
                };
            }

            // 🟢 No workflow → pure case lifecycle
            return ResolveCaseOnly(caseStatus);
        }

        private static CaseGridStatusDto ResolveCaseOnly(CaseLifecycleStatus caseStatus)
        {
            return caseStatus switch
            {
                CaseLifecycleStatus.Draft => new()
                {
                    Code = "DRAFT",
                    Label = "Draft",
                    BadgeClass = "badge-draft"
                },

                /*CaseLifecycleStatus.PendingInformation => new()
                {
                    Code = "PENDING_INFO",
                    Label = "Pending Info",
                    BadgeClass = "badge-pending"
                },

                CaseLifecycleStatus.UnderReview => new()
                {
                    Code = "UNDER_REVIEW",
                    Label = "Under Review",
                    BadgeClass = "badge-review"
                },*/

                CaseLifecycleStatus.Active => new()
                {
                    Code = "ACTIVE",
                    Label = "Active",
                    BadgeClass = "badge-active"
                },

                CaseLifecycleStatus.OnHold => new()
                {
                    Code = "ON_HOLD",
                    Label = "On Hold",
                    BadgeClass = "badge-hold"
                },

                CaseLifecycleStatus.Disposed or CaseLifecycleStatus.Closed => new()
                {
                    Code = "CLOSED",
                    Label = "Closed",
                    BadgeClass = "badge-closed"
                },

                CaseLifecycleStatus.Archived => new()
                {
                    Code = "ARCHIVED",
                    Label = "Archived",
                    BadgeClass = "badge-archived"
                },

                _ => new()
                {
                    Code = "UNKNOWN",
                    Label = "Unknown",
                    BadgeClass = "badge-default"
                }
            };
        }
    }
}
