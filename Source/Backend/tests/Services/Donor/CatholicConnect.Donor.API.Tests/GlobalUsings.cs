global using System.Reflection;
global using System.Security.Claims;
global using System.Text;

global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.Mvc.Abstractions;
global using Microsoft.AspNetCore.Mvc.Filters;
global using Microsoft.AspNetCore.Mvc.Infrastructure;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.Extensions.Logging.Abstractions;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;

global using CatholicConnect.Core;
global using CatholicConnect.Donor.API.Controllers.Authentication;
global using CatholicConnect.Donor.API.Controllers.Donor;
global using CatholicConnect.Donor.API.Controllers.Registration;
global using CatholicConnect.Donor.API.Security;
global using CatholicConnect.Donor.API.Validators.Authentication;
global using CatholicConnect.Donor.API.Validators.Registration;
global using CatholicConnect.Donor.Application.Constants;
global using CatholicConnect.Donor.Application.Contracts.Authentication;
global using CatholicConnect.Donor.Application.Contracts.PasswordReset;
global using CatholicConnect.Donor.Application.Contracts.Registration;
global using CatholicConnect.Donor.Application.Services.Authentication;
global using CatholicConnect.Donor.Infrastructure.Constants;
global using CatholicConnect.Donor.Infrastructure.Interfaces.Authentication;
global using CatholicConnect.Donor.Infrastructure.Models.Input.Authentication;
global using CatholicConnect.Donor.Infrastructure.Models.Input.Registration;
global using CatholicConnect.Donor.Infrastructure.Models.Output.Authentication;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.Models;

global using Xunit;
