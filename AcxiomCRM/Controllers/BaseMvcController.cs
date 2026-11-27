using AcxiomCRM.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AcxiomCRM.Controllers;

// Base controller for authenticated MVC CRM pages.
// Enforces login + valid CRM role + automatic anti-forgery token validation on POST/PUT/DELETE.
[Authorize(Policy = Policies.CrmAccess)]
[AutoValidateAntiforgeryToken]
public abstract class BaseMvcController : Controller
{
}
