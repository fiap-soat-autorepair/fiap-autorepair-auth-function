using Fiap.AutoRepair.Auth.Application.IoC;
using Fiap.AutoRepair.Auth.Function.IoC;
using Fiap.AutoRepair.Auth.Infrastructure.IoC;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddFunction()
    .AddObservability(builder.Configuration);

await builder.Build().RunAsync();
