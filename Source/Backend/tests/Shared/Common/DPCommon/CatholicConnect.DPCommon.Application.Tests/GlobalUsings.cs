global using System.Net;
global using System.Text;

global using FluentValidation;

global using Microsoft.AspNetCore.Http;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging.Abstractions;
global using Microsoft.Extensions.Options;

global using CatholicConnect.DPCommon.Application.Constants;
global using CatholicConnect.DPCommon.Application.Contracts.LegacySync;
global using CatholicConnect.DPCommon.Application.Contracts.ReligiousPerson;
global using CatholicConnect.DPCommon.Application.Services.CfrLaunch;
global using CatholicConnect.DPCommon.Application.Services.LegacySync;
global using CatholicConnect.DPCommon.Application.Services.ReligiousPerson;
global using CatholicConnect.DPCommon.Application.Validators.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Constants;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Repositories.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Repositories.ReligiousPerson;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.CfrSync;
global using CatholicConnect.Unified.LegacyDioceseApi;
global using CatholicConnect.Unified.Models;
global using CatholicConnect.Unified.Services;

global using Xunit;
