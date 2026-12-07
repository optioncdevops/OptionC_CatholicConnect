global using System.Collections.ObjectModel;
global using System.Data;
global using System.Net;
global using System.Net.Mime;
global using System.Reflection;
global using System.Text;
global using System.Text.Json;

global using FluentValidation;

global using Microsoft.AspNetCore.Authentication.JwtBearer;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.Mvc.Filters;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.AspNetCore.StaticFiles;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;
global using Microsoft.Data.SqlClient;
global using Microsoft.OpenApi;

global using Scalar.AspNetCore;

global using CatholicConnect.Core.Middlewares;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.LegacyDioceseApi;
global using CatholicConnect.Unified.Models;
global using CatholicConnect.Unified.Services;

global using Serilog;
global using Serilog.Context;
global using Serilog.Events;
global using Serilog.Filters;
global using Serilog.Sinks.MSSqlServer;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;
global using Swashbuckle.AspNetCore.SwaggerUI;

global using static CatholicConnect.Unified.Constant;
