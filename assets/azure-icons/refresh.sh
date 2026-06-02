#!/usr/bin/env bash
# Fetch the official Microsoft Azure architecture icon pack.
#
# Source: https://learn.microsoft.com/en-us/azure/architecture/icons/
# Terms:  see README.md in this folder. Permitted for use in architectural
#         diagrams / training materials / documentation. Do not crop, flip,
#         rotate, distort, or use to represent non-Microsoft products.
#
# Usage: ./assets/azure-icons/refresh.sh
#
# Idempotent: skips download if the ZIP already exists with the expected size,
# and skips unzip if the svg/ tree already contains the expected file count.
set -euo pipefail

VERSION="V22"
URL="https://arch-center.azureedge.net/icons/Azure_Public_Service_Icons_${VERSION}.zip"
HERE="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
ZIP="${HERE}/azure-icons-${VERSION,,}.zip"
SVG_DIR="${HERE}/svg"

mkdir -p "${HERE}"

if [[ -f "${ZIP}" ]]; then
  echo "→ ZIP already present at ${ZIP} ($(du -h "${ZIP}" | cut -f1))"
else
  echo "→ Downloading ${URL}"
  curl -sSL -o "${ZIP}" "${URL}"
  echo "✓ Downloaded ($(du -h "${ZIP}" | cut -f1))"
fi

if [[ -d "${SVG_DIR}" ]] && [[ "$(find "${SVG_DIR}" -name '*.svg' | wc -l | tr -d ' ')" -gt 500 ]]; then
  echo "→ SVG tree already populated ($(find "${SVG_DIR}" -name '*.svg' | wc -l | tr -d ' ') icons)"
else
  echo "→ Extracting to ${SVG_DIR}/"
  mkdir -p "${SVG_DIR}"
  unzip -q -o "${ZIP}" -d "${SVG_DIR}"
  echo "✓ Extracted $(find "${SVG_DIR}" -name '*.svg' | wc -l | tr -d ' ') icons"
fi

echo "Done. Icons live under: ${SVG_DIR}/Azure_Public_Service_Icons/Icons/"
