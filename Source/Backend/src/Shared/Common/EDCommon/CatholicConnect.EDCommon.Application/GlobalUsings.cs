global using System.Globalization;
global using System.Net;
global using System.Net.Http.Headers;
global using System.Text;
global using System.Text.Json;

global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;

global using CatholicConnect.EDCommon.Application.Constants;
global using CatholicConnect.EDCommon.Application.Contracts.CfrSync;
global using CatholicConnect.EDCommon.Application.Services.CfrSync;
global using CatholicConnect.EDCommon.Infrastructure.Constants;
global using CatholicConnect.EDCommon.Infrastructure.Interfaces.CfrLaunch;
global using CatholicConnect.EDCommon.Infrastructure.Interfaces.CfrSync;
global using CatholicConnect.EDCommon.Infrastructure.Models.Input.CfrSync;
global using CatholicConnect.EDCommon.Infrastructure.Models.Output.CfrLaunch;
global using CatholicConnect.EDCommon.Infrastructure.Models.Output.CfrSync;
global using CatholicConnect.EDCommon.Infrastructure.Repositories.CfrLaunch;
global using CatholicConnect.EDCommon.Infrastructure.Repositories.CfrSync;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.CfrSync;
global using CatholicConnect.Unified.Models;
global using CatholicConnect.Unified.Services;
