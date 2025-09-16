
using simpledispatch_notificationservice;
using RabbitMQ.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using System.Net.WebSockets;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton<simpledispatch_notificationservice.WebSocketManager>();

// Bind RabbitMQ config
builder.Services.Configure<RabbitMQSettings>(
	builder.Configuration.GetSection("RabbitMQ"));

builder.Services.AddHostedService<Worker>();



var app = builder.Build();

// WebSocket endpoint
app.UseWebSockets();
app.Map("/ws", async context =>
{
	if (context.WebSockets.IsWebSocketRequest)
	{
	var wsManager = context.RequestServices.GetRequiredService<simpledispatch_notificationservice.WebSocketManager>();
		var socket = await context.WebSockets.AcceptWebSocketAsync();
		var id = Guid.NewGuid().ToString();
		wsManager.AddSocket(id, socket);
		var buffer = new byte[1024 * 4];
		while (socket.State == WebSocketState.Open)
		{
			var result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), CancellationToken.None);
			if (result.MessageType == WebSocketMessageType.Close)
			{
				wsManager.RemoveSocket(id);
				await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Closed by client", CancellationToken.None);
			}
		}
	}
	else
	{
		context.Response.StatusCode = 400;
	}
});

app.Run();
