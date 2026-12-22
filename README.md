![CoffeeNChill order tracking on desktop and mobile](.github/assets/banner.jpg)

# CoffeeNChill

A campus canteen system built as cloud microservices. Students browse the menu, place an order and follow it live. Staff manage the menu, orders and documents behind a login.

Built by a team of four in our second year at university. **My part was getting it running in the real world:** the Dockerfiles, Compose setup, health checks, Docker Hub images, Linux server and CI/CD pipeline.

![An order moving from received to collected](.github/assets/demo.webp)

## What it does

- **Orders run on a queue.** Placing one returns straight away, and a background function moves it from received to collected.
- **One way in.** A gateway is the only public door. The services behind it can't be reached directly.
- **Four access levels:** public, customer, staff and admin, using signed tokens and hashed passwords.
- **Safe by default:** rate-limited login, validated file uploads and clear error messages.

## How it fits together

```mermaid
flowchart LR
    U[Browser or app] -->|JWT| G[Gateway<br/>ASP.NET Core]
    subgraph Docker Compose
        G --> F[Azure Functions<br/>menu, orders, documents]
        G --> S[(Azurite<br/>tables, blobs, queues)]
        F --> S
    end
```

## Built with

C#, ASP.NET Core and Azure Functions on .NET 8, Azure Storage, Docker and GitHub Actions.

It has 69 automated tests, including the full table of who can call what. AI coding assistants helped scaffold parts of the code and docs, and the team reviewed and tested all of it.

## Run it

You need Docker Desktop.

```bash
cp .env.example .env
docker compose up -d
```

Then open:

- [localhost:5000/swagger](http://localhost:5000/swagger) to try the API. The local admin login is in `.env.example`.
- [localhost:5000/tracking](http://localhost:5000/tracking) to follow an order.

Change every value in `.env` before putting this on a server.

## Go deeper

[Architecture](docs/architecture.md) · [Deployment guide](docs/DEPLOYMENT.md)
