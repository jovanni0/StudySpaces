using StudySpaces.Approvals.Domain.ValueObjects;

namespace StudySpaces.Approvals.Domain.Policies;


public sealed record ApprovalPolicy(Duration ApprovalThreshold, TimeSpan ReminderLead);
