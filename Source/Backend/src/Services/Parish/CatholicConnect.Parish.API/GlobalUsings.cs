global using FluentValidation;

global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.DPCommon.Application;
global using CatholicConnect.Parish.API;
global using CatholicConnect.Parish.API.Constants;
global using CatholicConnect.Parish.Application.Contracts.Parish;
global using CatholicConnect.Parish.Application.Services.Parish;
global using CatholicConnect.Parish.Infrastructure.Interfaces.Parish;
global using CatholicConnect.Parish.Infrastructure.Models.Input.Parish;
global using CatholicConnect.Parish.Infrastructure.Repositories.Parish;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
