# simpledispatch-notificationservice

This service connects to RabbitMQ topics matching `notification.*` and forwards all incoming messages to connected WebSocket clients.

## Features

- Consumes messages from RabbitMQ topic exchange (pattern: `notification.*`)
- Hosts a WebSocket server at `ws://localhost:5000/ws`
- Broadcasts all received messages to all connected WebSocket clients in real time

## Requirements

- .NET 9.0 SDK and ASP.NET Core Runtime (ARM64 for Apple Silicon)
- RabbitMQ server (local or remote)

## Getting Started

1. Clone the repository.
2. Configure RabbitMQ connection in `appsettings.json` if needed.
3. Build and run the service:
   ```sh
   dotnet build
   dotnet run
   ```
4. Connect WebSocket clients to `ws://localhost:5000/ws` to receive notifications.

## Development

- Ignore build and user files with the provided `.gitignore`.
- The service is cross-platform but optimized for macOS ARM64.

## Troubleshooting

- If you see connection errors, ensure RabbitMQ is running and accessible.
- For Apple Silicon, make sure you have the ARM64 .NET and ASP.NET Core runtimes installed.

---

© 2025 simpledispatch
