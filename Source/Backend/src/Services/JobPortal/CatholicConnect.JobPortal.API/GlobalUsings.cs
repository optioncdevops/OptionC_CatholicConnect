global using System.Security.Claims;
global using System.Text;
global using System.Threading.RateLimiting;

global using FluentValidation;

global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.RateLimiting;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.DPCommon.Application;
global using CatholicConnect.JobPortal.API;
global using CatholicConnect.JobPortal.API.Constants;
global using CatholicConnect.JobPortal.API.Security;
global using CatholicConnect.JobPortal.Application.Constants;
global using CatholicConnect.JobPortal.Application.Contracts.Authentication;
global using CatholicConnect.JobPortal.Application.Contracts.JobPortal;
global using CatholicConnect.JobPortal.Application.Services.Authentication;
global using CatholicConnect.JobPortal.Application.Services.JobPortal;
global using CatholicConnect.JobPortal.Infrastructure.Constants;
global using CatholicConnect.JobPortal.Infrastructure.Interfaces.Authentication;
global using CatholicConnect.JobPortal.Infrastructure.Interfaces.JobPortal;
global using CatholicConnect.JobPortal.Infrastructure.Models.Input.Authentication;
global using CatholicConnect.JobPortal.Infrastructure.Models.Input.JobPortal;
global using CatholicConnect.JobPortal.Infrastructure.Models.Output.Authentication;
global using CatholicConnect.JobPortal.Infrastructure.Repositories.Authentication;
global using CatholicConnect.JobPortal.Infrastructure.Repositories.JobPortal;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.Enums;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
