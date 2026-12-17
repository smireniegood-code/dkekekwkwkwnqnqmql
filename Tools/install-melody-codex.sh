#!/usr/bin/env bash
set -Eeuo pipefail
umask 077
[[ $EUID != 0 ]] || { echo 'Run as your normal Codex user, not root.'; exit 1; }
export CODEX_HOME="${CODEX_HOME:-$HOME/.codex}"
export PATH="$HOME/.local/bin:$PATH"
for c in git curl python3 codex; do command -v "$c" >/dev/null || { echo "Missing: $c"; exit 1; }; done
python3 -c 'import sys; assert sys.version_info >= (3,10)'
base="$HOME/.local/share/melody-codex"
mkdir -p "$base" "$HOME/.local/bin"
backup=$(mktemp -d "$base/backup-XXXXXXXX")
for p in "$CODEX_HOME" "$HOME/.agents" "$HOME/.config/rtk" "$HOME/.serena"; do
  if [[ -e "$p" ]]; then cp -a "$p" "$backup/$(basename "$p")"; fi
done
printf '%s\n' "$CODEX_HOME" > "$backup/codex-home.txt"
echo "Private backup: $backup"
trap 'echo "Installation stopped. Backup: $backup" >&2' ERR
clone() { local url=$1 dest=$2; if [[ -e "$dest" ]]; then [[ -d "$dest/.git" ]] && [[ $(git -C "$dest" remote get-url origin) == "$url" ]] || return 1; else git clone --depth 1 "$url" "$dest"; fi; git -C "$dest" rev-parse HEAD; }
clone https://github.com/Yice-AI/codex-token-discipline.git "$base/discipline"
clone https://github.com/Baeta78/token-economy.git "$base/token-economy"
if [[ ! -d "$base/unity-efficient" ]]; then git clone --depth 1 --branch v0.2.0 https://github.com/Vangardo/unity-mcp-efficient.git "$base/unity-efficient"; fi
# Use the upstream installer for RTK, Serena, discipline and its bundled Caveman skill.
# Review the downloaded installer before approving execution.
printf 'Review: %s\n' "$base/discipline/scripts/install.sh"
read -r -p 'Run the upstream discipline installer (including dependencies)? [y/N] ' answer
[[ $answer == y || $answer == Y ]] || exit 0
bash "$base/discipline/scripts/install.sh"
export PATH="$HOME/.local/bin:$HOME/.cargo/bin:$PATH"
command -v rtk >/dev/null && rtk --version
command -v uvx >/dev/null || { echo 'uvx missing; install uv from https://docs.astral.sh/uv/getting-started/installation/ then rerun.'; exit 1; }
# Do not replace existing MCP entries or expose a second Unity tool surface silently.
if ! codex mcp get unity-efficient >/dev/null 2>&1; then
  codex mcp add unity-efficient --env UNITY_MCP_BACKEND_URL=http://127.0.0.1:8080/mcp -- "$(command -v uvx)" --from git+https://github.com/Vangardo/unity-mcp-efficient.git@v0.2.0 unity-mcp-efficient
fi
mkdir -p "$HOME/.agents/skills"
if [[ ! -e "$HOME/.agents/skills/unity-mcp-efficient" ]]; then cp -a "$base/unity-efficient/skills/unity-mcp-efficient" "$HOME/.agents/skills/"; fi
# Dashboard is not started automatically; no AI analysis is invoked.
cat > "$HOME/.local/bin/melody-token-dashboard" <<'DASH'
#!/usr/bin/env bash
set -e
cd "$HOME/.local/share/melody-codex/token-economy"
exec python3 server.py --no-browser
DASH
chmod 700 "$HOME/.local/bin/melody-token-dashboard"
python3 -m py_compile "$base/token-economy/server.py"
codex mcp list
codex mcp get serena || echo 'WARNING: Serena not registered'
command -v codex-token-report || echo 'WARNING: token report missing'
echo 'Unity requires an existing local MCP for Unity HTTP backend. Disable any duplicate direct Unity MCP manually.'
echo "Backup: $backup. Restart Codex; verify /mcp and skills."
