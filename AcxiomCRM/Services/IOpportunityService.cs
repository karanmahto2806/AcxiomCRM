using AcxiomCRM.ViewModels;

namespace AcxiomCRM.Services;

public interface IOpportunityService
{
    Task<OpportunitySearchViewModel> SearchAsync(string? name, int? customerId, string? stage, string? status, int page, int pageSize = 10);
    Task<OpportunityFormViewModel> PrepareCreateFormAsync();
    Task<(OpportunityDetailsViewModel? Details, bool Forbidden)> GetDetailsAsync(int id);
    Task<(OpportunityFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id);
    Task PopulateOptionsAsync(OpportunityFormViewModel model);
    Task<(bool Success, int OpportunityId, List<string> Errors)> CreateAsync(OpportunityFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(OpportunityFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id);
}
