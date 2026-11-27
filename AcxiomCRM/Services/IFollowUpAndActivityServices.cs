using AcxiomCRM.ViewModels;

namespace AcxiomCRM.Services;

public interface IFollowUpService
{
    Task<FollowUpSearchViewModel> SearchAsync(DateTime? date, string? status, string? assignedTo, string? relatedSearch, string? scheduleView, int page, int pageSize = 10);
    Task<FollowUpFormViewModel> PrepareCreateFormAsync();
    Task<(FollowUpFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id);
    Task PopulateOptionsAsync(FollowUpFormViewModel model);
    Task<(bool Success, int FollowUpId, List<string> Errors)> CreateAsync(FollowUpFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(FollowUpFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, string Message)> CompleteAsync(int id);
    Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id);
}

public interface IActivityService
{
    Task<ActivitySearchViewModel> SearchAsync(string? activityType, DateTime? date, string? status, string? assignedTo, int page, int pageSize = 10);
    Task<ActivityFormViewModel> PrepareCreateFormAsync();
    Task<(ActivityFormViewModel? Form, bool Forbidden)> GetForEditAsync(int id);
    Task PopulateOptionsAsync(ActivityFormViewModel model);
    Task<(bool Success, int ActivityId, List<string> Errors)> CreateAsync(ActivityFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, List<string> Errors)> UpdateAsync(ActivityFormViewModel model);
    Task<(bool Success, bool NotFound, bool Forbidden, string Message)> DeleteAsync(int id);
}
