using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AcxiomCRM.Services;

public interface ILeadService
{
    Task<LeadSearchViewModel> SearchAsync(string? name, string? company, string? status, string? assignedTo, int page, int pageSize = 10);
    Task<(LeadDetailsViewModel? Details, bool Forbidden)> GetDetailsAsync(int id);
    Task<(LeadFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id);
    Task<(ConvertLeadViewModel? Model, bool Forbidden, string? Error)> GetForConvertAsync(int id);
    Task<List<SelectListItem>> GetAssignableUsersAsync();
    List<string> GetAllowedNextStatuses(string? currentStatus);
    Task<(bool Success, int LeadId, List<string> Errors)> CreateAsync(LeadFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(LeadFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, int CustomerId, List<string> Errors)> ConvertAsync(ConvertLeadViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id);
}
