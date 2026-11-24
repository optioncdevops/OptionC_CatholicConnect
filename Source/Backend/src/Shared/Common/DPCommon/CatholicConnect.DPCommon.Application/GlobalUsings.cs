global using System.Net;
global using System.Net.Http.Headers;
global using System.Text;
global using System.Text.Json;

global using FluentValidation;

global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;

global using CatholicConnect.DPCommon.Application.Constants;
global using CatholicConnect.DPCommon.Application.Contracts.CfrLaunch;
global using CatholicConnect.DPCommon.Application.Contracts.ReligiousPerson;
global using CatholicConnect.DPCommon.Application.Services.CfrLaunch;
global using CatholicConnect.DPCommon.Application.Settings;
global using CatholicConnect.DPCommon.Application.Contracts.LegacySync;
global using CatholicConnect.DPCommon.Application.Services.LegacySync;
global using CatholicConnect.DPCommon.Application.Services.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Constants;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.CfrLaunch;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Repositories.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Repositories.ReligiousPerson;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.CfrSync;
global using CatholicConnect.Unified.Enums;
global using CatholicConnect.Unified.LegacyDioceseApi;
global using CatholicConnect.Unified.Models;
global using CatholicConnect.Unified.Services;
