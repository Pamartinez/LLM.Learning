using LLM.Example.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddWebApi()
    .AddStudio()
    .AddAgent()
    .AddKnowledge()
    .AddAi(builder.Configuration);

var app = builder.Build();

app.UseWebApi();

app.Run();
