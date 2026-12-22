# CoffeeNChill Architecture (Part 3)

## 1. System overview

```mermaid
flowchart LR
    subgraph Clients
        Student["Student / web portal<br/>(public)"]
        Staff["Barista / manager<br/>(JWT Bearer token)"]
        Tools["Swagger UI / Postman"]
    end

    subgraph VPS["Linux VPS - Docker Compose, bridge network 'coffeenchill'"]
        Gateway["<b>gateway</b><br/>ASP.NET Core Web API<br/>JWT, RBAC, DTOs, Swagger<br/>public port 5000"]
        Functions["<b>functions</b><br/>Azure Functions (isolated .NET 8)<br/>HTTP + Queue triggers<br/>127.0.0.1:7071 only"]
        Azurite[("<b>azurite</b><br/>Tables / Blobs / Queues<br/>127.0.0.1 only<br/>volume azurite-data")]
    end

    DockerHub[("Docker Hub<br/>zazzzz/coffeenchill-*:v3.0")]
    GitHub["GitHub Actions<br/>build - test - push - deploy"]

    Student -->|HTTP :5000| Gateway
    Staff -->|HTTP :5000 + Bearer token| Gateway
    Tools -->|HTTP :5000| Gateway
    Gateway -->|typed HttpClient| Functions
    Gateway -->|Azure.Data.Tables: Users table| Azurite
    Functions -->|MenuItems, Orders, OrderLookup, staff-docs, queue| Azurite
    GitHub -->|push images| DockerHub
    GitHub -->|SSH: compose pull + up -d| VPS
    DockerHub -->|docker compose pull| VPS
```

The gateway is the **only** service reachable from the internet. Functions and Azurite are published on `127.0.0.1`, so the anonymous Function endpoints cannot be used to bypass authentication.

## 2. Login, JWT and a protected request

```mermaid
sequenceDiagram
    autonumber
    actor Staff as Barista
    participant G as Gateway
    participant U as Users table
    participant F as Functions
    participant S as Azurite storage

    Staff->>G: POST /api/auth/login {email, password}
    G->>U: find user by email (RowKey)
    U-->>G: user + BCrypt PasswordHash
    G->>G: BCrypt verify, issue signed JWT (Name, Email, Role, exp)
    G-->>Staff: 200 {accessToken, expiresAtUtc, role}

    Staff->>G: PUT /api/menu/Hot Drinks/COF-001<br/>Authorization: Bearer token
    G->>G: validate signature, issuer, audience, lifetime
    alt role is Admin or Staff
        G->>G: bind + validate DTO, map to Functions model
        G->>F: PUT /api/menu/items/Hot Drinks/COF-001
        F->>S: update MenuItems row
        S-->>F: ok
        F-->>G: 200 entity
        G-->>Staff: 200 MenuItemResponse (DTO)
    else Customer role
        G-->>Staff: 403 ProblemDetails
    else missing, expired or forged token
        G-->>Staff: 401 ProblemDetails
    end
```

## 3. Order flow (public ordering, staff status updates)

```mermaid
flowchart LR
    Student["Student<br/>POST /api/orders/queue<br/>(no login)"] --> Gateway
    Gateway["Gateway<br/>validates DTO"] --> QueueFn["Function QueueOrder<br/>validates, Base64 JSON"]
    QueueFn --> Queue[("order-processing-queue")]
    Queue --> Worker["Function ProcessOrderQueue<br/>queue trigger"]
    Worker --> Orders[("Orders + OrderLookup tables<br/>Received, Preparing, Ready, Collected")]
    Queue -. "5 failures" .-> Poison[("order-processing-queue-poison")]
    Track["Student<br/>GET /api/orders/status/id<br/>or /tracking page"] --> Gateway
    Gateway --> Orders
    StaffUpd["Staff<br/>PUT /api/orders/status/id<br/>(JWT Admin/Staff)"] --> Gateway
```

## 4. CI/CD

```mermaid
flowchart LR
    Push["run by hand"] --> Build["build + dotnet test"]
    Build --> Images["build images<br/>push v3.0 and v3.0.run to Docker Hub"]
    Images --> Deploy["SSH to VPS<br/>docker compose pull and up -d"]
    Deploy --> Smoke["curl /health"]
```

## 5. Design decisions

| Decision | Why |
|---|---|
| **Gateway in front of Functions** | One public entry point where authentication, authorization, validation and error handling live; Functions stay simple and anonymous inside a private network. |
| **Loopback-only ports for Functions and Azurite** | Prevents bypassing JWT; the Docker network still lets the gateway reach them by service name. |
| **DTOs + mapping layer** | API contracts are independent of storage: `PartitionKey/RowKey` are exposed as `Category/Sku`; DataAnnotations validate input and `[ApiController]` returns 400 automatically. |
| **Typed `HttpClient` (`FunctionsClient`)** | One place that knows Function routes, streams uploads/downloads and translates failures into `DownstreamException`. |
| **Global exception middleware + ProblemDetails** | Every error has the same RFC 7807 shape with a `traceId`; downstream 4xx pass through, 5xx become 502, outages become 503, and no stack traces leak. |
| **Users in Azure Table (PartitionKey = Role, RowKey = email)** | Matches the brief; role queries are partition scans and the email is the unique key. Email is lower-cased so it is unique across roles. |
| **BCrypt (work factor 12)** | Salted, deliberately slow hashing; a dummy verification on unknown emails keeps login timing uniform. |
| **JWT HS256 with Name, Email, Role claims** | Stateless auth; issuer, audience, lifetime and signature are all validated; 30 s clock skew; 60 min expiry. |
| **Secure by default RBAC** | Controllers carry `[Authorize]`; public actions opt out with `[AllowAnonymous]`; staff actions use `[Authorize(Roles = "Admin,Staff")]`. |
| **Only an Admin can create Staff/Admin accounts** | Public registration can only create Customers, so nobody can promote themselves. |
| **Rate limiting on `/api/auth`** | 30 requests per minute per IP slows password guessing. |
| **Secrets in `.env`, never in Git** | `JWT_KEY` and the admin password are injected as environment variables by Compose; `.env.example` holds local-only defaults. |
| **Compose pulls Docker Hub images (no `build:`)** | The same images run locally and on the VPS and are what the pipeline publishes. |
