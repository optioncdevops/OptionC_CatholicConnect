global using System.Net;
global using System.Text;
global using System.Text.Json;
global using System.Text.Json.Nodes;

global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Http.Features;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Logging;
global using Microsoft.Extensions.Logging.Abstractions;

global using Scalar.AspNetCore;

global using Xunit;

global using Yarp.ReverseProxy.Configuration;
global using Yarp.ReverseProxy.Forwarder;
global using Yarp.ReverseProxy.Model;
global using Yarp.ReverseProxy.Transforms;
