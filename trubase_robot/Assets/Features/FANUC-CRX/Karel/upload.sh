#!/usr/bin/env bash
# Upload KAREL (.pc) and TP (.ls) files to a FANUC CRX controller via FTP.
# Usage: ./upload.sh [robot_ip]
# Default IP: 192.168.12.183

set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ROBOT_IP="${1:-192.168.12.183}"
FTP_TIMEOUT=10

# Files to upload: local_name -> remote_name
declare -A FILES=(
    ["trucomm.pc"]="TRUCOMM.pc"
    ["trucmdrx.pc"]="TRUCMDRX.pc"
    ["TRUCMD.ls"]="TRUCMD.ls"
    ["TRUSTART.ls"]="TRUSTART.ls"
)

echo "=== FANUC CRX Upload Tool ==="
echo "Target: $ROBOT_IP"
echo ""

# Check connectivity
if ! ping -c 1 -W 2 "$ROBOT_IP" &>/dev/null; then
    echo "ERROR: Cannot reach $ROBOT_IP"
    echo "Check your Ethernet connection and IP configuration."
    exit 1
fi

# Check FTP is open
if ! timeout 3 bash -c "echo > /dev/tcp/$ROBOT_IP/21" 2>/dev/null; then
    echo "ERROR: FTP port 21 not open on $ROBOT_IP"
    exit 1
fi

echo "Connection OK."
echo ""

uploaded=0
failed=0

for local_name in "${!FILES[@]}"; do
    remote_name="${FILES[$local_name]}"
    local_path="$SCRIPT_DIR/$local_name"

    if [[ ! -f "$local_path" ]]; then
        echo "  SKIP  $local_name (not found)"
        continue
    fi

    printf "  %-20s -> %-20s ... " "$local_name" "$remote_name"

    if curl -s --connect-timeout "$FTP_TIMEOUT" \
         -T "$local_path" \
         "ftp://$ROBOT_IP/$remote_name" 2>/dev/null; then
        echo "OK"
        ((uploaded++))
    else
        echo "FAILED"
        ((failed++))
    fi
done

echo ""
echo "Done. $uploaded uploaded, $failed failed."

if [[ $failed -gt 0 ]]; then
    echo ""
    echo "NOTE: If a .pc file failed, the KAREL program may still be running."
    echo "      Abort it on the TP first, then re-run this script."
    exit 1
fi
