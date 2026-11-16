global using System.Security.Claims;
global using System.Text;

global using FluentValidation;

global using Microsoft.AspNetCore.Authorization;
global using Microsoft.AspNetCore.Mvc;
global using Microsoft.AspNetCore.Mvc.Filters;
global using Microsoft.Extensions.Options;
global using Microsoft.IdentityModel.JsonWebTokens;
global using Microsoft.IdentityModel.Tokens;

global using CatholicConnect.Core;
global using CatholicConnect.Core.Extension;
global using CatholicConnect.Diocese.API;
global using CatholicConnect.Diocese.API.Constants;
global using CatholicConnect.Diocese.API.Security;
global using CatholicConnect.Diocese.API.Validators.Parish;
global using CatholicConnect.Diocese.Application.Constants;
global using CatholicConnect.Diocese.Application.Contracts.Authentication;
global using CatholicConnect.Diocese.Application.Contracts.Diocese;
global using CatholicConnect.Diocese.Application.Contracts.MissionParish;
global using CatholicConnect.Diocese.Application.Contracts.Parish;
global using CatholicConnect.Diocese.Application.Contracts.Vicariate;
global using CatholicConnect.Diocese.Application.Services.Authentication;
global using CatholicConnect.Diocese.Application.Services.Diocese;
global using CatholicConnect.Diocese.Application.Services.MissionParish;
global using CatholicConnect.Diocese.Application.Services.Parish;
global using CatholicConnect.Diocese.Application.Services.Vicariate;
global using CatholicConnect.Diocese.Infrastructure.Constants;
global using CatholicConnect.Diocese.Infrastructure.Interfaces.Authentication;
global using CatholicConnect.Diocese.Infrastructure.Interfaces.Diocese;
global using CatholicConnect.Diocese.Infrastructure.Interfaces.MissionParish;
global using CatholicConnect.Diocese.Infrastructure.Interfaces.Parish;
global using CatholicConnect.Diocese.Infrastructure.Interfaces.Vicariate;
global using CatholicConnect.Diocese.Infrastructure.Models.Input.Authentication;
global using CatholicConnect.Diocese.Infrastructure.Models.Input.Diocese;
global using CatholicConnect.Diocese.Infrastructure.Models.Input.MissionParish;
global using CatholicConnect.Diocese.Infrastructure.Models.Input.Parish;
global using CatholicConnect.Diocese.Infrastructure.Models.Input.Vicariate;
global using CatholicConnect.Diocese.Infrastructure.Models.Output.Authentication;
global using CatholicConnect.Diocese.Infrastructure.Repositories.Authentication;
global using CatholicConnect.Diocese.Infrastructure.Repositories.Diocese;
global using CatholicConnect.DPCommon.Application;
global using CatholicConnect.DPCommon.Application.Contracts.ReligiousPerson;
global using CatholicConnect.DPCommon.Infrastructure.Constants;
global using CatholicConnect.DPCommon.Infrastructure.Models.Input.ReligiousPerson;
global using CatholicConnect.Diocese.Infrastructure.Repositories.MissionParish;
global using CatholicConnect.Diocese.Infrastructure.Repositories.Parish;
global using CatholicConnect.Diocese.Infrastructure.Repositories.Vicariate;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Services;

global using Swashbuckle.AspNetCore.Annotations;
global using Swashbuckle.AspNetCore.SwaggerGen;

global using static CatholicConnect.Unified.Constant;
