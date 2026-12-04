global using System.Reflection;

global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.Mvc.Infrastructure;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;

global using CatholicConnect.Core;
global using CatholicConnect.JobPortal.API.Controllers.Authentication;
global using CatholicConnect.JobPortal.API.Controllers.JobPortal;
global using CatholicConnect.JobPortal.API.Security;
global using CatholicConnect.JobPortal.API.Validators.Authentication;
global using CatholicConnect.JobPortal.Application.Constants;
global using CatholicConnect.JobPortal.Application.Contracts.Authentication;
global using CatholicConnect.JobPortal.Infrastructure.Constants;
global using CatholicConnect.JobPortal.Infrastructure.Models.Input.Authentication;
global using CatholicConnect.JobPortal.Infrastructure.Models.Output.Authentication;
global using CatholicConnect.Unified;

global using Xunit;

global using static CatholicConnect.Unified.Constant;
