using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AcxiomCRM.Services;

public interface ICustomerService
{
    Task<CustomerSearchViewModel> SearchAsync(string? name, string? email, string? phone, string? company, int page, int pageSize = 10);
    Task<(CustomerDetailsViewModel? Details, bool Forbidden)> GetDetailsAsync(int id);
    Task<(CustomerFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id);
    Task<List<SelectListItem>> GetOwnerOptionsAsync();
    Task<(bool Success, int CustomerId, List<string> Errors)> CreateAsync(CustomerFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(CustomerFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id);
}
