# SimpleDispatch Notification Service

A .NET 9 WebSocket server with RabbitMQ integration that provides real-time communication capabilities using both native WebSockets and SignalR.

## Features

- **WebSocket Server**: Native WebSocket support for real-time bidirectional communication
- **RabbitMQ Integration**: Consumes messages from RabbitMQ and forwards them via WebSocket
- **SignalR Hub**: Alternative real-time communication using SignalR
- **REST API**: HTTP endpoints for sending notifications
- **Test Client**: Built-in HTML test client for WebSocket testing
- **Configurable**: RabbitMQ settings configurable via appsettings.json

## Project Structure

```
├── Controllers/
│   └── NotificationsController.cs    # REST API for sending notifications and RabbitMQ
├── Hubs/
│   └── NotificationHub.cs           # SignalR hub for real-time communication
├── Services/
│   ├── WebSocketManager.cs          # WebSocket connection management
│   ├── RabbitMQService.cs           # RabbitMQ consumer service
│   ├── RabbitMQPublisher.cs         # RabbitMQ message publisher
│   ├── RabbitMQConsumerService.cs   # Background service for consuming messages
│   └── RabbitMQSettings.cs          # Configuration model for RabbitMQ
├── wwwroot/
│   └── index.html                   # Test client for WebSocket testing
├── Program.cs                       # Application entry point
├── appsettings.json                 # Configuration including RabbitMQ settings
└── SimpleDispatch.NotificationService.csproj
```

## Getting Started

### Prerequisites

- .NET 9 SDK
- Visual Studio Code or Visual Studio
- RabbitMQ Server (for message queuing functionality)

### Running the Application

1. **Start RabbitMQ Server** (if using Docker):

   ```bash
   docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
   ```

   Or install RabbitMQ locally and start the service.

2. **Restore dependencies**:

   ```bash
   dotnet restore
   ```

3. **Run the application**:

   ```bash
   dotnet run
   ```

4. **Access the application**:
   - WebSocket endpoint: `ws://localhost:5000/ws`
   - SignalR hub: `ws://localhost:5000/notificationHub`
   - Test client: `http://localhost:5000/index.html`
   - API: `http://localhost:5000/api/notifications`
   - RabbitMQ Management UI: `http://localhost:15672` (guest/guest)

## Usage

### WebSocket Connection

Connect to the WebSocket server using JavaScript:

```javascript
const websocket = new WebSocket("ws://localhost:5000/ws");

websocket.onopen = function (event) {
  console.log("Connected to WebSocket server");
};

websocket.onmessage = function (event) {
  console.log("Received:", event.data);
};

// Send a message
websocket.send("Hello Server!");
```

### SignalR Connection

Connect using SignalR JavaScript client:

```javascript
const connection = new signalR.HubConnectionBuilder()
  .withUrl("/notificationHub")
  .build();

connection
  .start()
  .then(function () {
    console.log("Connected to SignalR hub");
  })
  .catch(function (err) {
    console.error(err.toString());
  });
```

### REST API

Send notifications via HTTP POST:

```bash
# Send to all connected WebSocket clients
curl -X POST http://localhost:5000/api/notifications/send \
  -H "Content-Type: application/json" \
  -d '{"message": "Hello all clients!"}'

# Send to specific client (requires connection ID)
curl -X POST http://localhost:5000/api/notifications/send/{connectionId} \
  -H "Content-Type: application/json" \
  -d '{"message": "Hello specific client!"}'
```

## Testing

### WebSocket Testing

1. **Open the test client**: Navigate to `http://localhost:5000/index.html`
2. **Click "Connect"** to establish a WebSocket connection
3. **Send messages** using the input field
4. **Open multiple browser tabs** to test broadcasting to multiple clients

### RabbitMQ Integration Testing

1. **Start RabbitMQ** server (see Running the Application section)
2. **Open the WebSocket test client** and connect
3. **Send messages to RabbitMQ**:
   - Use RabbitMQ Management UI at `http://localhost:15672`
   - Navigate to Queues → `orderQueue` → Publish Message
   - Or use external RabbitMQ clients/publishers
4. **Watch the message appear** in the WebSocket test client with `[RabbitMQ]` prefix
5. **Monitor the queue** via RabbitMQ Management UI

## API Endpoints

### POST /api/notifications/send

Send a notification to all connected WebSocket clients.

**Request Body:**

```json
{
  "message": "Your notification message"
}
```

### POST /api/notifications/send/{connectionId}

Send a notification to a specific WebSocket client.

**Parameters:**

- `connectionId`: The WebSocket connection ID

**Request Body:**

```json
{
  "message": "Your notification message"
}
```

### GET /api/notifications/rabbitmq/test

Get information about testing RabbitMQ integration.

## Configuration

The application uses standard .NET configuration. You can modify settings in `appsettings.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*",
  "RabbitMQ": {
    "HostName": "localhost",
    "Port": 5672,
    "UserName": "guest",
    "Password": "guest",
    "QueueName": "orderQueue",
    "Durable": false,
    "Exclusive": false,
    "AutoDelete": false,
    "AutoAck": true
  }
}
```

### RabbitMQ Configuration Options

- **HostName**: RabbitMQ server hostname
- **Port**: RabbitMQ server port (default: 5672)
- **UserName**: RabbitMQ username
- **Password**: RabbitMQ password
- **QueueName**: Name of the queue to consume from
- **ExchangeName**: Name of the exchange to declare and bind to (optional, empty = direct queue consumption)
- **ExchangeType**: Type of exchange (direct, topic, fanout, headers)
- **RoutingKey**: Routing key for queue binding to exchange
- **Durable**: Whether the queue survives server restarts
- **Exclusive**: Whether the queue is exclusive to this connection
- **AutoDelete**: Whether the queue is deleted when no consumers
- **AutoAck**: Whether messages are automatically acknowledged
- **ExchangeDurable**: Whether the exchange survives server restarts
- **ExchangeAutoDelete**: Whether the exchange is deleted when no queues are bound

## Development

The project includes both WebSocket and SignalR implementations:

- **WebSocketManager**: Handles native WebSocket connections with manual connection tracking
- **NotificationHub**: Provides SignalR functionality with built-in connection management
- **NotificationsController**: REST API for triggering notifications

Choose the approach that best fits your client requirements:

- Use native WebSockets for maximum control and compatibility
- Use SignalR for easier client development and automatic reconnection features
