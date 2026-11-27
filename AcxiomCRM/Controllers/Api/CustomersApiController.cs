using AcxiomCRM.Data;
using AcxiomCRM.DTOs;
using AcxiomCRM.Services;
using AcxiomCRM.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AcxiomCRM.Controllers.Api;

[ApiController]
[Route("api/customers")]
[Authorize(Policy = Policies.CrmAccess)]
public class CustomersApiController : ControllerBase
{
    private readonly ApplicationDbContext _db;
    private readonly ICustomerService _customerService;
    private readonly ICurrentUserService _currentUser;

    public CustomersApiController(
        ApplicationDbContext db,
        ICustomerService customerService,
        ICurrentUserService currentUser)
    {
        _db = db;
        _customerService = customerService;
        _currentUser = currentUser;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<CustomerDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll([FromQuery] string? search)
    {
        var query = _db.Customers.AsNoTracking();
        if (!_currentUser.CanViewTeamRecords)
        {
            var userId = _currentUser.UserId;
            query = query.Where(c => c.OwnerId == userId || c.CreatedBy == userId);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                c.CustomerName.Contains(term) ||
                c.Email.Contains(term) ||
                c.Phone.Contains(term) ||
                (c.CompanyName != null && c.CompanyName.Contains(term)));
        }

        var items = await query
            .OrderByDescending(c => c.CreatedDate)
            .Select(c => new CustomerDto
            {
                CustomerId = c.CustomerId,
                CustomerCode = c.CustomerCode,
                CustomerName = c.CustomerName,
                Email = c.Email,
                Phone = c.Phone,
                CompanyName = c.CompanyName,
                Address = c.Address,
                City = c.City,
                State = c.State,
                Status = c.Status,
                Notes = c.Notes,
                OwnerId = c.OwnerId,
                CreatedDate = c.CreatedDate
            })
            .ToListAsync();

        return Ok(items);
    }

    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var customer = await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.CustomerId == id);
        if (customer == null)
        {
            return NotFound(new ApiErrorResponse { Status = 404, Message = "Customer not found." });
        }

        if (!_currentUser.CanAccessRecord(customer.OwnerId, customer.CreatedBy))
        {
            return Forbid();
        }

        return Ok(new CustomerDto
        {
            CustomerId = customer.CustomerId,
            CustomerCode = customer.CustomerCode,
            CustomerName = customer.CustomerName,
            Email = customer.Email,
            Phone = customer.Phone,
            CompanyName = customer.CompanyName,
            Address = customer.Address,
            City = customer.City,
            State = customer.State,
            Status = customer.Status,
            Notes = customer.Notes,
            OwnerId = customer.OwnerId,
            CreatedDate = customer.CreatedDate
        });
    }

    [HttpPost]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CustomerUpsertDto dto)
    {
        var form = new CustomerFormViewModel
        {
            CustomerName = dto.CustomerName,
            Email = dto.Email,
            Phone = dto.Phone,
            CompanyName = dto.CompanyName,
            Address = dto.Address,
            City = dto.City,
            State = dto.State,
            Status = dto.Status,
            Notes = dto.Notes,
            OwnerId = dto.OwnerId
        };

        var (success, customerId, errors) = await _customerService.CreateAsync(form);
        if (!success)
        {
            var isConflict = errors.Any(e => e.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                                          || e.Contains("Duplicate", StringComparison.OrdinalIgnoreCase));
            var status = isConflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return StatusCode(status, new ApiErrorResponse
            {
                Status = status,
                Message = errors.FirstOrDefault() ?? "Validation failed.",
                Errors = errors
            });
        }

        return CreatedAtAction(nameof(GetById), new { id = customerId }, new { customerId });
    }

    [HttpPut("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] CustomerUpsertDto dto)
    {
        var form = new CustomerFormViewModel
        {
            CustomerId = id,
            CustomerName = dto.CustomerName,
            Email = dto.Email,
            Phone = dto.Phone,
            CompanyName = dto.CompanyName,
            Address = dto.Address,
            City = dto.City,
            State = dto.State,
            Status = dto.Status,
            Notes = dto.Notes,
            OwnerId = dto.OwnerId
        };

        var (success, notFound, forbidden, errors) = await _customerService.UpdateAsync(form);
        if (forbidden) return Forbid();
        if (notFound) return NotFound(new ApiErrorResponse { Status = 404, Message = "Customer not found." });

        if (!success)
        {
            var isConflict = errors.Any(e => e.Contains("already exists", StringComparison.OrdinalIgnoreCase)
                                          || e.Contains("Duplicate", StringComparison.OrdinalIgnoreCase));
            var status = isConflict ? StatusCodes.Status409Conflict : StatusCodes.Status400BadRequest;
            return StatusCode(status, new ApiErrorResponse
            {
                Status = status,
                Message = errors.FirstOrDefault() ?? "Validation failed.",
                Errors = errors
            });
        }

        return Ok(new { message = "Customer updated successfully." });
    }

    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(int id)
    {
        var (success, notFound, forbidden, message) = await _customerService.DeleteAsync(id);
        if (forbidden) return Forbid();
        if (notFound) return NotFound(new ApiErrorResponse { Status = 404, Message = message });
        if (!success) return BadRequest(new ApiErrorResponse { Status = 400, Message = message });

        return Ok(new { message });
    }
}
