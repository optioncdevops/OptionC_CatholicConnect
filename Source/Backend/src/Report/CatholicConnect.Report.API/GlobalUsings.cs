global using System.Drawing;
global using System.Security.Claims;
global using System.Text;
global using System.Text.Json;
global using System.Threading.RateLimiting;

global using DevExpress.AspNetCore;
global using DevExpress.AspNetCore.Reporting;
global using DevExpress.AspNetCore.Reporting.WebDocumentViewer;
global using DevExpress.AspNetCore.Reporting.WebDocumentViewer.Native.Services;
global using DevExpress.Data.Filtering;
global using DevExpress.DataAccess.Web;
global using DevExpress.Drawing;
global using DevExpress.Drawing.Printing;
global using DevExpress.Utils;
global using DevExpress.XtraPrinting;
global using DevExpress.XtraReports.UI;
global using DevExpress.XtraReports.Web.ClientControls;
global using DevExpress.XtraReports.Web.Extensions;

global using FluentValidation;

global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.RateLimiting;
global using Microsoft.AspNetCore.WebUtilities;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;

global using CatholicConnect.Report.API.Common;
global using CatholicConnect.Report.API.Common.Middlewares;
global using CatholicConnect.Report.API;
global using CatholicConnect.Report.API.Constants;
global using CatholicConnect.Report.API.Models.ReportPortal;
global using CatholicConnect.Report.API.Reports;
global using CatholicConnect.Report.API.Reports.BaptismCertificate;
global using CatholicConnect.Report.API.Reports.ConfirmationCertificate;
global using CatholicConnect.Report.API.Reports.DioceseList;
global using CatholicConnect.Report.API.Reports.EucharistCertificate;
global using CatholicConnect.Report.API.Reports.Functions;
global using CatholicConnect.Report.API.Reports.MatrimonyCertificate;
global using CatholicConnect.Report.API.Reports.Users;
global using CatholicConnect.Report.API.Security;
global using CatholicConnect.Report.API.Services;
global using CatholicConnect.Report.Application.Constants;
global using CatholicConnect.Report.Application.Contracts.Report;
global using CatholicConnect.Report.Application.Services.Report;
global using CatholicConnect.Report.Infrastructure.Interfaces.Report;
global using CatholicConnect.Report.Infrastructure.Models.Input.Report;
global using CatholicConnect.Report.Infrastructure.Models.Output.Report;
global using CatholicConnect.Report.Infrastructure.Repositories.Report;
global using CatholicConnect.Report.Infrastructure.Common.Data;
global using CatholicConnect.Report.Infrastructure.Common;
global using CatholicConnect.Report.Infrastructure.Common.Models;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Report.Infrastructure.Common.Constant;

global using System.Data;
global using System.Net;
global using System.Collections.ObjectModel;
global using System.Reflection;

global using Microsoft.AspNetCore.Mvc.Filters;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.Data.SqlClient;
global using Microsoft.OpenApi;

global using Scalar.AspNetCore;

global using Serilog;
global using Serilog.Context;
global using Serilog.Events;
global using Serilog.Filters;
global using Serilog.Sinks.MSSqlServer;

global using Swashbuckle.AspNetCore.SwaggerUI;
