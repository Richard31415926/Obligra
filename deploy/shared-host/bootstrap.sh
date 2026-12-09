#!/usr/bin/env bash
set -Eeuo pipefail
export DEBIAN_FRONTEND=noninteractive

apt-get update
apt-get install -y --no-install-recommends ca-certificates curl fail2ban openssl unattended-upgrades

install -m 0755 -d /etc/apt/keyrings
curl -fsSL https://download.docker.com/linux/ubuntu/gpg -o /etc/apt/keyrings/docker.asc
chmod a+r /etc/apt/keyrings/docker.asc
# shellcheck source=/dev/null
. /etc/os-release
echo "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.asc] https://download.docker.com/linux/ubuntu ${VERSION_CODENAME} stable" > /etc/apt/sources.list.d/docker.list
apt-get update
apt-get install -y --no-install-recommends docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin

cat > /etc/docker/daemon.json <<'JSON'
{
  "live-restore": true,
  "log-driver": "json-file",
  "log-opts": {
    "max-size": "10m",
    "max-file": "3"
  }
}
JSON
systemctl enable --now docker
systemctl restart docker

# Provide a small swap buffer for a shared host under transient memory pressure.
if ! swapon --show=NAME --noheadings | grep -qx /swapfile; then
  fallocate -l 2G /swapfile
  chmod 600 /swapfile
  mkswap /swapfile
  swapon /swapfile
  echo '/swapfile none swap sw 0 0' >> /etc/fstab
fi
cat > /etc/sysctl.d/99-portfolio.conf <<'EOF'
vm.swappiness=10
vm.vfs_cache_pressure=50
EOF
sysctl --system >/dev/null

cat > /etc/ssh/sshd_config.d/99-portfolio-hardening.conf <<'EOF'
PasswordAuthentication no
KbdInteractiveAuthentication no
PermitRootLogin no
MaxAuthTries 3
EOF
sshd -t
systemctl reload ssh
systemctl enable --now fail2ban
systemctl enable --now unattended-upgrades

usermod -aG docker ubuntu
install -d -m 0750 -o ubuntu -g docker \
  /opt/portfolio/apps \
  /opt/portfolio/backups \
  /opt/portfolio/bin \
  /opt/portfolio/routes \
  /opt/portfolio/secrets

# __PORTFOLIO_ASSETS__

chown root:docker /opt/portfolio/platform.compose.yml /opt/portfolio/Caddyfile /opt/portfolio/bin/*
chmod 0640 /opt/portfolio/platform.compose.yml /opt/portfolio/Caddyfile
chmod 0750 /opt/portfolio/bin/*

# Preserve the shared database and Redis credentials across bootstrap retries.
if [[ ! -s /opt/portfolio/secrets/platform.env ]]; then
  umask 077
  cat > /opt/portfolio/secrets/platform.env <<EOF
POSTGRES_ADMIN_USER=portfolio_admin
POSTGRES_ADMIN_PASSWORD=$(openssl rand -hex 24)
REDIS_PASSWORD=$(openssl rand -hex 24)
EOF
fi
chown root:docker /opt/portfolio/secrets/platform.env
chmod 0640 /opt/portfolio/secrets/platform.env

cat > /etc/cron.d/portfolio-postgres-backup <<'EOF'
17 3 * * * root /opt/portfolio/bin/backup-postgres >> /var/log/portfolio-backup.log 2>&1
EOF
chmod 0644 /etc/cron.d/portfolio-postgres-backup

cd /opt/portfolio
docker compose --env-file secrets/platform.env -f platform.compose.yml up -d --wait --wait-timeout 180
touch /var/lib/portfolio-bootstrap-complete
