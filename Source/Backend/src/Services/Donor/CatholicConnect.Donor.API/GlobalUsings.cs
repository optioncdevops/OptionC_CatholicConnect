global using System.Security.Claims;
global using System.Text;

global using FluentValidation;

global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.Mvc.Filters;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.Donor.API;
global using CatholicConnect.Donor.API.Constants;
global using CatholicConnect.Donor.API.Security;
global using CatholicConnect.Donor.Application.Constants;
global using CatholicConnect.Donor.Application.Contracts.Authentication;
global using CatholicConnect.Donor.Application.Contracts.Donor;
global using CatholicConnect.Donor.Application.Contracts.PasswordReset;
global using CatholicConnect.Donor.Application.Contracts.Registration;
global using CatholicConnect.Donor.Application.Services.Authentication;
global using CatholicConnect.Donor.Application.Services.Donor;
global using CatholicConnect.Donor.Application.Services.PasswordReset;
global using CatholicConnect.Donor.Application.Services.Registration;
global using CatholicConnect.Donor.Infrastructure.Constants;
global using CatholicConnect.Donor.Infrastructure.Interfaces.Authentication;
global using CatholicConnect.Donor.Infrastructure.Interfaces.Donor;
global using CatholicConnect.Donor.Infrastructure.Interfaces.PasswordReset;
global using CatholicConnect.Donor.Infrastructure.Interfaces.Registration;
global using CatholicConnect.Donor.Infrastructure.Models.Input.Authentication;
global using CatholicConnect.Donor.Infrastructure.Models.Input.Donor;
global using CatholicConnect.Donor.Infrastructure.Models.Input.Registration;
global using CatholicConnect.Donor.Infrastructure.Models.Output.Authentication;
global using CatholicConnect.Donor.Infrastructure.Repositories.Authentication;
global using CatholicConnect.Donor.Infrastructure.Repositories.Donor;
global using CatholicConnect.Donor.Infrastructure.Repositories.PasswordReset;
global using CatholicConnect.Donor.Infrastructure.Repositories.Registration;
global using CatholicConnect.EDCommon.Application;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.PasswordReset;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
