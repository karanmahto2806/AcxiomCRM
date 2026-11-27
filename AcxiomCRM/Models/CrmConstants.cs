namespace AcxiomCRM.Models;

public static class CrmConstants
{
    // Indian 10-digit mobile or general 10-15 digit phone validation pattern
    public const string PhoneRegex = @"^[6-9]\d{9}$";
    public const string PhoneErrorMessage = "Enter a valid phone number.";

    public static class CustomerStatuses
    {
        public const string Active = "Active";
        public const string Inactive = "Inactive";
        public static readonly string[] All = { Active, Inactive };
    }

    public static class LeadStatuses
    {
        public const string New = "New";
        public const string Contacted = "Contacted";
        public const string Qualified = "Qualified";
        public const string Unqualified = "Unqualified";
        public const string Converted = "Converted";
        public const string Lost = "Lost";

        public static readonly string[] All = { New, Contacted, Qualified, Unqualified, Converted, Lost };
        public static readonly string[] Closed = { Unqualified, Converted, Lost };
    }

    public static class LeadSources
    {
        public static readonly string[] All = { "Website", "Referral", "Cold Call", "Campaign", "Social Media", "Partner", "Other" };
    }

    public static class Priorities
    {
        public static readonly string[] All = { "Low", "Medium", "High" };
    }

    public static class OpportunityStages
    {
        public const string Qualification = "Qualification";
        public const string Proposal = "Proposal";
        public const string Negotiation = "Negotiation";
        public const string Won = "Won";
        public const string Lost = "Lost";

        public static readonly string[] All = { Qualification, Proposal, Negotiation, Won, Lost };
    }

    public static class OpportunityStatuses
    {
        public const string Open = "Open";
        public const string Won = "Won";
        public const string Lost = "Lost";

        public static readonly string[] All = { Open, Won, Lost };
    }

    public static class FollowUpStatuses
    {
        public const string Planned = "Planned";
        public const string Completed = "Completed";
        public const string Missed = "Missed";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Planned, Completed, Missed, Cancelled };
    }

    public static class FollowUpTypes
    {
        public static readonly string[] All = { "Call", "Email", "Meeting", "Demo", "Other" };
    }

    public static class ActivityTypes
    {
        public static readonly string[] All = { "Call", "Meeting", "Email", "Task" };
    }

    public static class ActivityStatuses
    {
        public const string Planned = "Planned";
        public const string Completed = "Completed";
        public const string Cancelled = "Cancelled";

        public static readonly string[] All = { Planned, Completed, Cancelled };
    }
}
