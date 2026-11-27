using System.ComponentModel.DataAnnotations;
using AcxiomCRM.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace AcxiomCRM.Validation;

// Validates that a date is today or in the future for active/planned records.
// Emits unobtrusive client-side attributes AND enforces the rule on the server.
[AttributeUsage(AttributeTargets.Property)]
public class NotInPastDateAttribute : ValidationAttribute, IClientModelValidator
{
    public bool AllowWhenClosed { get; set; } = true;

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not DateTime dateValue)
        {
            return ValidationResult.Success;
        }

        if (AllowWhenClosed)
        {
            var statusProp = validationContext.ObjectType.GetProperty("Status");
            var statusVal = statusProp?.GetValue(validationContext.ObjectInstance) as string;
            var stageProp = validationContext.ObjectType.GetProperty("Stage");
            var stageVal = stageProp?.GetValue(validationContext.ObjectInstance) as string;

            if (statusVal is CrmConstants.FollowUpStatuses.Completed
                or CrmConstants.FollowUpStatuses.Missed
                or CrmConstants.FollowUpStatuses.Cancelled
                or CrmConstants.OpportunityStatuses.Won
                or CrmConstants.OpportunityStatuses.Lost
                || stageVal is CrmConstants.OpportunityStages.Won
                or CrmConstants.OpportunityStages.Lost)
            {
                return ValidationResult.Success;
            }
        }

        if (dateValue.Date < DateTime.Today)
        {
            return new ValidationResult(ErrorMessage ?? "Date cannot be in the past.");
        }

        return ValidationResult.Success;
    }

    public void AddValidation(ClientModelValidationContext context)
    {
        context.Attributes.TryAdd("data-val", "true");
        context.Attributes.TryAdd("data-val-notpastdate", ErrorMessage ?? "Date cannot be in the past.");
    }
}
