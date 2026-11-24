global using System.Data;

global using Dapper;

global using Microsoft.AspNetCore.Http;

global using CatholicConnect.DPCommon.Infrastructure.Constants;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.ChurchEvent;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.Circular;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.News;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.Newsletter;
global using CatholicConnect.DPCommon.Infrastructure.Interfaces.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.ChurchEvent;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.Circular;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.News;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.Newsletter;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.ChurchEvent;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.Circular;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.LegacySync;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.News;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.Newsletter;
global using CatholicConnect.DPCommon.Infrastructure.Models.Output.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Repositories.News;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.Enums;
global using CatholicConnect.Unified.LegacyDioceseApi;
global using CatholicConnect.Unified.Models;
