global using FluentValidation;

global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.EventAcutis.API;
global using CatholicConnect.EventAcutis.API.Constants;
global using CatholicConnect.EventAcutis.Application.Contracts.EventAcutis;
global using CatholicConnect.EventAcutis.Application.Services.EventAcutis;
global using CatholicConnect.EventAcutis.Infrastructure.Interfaces.EventAcutis;
global using CatholicConnect.EventAcutis.Infrastructure.Models.Input.EventAcutis;
global using CatholicConnect.EventAcutis.Infrastructure.Repositories.EventAcutis;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
