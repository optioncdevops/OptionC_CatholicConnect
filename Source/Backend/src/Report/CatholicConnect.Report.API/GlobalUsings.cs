global using System.Collections.Frozen;
global using System.Drawing;
global using System.Globalization;
global using System.Security.Cryptography;
global using System.Text;
global using System.Text.Json;

global using DevExpress.AspNetCore;
global using DevExpress.AspNetCore.Reporting;
global using DevExpress.AspNetCore.Reporting.ReportDesigner;
global using DevExpress.AspNetCore.Reporting.ReportDesigner.Native.Services;
global using DevExpress.AspNetCore.Reporting.WebDocumentViewer;
global using DevExpress.AspNetCore.Reporting.WebDocumentViewer.Native.Services;
global using DevExpress.Data.Filtering;
global using DevExpress.DataAccess.ObjectBinding;
global using DevExpress.DataAccess.Web;
global using DevExpress.Drawing;
global using DevExpress.Drawing.Printing;
global using DevExpress.Security.Resources;
global using DevExpress.Utils;
global using DevExpress.XtraReports.Security;
global using DevExpress.XtraReports.UI;
global using DevExpress.XtraReports.Web.ClientControls;
global using DevExpress.XtraReports.Web.Extensions;
global using DevExpress.XtraReports.Web.ReportDesigner.Services;

global using FluentValidation;

global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.WebUtilities;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.Tokens;

global using CatholicConnect.Report.API.Common;
global using CatholicConnect.Report.API.Common.Middlewares;
global using CatholicConnect.Report.API;
global using CatholicConnect.Report.API.Constants;
global using CatholicConnect.Report.API.Reports;
global using CatholicConnect.Report.API.Reports.Functions;
global using CatholicConnect.Report.API.Reports.SacramentCertificates.Baptism;
global using CatholicConnect.Report.API.Reports.SacramentCertificates.Confirmation;
global using CatholicConnect.Report.API.Reports.SacramentCertificates.HolyCommunion;
global using CatholicConnect.Report.API.Reports.SacramentCertificates.Matrimony;
global using CatholicConnect.Report.API.Services;
global using CatholicConnect.Report.API.Validators.Report;
global using CatholicConnect.Report.Application.Constants;
global using CatholicConnect.Report.Application.Contracts.Report;
global using CatholicConnect.Report.Application.Services.Report;
global using CatholicConnect.Report.Infrastructure.Constants;
global using CatholicConnect.Report.Infrastructure.Interfaces.Report;
global using CatholicConnect.Report.Infrastructure.Models.Input.Report;
global using CatholicConnect.Report.Infrastructure.Models.Output.Report;
global using CatholicConnect.Report.Infrastructure.Repositories.Report;
global using CatholicConnect.Report.Infrastructure.Common.Data;
global using CatholicConnect.Report.Infrastructure.Common;
global using CatholicConnect.Report.Infrastructure.Common.Models;
global using CatholicConnect.Report.Infrastructure.Common.Enums;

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
