using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Northgate.Api.Agents;
using Northgate.Api.Errors;
using Northgate.Api.Policies;
using Northgate.Api.Quotes;
using Northgate.Domain.Reviews;
using Northgate.Domain.Time;
using Northgate.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddNorthgatePersistence(builder.Configuration);

builder.Services.Configure<ReviewRuleSettings>(builder.Configuration.GetSection(ReviewRuleSettings.Section));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<BusinessCalendar>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<AgentContext>();
builder.Services.AddScoped<QuoteService>();
builder.Services.AddScoped<PolicyService>();

builder.Services
    .AddControllers(o => o.AllowEmptyInputInBodyModelBinding = true)
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = InvalidModelState.ToProblem);

builder.Services.AddProblemDetails(o => o.CustomizeProblemDetails = ctx => Problems.Complete(ctx.ProblemDetails, ctx.HttpContext));
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

await app.Services.EnsureNorthgateSchemaAsync();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();

public partial class Program;
