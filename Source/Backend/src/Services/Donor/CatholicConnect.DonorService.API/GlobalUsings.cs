global using FluentValidation;

global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.Donor.API;
global using CatholicConnect.Donor.API.Constants;
global using CatholicConnect.Donor.Application.Contracts.Donor;
global using CatholicConnect.Donor.Application.Services.Donor;
global using CatholicConnect.Donor.Infrastructure.Interfaces.Donor;
global using CatholicConnect.Donor.Infrastructure.Models.Input.Donor;
global using CatholicConnect.Donor.Infrastructure.Repositories.Donor;
global using CatholicConnect.EDCommon.Application;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
