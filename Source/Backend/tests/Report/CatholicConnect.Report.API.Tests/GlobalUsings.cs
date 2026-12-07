global using System.Globalization;
global using System.Reflection;
global using System.Security.Claims;
global using System.Text;

global using DevExpress.AspNetCore.Reporting.ReportDesigner.Native.Services;
global using DevExpress.XtraReports.UI;
global using DevExpress.XtraReports.Web.ClientControls;
global using DevExpress.XtraReports.Web.ReportDesigner.Services;

global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.Mvc.Filters;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;

global using CatholicConnect.Report.API.Common;
global using CatholicConnect.Report.API.Controllers.CertificateDesigner;
global using CatholicConnect.Report.API.Controllers.Report;
global using CatholicConnect.Report.API.Reports;
global using CatholicConnect.Report.API.Reports.Functions;
global using CatholicConnect.Report.API.Services;
global using CatholicConnect.Report.API.Validators.Report;
global using CatholicConnect.Report.Application.Constants;
global using CatholicConnect.Report.Application.Contracts.Report;
global using CatholicConnect.Report.Application.Services.Report;
global using CatholicConnect.Report.Infrastructure.Constants;
global using CatholicConnect.Report.Infrastructure.Models.Input.Report;
global using CatholicConnect.Report.Infrastructure.Models.Output.Report;
global using CatholicConnect.Report.Infrastructure.Common;

global using Xunit;

