#!/bin/zsh
set -euo pipefail

QGIS_APP="/Applications/QGIS-final-4_0_0.app"
QGIS_PYTHON="$QGIS_APP/Contents/MacOS/python"
SCRIPT_PATH="$(cd "$(dirname "$0")" && pwd)/generate_downtown_fallback_data.py"

export LC_ALL=en_US.UTF-8
export LANG=en_US.UTF-8
export PYTHONPATH="$QGIS_APP/Contents/Resources/qgis/python:$QGIS_APP/Contents/Resources/python3.11/site-packages"
export PROJ_LIB="$QGIS_APP/Contents/Resources/qgis/proj"

"$QGIS_PYTHON" "$SCRIPT_PATH"
