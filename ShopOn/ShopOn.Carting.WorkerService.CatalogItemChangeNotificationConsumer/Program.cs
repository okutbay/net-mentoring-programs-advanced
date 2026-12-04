using ShopOn.Carting.WorkerService.CatalogItemChangeNotificationConsumer;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddHostedService<NotificationConsumerWorker>();

var host = builder.Build();
host.Run();
