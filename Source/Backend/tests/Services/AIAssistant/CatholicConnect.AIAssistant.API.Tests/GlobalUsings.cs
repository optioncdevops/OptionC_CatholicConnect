global using System.Reflection;
global using System.Security.Claims;

global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.Mvc.Abstractions;
global using Microsoft.AspNetCore.Mvc.Filters;
global using Microsoft.AspNetCore.Mvc.Infrastructure;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging.Abstractions;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Core;
global using CatholicConnect.AIAssistant.API.Controllers.AICustomer;
global using CatholicConnect.AIAssistant.API.Controllers.AIAssistant;
global using CatholicConnect.AIAssistant.API.Security;
global using CatholicConnect.AIAssistant.API.Tests.Controllers;
global using CatholicConnect.AIAssistant.API.Validators.AICustomer;
global using CatholicConnect.AIAssistant.Application.Constants;
global using CatholicConnect.AIAssistant.Application.Contracts.AICustomer;
global using CatholicConnect.AIAssistant.Application.Contracts.StaffAccess;
global using CatholicConnect.AIAssistant.Infrastructure.Models.Input.AICustomer;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.Models;

global using Xunit;
