#!/usr/bin/env bash
# =============================================================================
# start_dev.sh — Document Control System development startup script
# Starts backend (.NET API) and frontend (Next.js) concurrently.
# Requires Docker container "my-postgres" to be running on port 5432.
# Usage: ./start_dev.sh
# =============================================================================

set -euo pipefail

# ── Colour helpers ────────────────────────────────────────────────────────────
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
CYAN='\033[0;36m'
MAGENTA='\033[0;35m'
BOLD='\033[1m'
RESET='\033[0m'

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BACKEND_DIR="$SCRIPT_DIR/backend"
FRONTEND_DIR="$SCRIPT_DIR/frontend"
API_PROJECT="$BACKEND_DIR/src/DCS.Api"

LOG_DIR="$SCRIPT_DIR/.dev-logs"
mkdir -p "$LOG_DIR"

BACKEND_LOG="$LOG_DIR/backend.log"
FRONTEND_LOG="$LOG_DIR/frontend.log"

# PIDs tracked for cleanup
BACKEND_PID=
FRONTEND_PID=

# ── Cleanup on exit ───────────────────────────────────────────────────────────
cleanup() {
  echo ""
  echo -e "${YELLOW}${BOLD}⏹  Shutting down dev servers...${RESET}"
  [[ -n "$BACKEND_PID" ]]  && kill "$BACKEND_PID"  2>/dev/null && echo -e "  ${MAGENTA}Backend  stopped (PID $BACKEND_PID)${RESET}"
  [[ -n "$FRONTEND_PID" ]] && kill "$FRONTEND_PID" 2>/dev/null && echo -e "  ${CYAN}Frontend stopped (PID $FRONTEND_PID)${RESET}"
  echo -e "${GREEN}✓ All services stopped.${RESET}"
}
trap cleanup EXIT INT TERM

# ── Banner ────────────────────────────────────────────────────────────────────
echo ""
echo -e "${BOLD}╔══════════════════════════════════════════════════╗${RESET}"
echo -e "${BOLD}║   Document Control System — Dev Startup          ║${RESET}"
echo -e "${BOLD}╚══════════════════════════════════════════════════╝${RESET}"
echo ""

# ── Pre-flight checks ─────────────────────────────────────────────────────────
echo -e "${BOLD}[1/4] Pre-flight checks...${RESET}"

if ! command -v dotnet &>/dev/null; then
  echo -e "  ${RED}✗ dotnet CLI not found. Install .NET SDK and try again.${RESET}"
  exit 1
fi
echo -e "  ${GREEN}✓ dotnet $(dotnet --version)${RESET}"

if ! command -v node &>/dev/null; then
  echo -e "  ${RED}✗ node not found. Install Node 20+ and try again.${RESET}"
  exit 1
fi
echo -e "  ${GREEN}✓ node $(node --version)${RESET}"

if ! command -v npm &>/dev/null; then
  echo -e "  ${RED}✗ npm not found.${RESET}"
  exit 1
fi
echo -e "  ${GREEN}✓ npm $(npm --version)${RESET}"

# Check Docker postgres container
if ! command -v docker &>/dev/null; then
  echo -e "  ${RED}✗ docker not found — required for PostgreSQL.${RESET}"
  exit 1
fi

POSTGRES_CONTAINER="my-postgres"
if ! docker ps --format '{{.Names}}' | grep -q "^${POSTGRES_CONTAINER}$"; then
  echo -e "  ${RED}✗ Docker container '${POSTGRES_CONTAINER}' is not running.${RESET}"
  echo -e "    Start it with: ${BOLD}docker start ${POSTGRES_CONTAINER}${RESET}"
  exit 1
fi
echo -e "  ${GREEN}✓ PostgreSQL container '${POSTGRES_CONTAINER}' is running${RESET}"

# Warn if .env files are missing
if [[ ! -f "$FRONTEND_DIR/.env.local" ]]; then
  echo -e "  ${YELLOW}⚠  frontend/.env.local not found — API URL will default to http://localhost:5172${RESET}"
fi

echo ""

# ── Frontend dependencies ─────────────────────────────────────────────────────
echo -e "${BOLD}[2/4] Installing frontend dependencies...${RESET}"
if [[ ! -d "$FRONTEND_DIR/node_modules" ]]; then
  echo -e "  ${CYAN}Running npm install...${RESET}"
  (cd "$FRONTEND_DIR" && npm install --silent)
  echo -e "  ${GREEN}✓ Dependencies installed${RESET}"
else
  echo -e "  ${GREEN}✓ node_modules exists — skipping install${RESET}"
fi
echo ""

# ── Free ports ───────────────────────────────────────────────────────────────
free_port() {
  local port=$1
  local pid
  pid=$(lsof -ti tcp:"$port" 2>/dev/null || true)
  if [[ -n "$pid" ]]; then
    echo -e "  ${YELLOW}⚠  Port $port in use by PID $pid — killing...${RESET}"
    kill -9 $pid 2>/dev/null || true
    sleep 0.5
    echo -e "  ${GREEN}✓ Port $port is now free${RESET}"
  fi
}

echo -e "${BOLD}[3/4] Freeing ports...${RESET}"
free_port 5100
free_port 3000
echo ""

# ── Launch services ───────────────────────────────────────────────────────────
echo -e "${BOLD}[4/4] Starting services...${RESET}"
echo ""

# Backend
echo -e "  ${MAGENTA}▶ Starting Backend...  (http://127.0.0.1:5100)${RESET}"
(
  cd "$BACKEND_DIR" && \
  dotnet run --project src/DCS.Api/DCS.Api.csproj \
    --urls "http://127.0.0.1:5100" \
    2>&1
) > "$BACKEND_LOG" 2>&1 &
BACKEND_PID=$!

# Wait for Backend to be ready
echo -ne "  ${YELLOW}⌛ Waiting for backend to initialize...${RESET}"
MAX_WAIT=60
COUNT=0
while ! curl -s "http://127.0.0.1:5100/api/v1/documents" >/dev/null 2>&1; do
  if [[ $COUNT -ge $MAX_WAIT ]]; then
    echo -e "\n  ${RED}✗ Backend failed to start after ${MAX_WAIT} seconds.${RESET}"
    exit 1
  fi
  sleep 1
  ((COUNT++))
  echo -ne "."
done
echo -e "\n  ${GREEN}✓ Backend is ready!${RESET}"
echo ""

# Frontend
echo -e "  ${CYAN}▶ Starting Frontend... (http://localhost:3000)${RESET}"
(cd "$FRONTEND_DIR" && npm run dev 2>&1) > "$FRONTEND_LOG" 2>&1 &
FRONTEND_PID=$!

echo ""
echo -e "${GREEN}${BOLD}✓ Services started!${RESET}"
echo ""
echo -e "  ${MAGENTA}Backend  PID : $BACKEND_PID${RESET}   (${LOG_DIR}/backend.log)"
echo -e "  ${CYAN}Frontend PID : $FRONTEND_PID${RESET}   (${LOG_DIR}/frontend.log)"
echo ""
echo -e "${YELLOW}Tip: tail -f $LOG_DIR/backend.log $LOG_DIR/frontend.log${RESET}"
echo ""
echo -e "Press ${BOLD}Ctrl+C${RESET} to stop all services."
echo ""

# ── Stream logs to terminal ───────────────────────────────────────────────────
tail -f "$BACKEND_LOG" "$FRONTEND_LOG" &
TAIL_PID=$!

# Wait for child processes
wait "$BACKEND_PID" "$FRONTEND_PID" 2>/dev/null || true
kill "$TAIL_PID" 2>/dev/null || true
