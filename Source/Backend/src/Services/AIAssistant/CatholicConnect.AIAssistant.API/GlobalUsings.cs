global using FluentValidation;

global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.Mvc.Filters;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.AIAssistant.API;
global using CatholicConnect.AIAssistant.API.Constants;
global using CatholicConnect.AIAssistant.API.Security;
global using CatholicConnect.AIAssistant.Application.Constants;
global using CatholicConnect.AIAssistant.Application.Contracts.AIAssistant;
global using CatholicConnect.AIAssistant.Application.Contracts.AICustomer;
global using CatholicConnect.AIAssistant.Application.Contracts.StaffAccess;
global using CatholicConnect.AIAssistant.Application.Services.AIAssistant;
global using CatholicConnect.AIAssistant.Application.Services.AICustomer;
global using CatholicConnect.AIAssistant.Application.Services.StaffAccess;
global using CatholicConnect.AIAssistant.Infrastructure.Interfaces.AIAssistant;
global using CatholicConnect.AIAssistant.Infrastructure.Interfaces.AICustomer;
global using CatholicConnect.AIAssistant.Infrastructure.Interfaces.StaffAccess;
global using CatholicConnect.AIAssistant.Infrastructure.Models.Input.AIAssistant;
global using CatholicConnect.AIAssistant.Infrastructure.Models.Input.AICustomer;
global using CatholicConnect.AIAssistant.Infrastructure.Repositories.AIAssistant;
global using CatholicConnect.AIAssistant.Infrastructure.Repositories.AICustomer;
global using CatholicConnect.AIAssistant.Infrastructure.Repositories.StaffAccess;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Models;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
