#!/usr/bin/env bash
# CoffeeNChill - one-time VPS setup for Ubuntu 22.04 / 24.04 (x86_64).
# Installs Docker Engine + the Compose plugin, adds a swap file and creates the app folder.
# Safe to run more than once.
#
# Usage on the VPS:  bash vps-setup.sh
set -euo pipefail

if [ "$(uname -m)" != "x86_64" ]; then
  echo "ERROR: this stack publishes linux/amd64 images only. Use an x86_64 VPS (not ARM)." >&2
  exit 1
fi

echo "==> Installing Docker Engine"
if ! command -v docker >/dev/null 2>&1; then
  curl -fsSL https://get.docker.com | sudo sh
else
  echo "Docker already installed: $(docker --version)"
fi

echo "==> Allowing '$USER' to run docker without sudo"
sudo usermod -aG docker "$USER"

echo "==> Checking the Compose plugin"
if ! sudo docker compose version >/dev/null 2>&1; then
  sudo apt-get update -y
  sudo apt-get install -y docker-compose-plugin
fi
sudo docker compose version

echo "==> Ensuring swap (small VMs run out of memory without it)"
if [ "$(swapon --show --noheadings | wc -l)" -eq 0 ]; then
  sudo fallocate -l 2G /swapfile
  sudo chmod 600 /swapfile
  sudo mkswap /swapfile
  sudo swapon /swapfile
  grep -q '^/swapfile' /etc/fstab || echo '/swapfile none swap sw 0 0' | sudo tee -a /etc/fstab >/dev/null
else
  echo "Swap already configured."
fi

echo "==> Creating ~/coffeenchill"
mkdir -p "$HOME/coffeenchill"

cat <<'EOF'

Done. Next steps:
  1. Log out and back in so the docker group applies:   exit    (then SSH in again)
  2. Copy docker-compose.yml into ~/coffeenchill  (see docs/DEPLOYMENT.md)
  3. Create ~/coffeenchill/.env with JWT_KEY, SEED_ADMIN_EMAIL and SEED_ADMIN_PASSWORD
  4. cd ~/coffeenchill && docker compose pull && docker compose up -d
EOF
