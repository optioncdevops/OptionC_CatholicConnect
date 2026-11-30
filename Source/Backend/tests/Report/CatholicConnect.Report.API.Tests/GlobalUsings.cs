global using System.Security.Claims;
global using System.Text;
global using System.Text.Json;

global using DevExpress.XtraReports.UI;
global using DevExpress.XtraReports.Web.ClientControls;

global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;

global using CatholicConnect.Report.API.Common;
global using CatholicConnect.Report.API.Controllers.Report;
global using CatholicConnect.Report.API.Controllers.ReportPortal;
global using CatholicConnect.Report.API.Models.ReportPortal;
global using CatholicConnect.Report.API.Reports;
global using CatholicConnect.Report.API.Reports.Functions;
global using CatholicConnect.Report.API.Security;
global using CatholicConnect.Report.API.Services;
global using CatholicConnect.Report.API.Tests.Security;
global using CatholicConnect.Report.API.Validators.Report;
global using CatholicConnect.Report.Application.Constants;
global using CatholicConnect.Report.Application.Contracts.Report;
global using CatholicConnect.Report.Infrastructure.Models.Input.Report;
global using CatholicConnect.Report.Infrastructure.Models.Output.Report;
global using CatholicConnect.Report.Infrastructure.Common;
global using CatholicConnect.Report.Infrastructure.Common.Models;

global using Xunit;

global using static CatholicConnect.Report.Infrastructure.Common.Constant;
