global using FluentValidation;

global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.ParishAcutis.API;
global using CatholicConnect.ParishAcutis.API.Constants;
global using CatholicConnect.ParishAcutis.Application.Contracts.ParishAcutis;
global using CatholicConnect.ParishAcutis.Application.Services.ParishAcutis;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.ParishAcutis;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Input.ParishAcutis;
global using CatholicConnect.ParishAcutis.Infrastructure.Repositories.ParishAcutis;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
