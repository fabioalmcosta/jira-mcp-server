# JIRA MCP Server

A Model Context Protocol (MCP) server that provides comprehensive JIRA integration capabilities with **REST API and Swagger documentation**.

## 🌟 Features

### Dual Mode Operation
- **MCP Protocol** (stdio) - For MCP clients like GitHub Copilot (use `--mcp` flag)
- **REST API** - HTTP endpoints for any client (default mode)
- **Swagger UI** - Interactive API documentation at http://localhost:5006

### JIRA Integrations

#### Issue Management
- **get_issue**: Get detailed information about a specific JIRA issue
- **search_issues**: Search for issues using JQL (JIRA Query Language)
- **get_issues_by_project**: Get all issues for a specific project
- **get_issues_by_assignee**: Get all issues assigned to a specific user
- **get_issues_by_status**: Get all issues with a specific status

#### Comments & Worklogs
- **get_issue_comments**: Get all comments for a specific issue
- **get_issue_worklogs**: Get time tracking worklogs for a specific issue

#### Agile/Scrum Features
- **get_boards**: Get all JIRA boards
- **get_sprints**: Get all sprints for a specific board
- **get_sprint_issues**: Get all issues in a specific sprint

## 🚀 Quick Access

Once running, access:
- **Swagger UI**: http://localhost:5006
- **Health Check**: http://localhost:5006/health
- **OpenAPI Spec**: http://localhost:5006/swagger/v1/swagger.json

## Setup

### Prerequisites
- .NET 8.0 or later
- JIRA account with API access
- JIRA API token
- (Optional) Docker Desktop for containerized deployment

### Creating a JIRA API Token

1. Log in to your JIRA account
2. Go to Account Settings → Security → API tokens
3. Click "Create API token"
4. Give it a name and copy the token

### Configuration

Copy the example configuration files and fill in your credentials:

```bash
# Application settings
cp JiraMcpServer/appsettings.json.example JiraMcpServer/appsettings.json

# MCP client configuration (optional)
cp mcp-config.json.example mcp-config.json
```

Edit the copied files and replace the placeholder values with your actual JIRA credentials.

> **⚠️ Important:** The `appsettings.json` and `mcp-config.json` files are in `.gitignore` and will not be committed. Never commit files containing real credentials.

### Environment Variables

Alternatively, set the following environment variables (they override appsettings.json):

```bash
# Windows (PowerShell)
$env:JIRA_BASE_URL="https://your-domain.atlassian.net"
$env:JIRA_EMAIL="your-email@example.com"
$env:JIRA_API_TOKEN="your-api-token"

# Windows (CMD)
set JIRA_BASE_URL=https://your-domain.atlassian.net
set JIRA_EMAIL=your-email@example.com
set JIRA_API_TOKEN=your-api-token

# Linux/Mac
export JIRA_BASE_URL="https://your-domain.atlassian.net"
export JIRA_EMAIL="your-email@example.com"
export JIRA_API_TOKEN="your-api-token"
```

## Building

### Build the entire solution
```bash
cd jira-mcp
dotnet build jira-mcp.sln
```

### Build individual projects
```bash
# Build main project
cd jira-mcp/JiraMcpServer
dotnet build

# Build test project
cd jira-mcp/JiraMcpServer.Tests
dotnet build
```

## Running Tests

### Run tests from solution
```bash
cd jira-mcp
dotnet test jira-mcp.sln
```

### Run tests from test project
```bash
cd jira-mcp/JiraMcpServer.Tests
dotnet test
```

## Running

### Option 1: Run with .NET
```bash
dotnet run --project JiraMcpServer --urls "http://localhost:5006"
```

### Option 2: Run with Docker

#### Build the image
```bash
docker build -t jiramcpserver -f JiraMcpServer/Dockerfile .
```

#### Run the container
```bash
# Run in foreground
docker run -p 5006:5006 --name jiramcpserver jiramcpserver

# Run detached (background)
docker run -d -p 5006:5006 --name jiramcpserver jiramcpserver
```

#### Container management
```bash
# View logs
docker logs jiramcpserver

# Follow logs in real-time
docker logs -f jiramcpserver

# Stop the container
docker stop jiramcpserver

# Start a stopped container
docker start jiramcpserver

# Remove the container
docker rm jiramcpserver
```

### Option 3: Run with Visual Studio & Docker

1. Open solution in Visual Studio 2022+
2. Select "Docker" from the run profile dropdown
3. Press F5 to run

**Access Swagger UI at http://localhost:5006 📖**

## Project Structure

```
jira-mcp/
├── JiraMcpServer/
│   ├── Models/
│   │   ├── JiraConfig.cs          # Configuration model
│   │   ├── JiraIssue.cs           # Issue and related models
│   │   ├── JiraSprint.cs          # Sprint and board models
│   │   ├── JiraWorklog.cs         # Worklog/time tracking models
│   │   └── JiraSearchResults.cs   # Search result models
│   ├── Properties/
│   │   └── launchSettings.json    # Launch profiles
│   ├── Services/
│   │   └── JiraClient.cs          # JIRA API client
│   ├── Dockerfile                 # Docker configuration
│   ├── Program.cs                 # Server entry point
│   └── JiraMcpServer.csproj       # Project file
├── JiraMcpServer.Tests/           # Unit tests
├── jira-mcp.sln                   # Solution file
└── README.md                      # This file
```

## Usage Examples

### Using with GitHub Copilot (HTTP/SSE Mode)

For HTTP-based MCP with GitHub Copilot, the server exposes SSE endpoints:

**1. Start the server in HTTP mode:**
```bash
dotnet run --project JiraMcpServer --urls "http://localhost:5006"
```

**2. Configure your MCP settings** (VS Code `settings.json` or MCP config):

```json
{
  "mcpServers": {
    "jira": {
      "type": "sse",
      "url": "http://localhost:5006/sse"
    }
  }
}
```

**MCP HTTP Endpoints:**
- **SSE Endpoint**: `GET http://localhost:5006/sse` - Establishes SSE connection
- **Message Endpoint**: `POST http://localhost:5006/message` - Receives MCP commands

### Using with GitHub Copilot (Stdio Mode)

For stdio-based MCP (command execution):

**1. Build the project first:**
```bash
cd jira-mcp
dotnet build JiraMcpServer -c Release
```

**2. Add to your MCP configuration**:

```json
{
  "mcpServers": {
    "jira": {
      "command": "dotnet",
      "args": ["run", "--project", "C:/path/to/jira-mcp/JiraMcpServer", "--", "--mcp"],
      "env": {
        "JIRA_BASE_URL": "https://your-domain.atlassian.net",
        "JIRA_EMAIL": "your-email@example.com",
        "JIRA_API_TOKEN": "your-api-token"
      }
    }
  }
}
```

Or using the compiled executable:
```json
{
  "mcpServers": {
    "jira": {
      "command": "C:/path/to/jira-mcp/JiraMcpServer/bin/Release/net8.0/JiraMcpServer.exe",
      "args": ["--mcp"],
      "env": {
        "JIRA_BASE_URL": "https://your-domain.atlassian.net",
        "JIRA_EMAIL": "your-email@example.com",
        "JIRA_API_TOKEN": "your-api-token"
      }
    }
  }
}
```

**Note:** The `--mcp` flag runs the server in stdio mode (no HTTP server).

### Using with MCP Client

Once the server is running, you can use it with any MCP-compatible client. Here are some example tool calls:

#### Get a specific issue
```json
{
  "tool": "get_issue",
  "arguments": {
    "issueKey": "PROJ-123"
  }
}
```

#### Search for issues
```json
{
  "tool": "search_issues",
  "arguments": {
    "jql": "project = PROJ AND status = 'In Progress'",
    "maxResults": 20
  }
}
```

#### Get issue comments
```json
{
  "tool": "get_issue_comments",
  "arguments": {
    "issueKey": "PROJ-123"
  }
}
```

#### Get worklogs (time spent)
```json
{
  "tool": "get_issue_worklogs",
  "arguments": {
    "issueKey": "PROJ-123"
  }
}
```

#### Get all boards
```json
{
  "tool": "get_boards",
  "arguments": {}
}
```

#### Get sprints for a board
```json
{
  "tool": "get_sprints",
  "arguments": {
    "boardId": 1
  }
}
```

#### Get issues in a sprint
```json
{
  "tool": "get_sprint_issues",
  "arguments": {
    "sprintId": 123
  }
}
```

## JQL Examples

JQL (JIRA Query Language) is used for searching issues. Here are some common examples:

- `project = MYPROJECT` - All issues in a project
- `assignee = currentUser()` - Issues assigned to you
- `status = "In Progress"` - Issues with specific status
- `project = MYPROJECT AND status != Done` - Open issues in a project
- `created >= -7d` - Issues created in the last 7 days
- `priority = High AND assignee = currentUser()` - Your high priority issues
- `sprint in openSprints()` - Issues in open sprints

## API Reference

### JIRA REST API
This server uses:
- JIRA REST API v3 for core functionality
- JIRA Agile REST API v1.0 for sprint/board features

### Supported Fields
The server returns comprehensive issue data including:
- Key, summary, description
- Status, priority, issue type
- Assignee, reporter
- Project information
- Time tracking (original estimate, time spent, remaining)
- Comments
- Created/updated timestamps

## Troubleshooting

### Authentication Errors
- Verify your JIRA_EMAIL and JIRA_API_TOKEN are correct
- Check that your API token hasn't expired
- Ensure your account has appropriate permissions

### Connection Errors
- Verify JIRA_BASE_URL is correct (should be like `https://your-domain.atlassian.net`)
- Check your network connection
- Verify you can access JIRA through a web browser

### Permission Errors
- Some features (like sprints) require JIRA Software access
- Verify your account has permission to access the requested resources

## License

MIT License
