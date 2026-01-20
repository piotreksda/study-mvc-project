using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);
var mailPit = builder.AddMailPit("mailpit");

var smtpEndpoint = mailPit.GetEndpoint("smtp");

builder.AddProject<Projects.Mvc_Booker>("mvc-booker")
    .WithReference(mailPit, "smtp")
    .WaitFor(mailPit)
    .WithEnvironment("smtp:Host", smtpEndpoint.Property(EndpointProperty.Host))
    .WithEnvironment("smtp:Port", smtpEndpoint.Property(EndpointProperty.Port));

builder.Build().Run();
