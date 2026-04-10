var builder = DistributedApplication.CreateBuilder(args);

var masterKey = builder.AddParameter("arctiq-master-key", secret: true);

var api = builder.AddProject<Projects.Arctiq_API>("arctiq-api")
    .WithExternalHttpEndpoints()
    .WithEnvironment("ARCTIQ_MASTER_KEY", masterKey);

builder.AddNpmApp("arctiq-ui", "../Arctiq.UI", "dev")
    .WithReference(api)
    .WithEnvironment("BROWSER", "none")
    .WithHttpEndpoint(env: "VITE_PORT")
    .PublishAsDockerFile();

builder.Build().Run();
