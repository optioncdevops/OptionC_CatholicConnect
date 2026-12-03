global using FluentValidation;

global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.JobPortal.API;
global using CatholicConnect.JobPortal.API.Constants;
global using CatholicConnect.JobPortal.Application.Contracts.JobPortal;
global using CatholicConnect.JobPortal.Application.Services.JobPortal;
global using CatholicConnect.JobPortal.Infrastructure.Interfaces.JobPortal;
global using CatholicConnect.JobPortal.Infrastructure.Models.Input.JobPortal;
global using CatholicConnect.JobPortal.Infrastructure.Repositories.JobPortal;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
