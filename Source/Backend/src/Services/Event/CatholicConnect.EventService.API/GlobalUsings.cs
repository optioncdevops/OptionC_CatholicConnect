global using FluentValidation;

global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.EDCommon.Application;
global using CatholicConnect.Event.API;
global using CatholicConnect.Event.API.Constants;
global using CatholicConnect.Event.Application.Contracts.Event;
global using CatholicConnect.Event.Application.Services.Event;
global using CatholicConnect.Event.Infrastructure.Interfaces.Event;
global using CatholicConnect.Event.Infrastructure.Models.Input.Event;
global using CatholicConnect.Event.Infrastructure.Repositories.Event;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
