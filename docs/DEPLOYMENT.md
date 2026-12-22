# Deploying CoffeeNChill to a Linux VPS

Goal: the whole stack (gateway + Functions + Azurite) running on a public Linux server, pulled from Docker Hub with `docker compose up -d`. Live URL: `http://<VPS_IP>:5000/swagger`.

> **Requirements:** Ubuntu 22.04/24.04 **x86_64 (x64)**, 1 vCPU / 2 GB RAM or more. The images are `linux/amd64`, so **ARM servers (Raspberry Pi, Graviton, Ampere) are not supported**. Only ports **22** (SSH) and **5000** (gateway) need to be open. Azurite and Functions are bound to `127.0.0.1` on purpose.

`docker compose` (v2 plugin) is the modern spelling of the brief's `docker-compose`.

---

## 1. Create the server

### Option A: Azure for Students (recommended)
1. Portal → **Create a resource → Virtual machine**.
2. Image **Ubuntu Server 24.04 LTS - x64 Gen2**. Size **Standard_B1ms** (2 GB) or **B2s** (4 GB).
3. Authentication **SSH public key**, username `azureuser`. Let Azure generate the key pair and **download the `.pem` file** (keep it safe).
4. Inbound ports: **SSH (22)**. Create the VM.
5. VM → **Networking → Add inbound port rule**: destination port **5000**, protocol TCP, action Allow, priority 310, name `gateway-5000`.
6. Copy the VM's **public IP address**: portal → your VM → **Overview** → **Public IP address** (a number like `20.54.101.7`). This is your `<VPS_IP>`. The IP changes if the VM is deallocated unless you set it to **Static** (VM → Networking → Public IP → Configuration → Assignment: Static).

### Option B: DigitalOcean / Linode / AWS
Create an Ubuntu 24.04 **x64** server (Droplet / Linode / `t3.micro` EC2), add your SSH key, and allow inbound TCP **22** and **5000** (Cloud Firewall / Security Group).

---

## 2. Connect and install Docker

On your PC (PowerShell, from the repo root):

```powershell
icacls "$HOME\Downloads\coffeenchill_key.pem" /inheritance:r /grant:r "$($env:USERNAME):R"   # one-time: lock down key permissions
scp -i "$HOME\Downloads\coffeenchill_key.pem" deploy/vps-setup.sh docker-compose.yml azureuser@<VPS_IP>:~/
ssh -i "$HOME\Downloads\coffeenchill_key.pem" azureuser@<VPS_IP>
```

On the VPS:

```bash
bash vps-setup.sh        # installs Docker + Compose plugin, adds swap, creates ~/coffeenchill
exit                     # log out so the docker group applies, then SSH in again
```

---

## 3. Configure secrets and start the stack

On the VPS (after logging in again):

```bash
mv ~/docker-compose.yml ~/coffeenchill/
cd ~/coffeenchill
```

**Shortcut (team zip only):** the project folder in the team zip contains a ready-made `.env.vps` with a production JWT key and admin password. It is git-ignored and never committed. From your PC (project root), copy it straight to the server as `.env`:

```powershell
scp -i "$HOME\Downloads\coffeenchill_key.pem" .env.vps azureuser@<VPS_IP>:~/coffeenchill/.env
```

**Or** create the file by hand on the VPS instead:

```bash
cat > .env <<EOF
JWT_KEY=$(openssl rand -base64 48)
SEED_ADMIN_EMAIL=admin@coffeenchill.ac.za
SEED_ADMIN_PASSWORD=CHANGE_ME
GATEWAY_PORT=5000
EOF
nano .env        # replace CHANGE_ME with a strong password (min 8 chars, letters + digits), Ctrl+O, Enter, Ctrl+X
```

Either way, then start the stack (on the VPS, in `~/coffeenchill`):

```bash
chmod 600 .env
docker compose pull
docker compose up -d
docker compose ps        # azurite (healthy), functions, gateway = Up
```

> The seeded Admin password is applied **only the first time** (when the Users table has no such user). Changing `SEED_ADMIN_PASSWORD` later does not change an existing account. To reset: `docker compose down -v` (this **wipes all data**) and start again.

---

## 4. Verify

From any device (a phone on mobile data is the real test):

| Check | URL | Expect |
|---|---|---|
| Swagger UI | `http://<VPS_IP>:5000/swagger` | Swagger page |
| Health | `http://<VPS_IP>:5000/health` | `{"status":"Healthy", ...}` |
| Tracking page | `http://<VPS_IP>:5000/tracking` | Order tracker |

On the VPS: `docker compose logs --tail 30 gateway` should include `Seeded admin account`.

Then in Postman import `docs/CoffeeNChill-Part3.postman_collection.json` and `docs/CoffeeNChill-Local.postman_environment.json`, set `baseUrl` to `http://<VPS_IP>:5000` and the **current value** of `adminPassword`, and run the whole collection. Everything should pass.

---

## 5. Day-to-day

| Task | Command (in `~/coffeenchill`) |
|---|---|
| Logs | `docker compose logs -f gateway` (or `functions`, `azurite`) |
| Update to newest images | `docker compose pull && docker compose up -d` (the pipeline does this automatically) |
| Restart | `docker compose restart` |
| Stop (keeps data) | `docker compose down` |
| Disk cleanup | `docker image prune -f` |

### Look inside the Users table (for the video)
Azurite is not public, so tunnel to it from your PC:

```powershell
ssh -i "$HOME\Downloads\coffeenchill_key.pem" -L 10000:127.0.0.1:10000 -L 10001:127.0.0.1:10001 -L 10002:127.0.0.1:10002 azureuser@<VPS_IP>
```

Stop any local Azurite/Part 3 containers first (they use the same ports), then open **Azure Storage Explorer → Emulator & Attached → Storage Accounts → (Emulator - Default Ports) → Tables → Users**. The `PasswordHash` column shows `$2a$12$...` BCrypt hashes, never plain passwords.

---

## 6. CI/CD (GitHub Actions)

`.github/workflows/deploy.yml` builds and tests every push to `main`. Started by hand from the Actions tab, it also does the rest: push `v3.0` + `v3.0.<run>` images to Docker Hub → SSH into the VPS → `docker compose pull && docker compose up -d`.

Repository secrets (Settings → Secrets and variables → Actions):

| Secret | Value |
|---|---|
| `DOCKERHUB_USERNAME` | `zazzzz` |
| `DOCKERHUB_TOKEN` | Docker Hub → Account settings → Personal access tokens (Read & Write) |
| `VPS_HOST` | VPS public IP |
| `VPS_USER` | `azureuser` |
| `VPS_SSH_KEY` | a **dedicated deploy key** (full private key text) |

Create the deploy key on the VPS:

```bash
ssh-keygen -t ed25519 -f ~/.ssh/gh_deploy -N "" -C github-actions
cat ~/.ssh/gh_deploy.pub >> ~/.ssh/authorized_keys
cat ~/.ssh/gh_deploy          # paste ALL of this (BEGIN...END lines) into the VPS_SSH_KEY secret
```

### Publishing the images by hand (without the pipeline)

The pipeline does this when you start it from the Actions tab. To publish manually from the project root (needs `docker login` first):

```powershell
docker build -t zazzzz/coffeenchill-functions:v3.0 src/CoffeeNChill.Functions
docker build -t zazzzz/coffeenchill-gateway:v3.0 src/CoffeeNChill.Gateway
docker pull mcr.microsoft.com/azure-storage/azurite:3.35.0
docker tag mcr.microsoft.com/azure-storage/azurite:3.35.0 zazzzz/coffeenchill-azurite:v3.0
docker push zazzzz/coffeenchill-functions:v3.0
docker push zazzzz/coffeenchill-gateway:v3.0
docker push zazzzz/coffeenchill-azurite:v3.0
```

Push **all three**. The server pulls every image in `docker-compose.yml`, so a missing `coffeenchill-azurite:v3.0` makes `docker compose pull` fail on the VPS even though it works on a PC that has the image cached.

---

## 7. Shutting it down

To stop paying and close public access, stop and **deallocate** the VM in the Azure portal, or run `docker compose down` and remove the port 5000 rule.

## Security notes
- The demo runs over plain **HTTP**, so tokens travel unencrypted. That is acceptable for coursework but not for production (add a domain + TLS reverse proxy such as Caddy).
- `.env` holds the JWT signing key and admin password: never commit it. Use different values from `.env.example`.
- Functions has anonymous endpoints; it is reachable only from inside the Docker network and `127.0.0.1`, so every public request is forced through the gateway's JWT checks.

## Troubleshooting
| Symptom | Fix |
|---|---|
| Browser can't reach `:5000` | Check the inbound rule for TCP 5000 (cloud portal), then `docker compose ps` |
| `required variable JWT_KEY is missing` | `.env` missing or not in `~/coffeenchill` |
| `permission denied ... docker.sock` | You haven't logged out and in since setup, or run `sudo docker ...` |
| `exec format error` | The server is ARM: recreate it as x64 |
| Admin login fails after changing the password in `.env` | See the note in section 3 |
| Gateway restarts repeatedly | `docker compose logs gateway`: usually a bad `JWT_KEY` (< 32 chars) |
