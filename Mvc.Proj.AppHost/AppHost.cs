using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);
var mailPit = builder.AddMailPit("mailpit");
builder.AddProject<Projects.Mvc_Booker>("mvc-booker")
    .WithReference(mailPit, "smtp");

builder.Build().Run();
