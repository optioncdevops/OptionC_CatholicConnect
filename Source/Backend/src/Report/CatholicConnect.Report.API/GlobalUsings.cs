global using System.Text.RegularExpressions;

global using FluentValidation;

global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Report.API;
global using CatholicConnect.Report.API.Constants;
global using CatholicConnect.Report.Application.Constants;
global using CatholicConnect.Report.Application.Contracts.Engine;
global using CatholicConnect.Report.Application.Contracts.Report;
global using CatholicConnect.Report.Application.Services.Engine;
global using CatholicConnect.Report.Application.Services.Report;
global using CatholicConnect.Report.Infrastructure.Constants;
global using CatholicConnect.Report.Infrastructure.Interfaces.Report;
global using CatholicConnect.Report.Infrastructure.Models.Input.Report;
global using CatholicConnect.Report.Infrastructure.Repositories.Report;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Report;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
