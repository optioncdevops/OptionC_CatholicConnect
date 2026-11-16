global using Microsoft.Extensions.Hosting.Internal;
global using Microsoft.Extensions.Logging.Abstractions;
global using Microsoft.Extensions.Options;

global using CatholicConnect.Donor.Application.Constants;
global using CatholicConnect.Donor.Application.Contracts.Authentication;
global using CatholicConnect.Donor.Application.Services.Authentication;
global using CatholicConnect.Donor.Application.Services.PasswordReset;
global using CatholicConnect.Donor.Application.Services.Registration;
global using CatholicConnect.Donor.Infrastructure.Constants;
global using CatholicConnect.Donor.Infrastructure.Interfaces.Authentication;
global using CatholicConnect.Donor.Infrastructure.Interfaces.PasswordReset;
global using CatholicConnect.Donor.Infrastructure.Interfaces.Registration;
global using CatholicConnect.Donor.Infrastructure.Models.Input.Authentication;
global using CatholicConnect.Donor.Infrastructure.Models.Input.Registration;
global using CatholicConnect.Donor.Infrastructure.Models.Output.Authentication;
global using CatholicConnect.Donor.Infrastructure.Models.Output.Registration;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.MailService;
global using CatholicConnect.Unified.Models;
global using CatholicConnect.Unified.PasswordReset;

global using Xunit;
