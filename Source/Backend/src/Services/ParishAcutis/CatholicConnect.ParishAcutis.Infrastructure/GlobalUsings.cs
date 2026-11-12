global using System.Data;

global using Dapper;

global using Microsoft.AspNetCore.Http;

global using CatholicConnect.ParishAcutis.Infrastructure.Constants;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Authentication;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Diocese;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.LiturgyReading;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Lookup;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.ParishAcutis;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.Parish;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.SupportData;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.User;
global using CatholicConnect.ParishAcutis.Infrastructure.Interfaces.UserRight;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Authentication;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Diocese;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Input.LiturgyReading;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Input.Parish;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Input.SupportData;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Input.User;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Input.UserRight;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Authentication;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Diocese;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Output.LiturgyReading;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Lookup;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Output.Parish;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Output.SupportData;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Output.User;
global using CatholicConnect.ParishAcutis.Infrastructure.Models.Output.UserRight;
global using CatholicConnect.Persistence.Handlers;
global using CatholicConnect.Unified;
global using CatholicConnect.Unified.Enums;
global using CatholicConnect.Unified.Models;
