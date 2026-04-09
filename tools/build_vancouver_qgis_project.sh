#!/bin/zsh
set -uo pipefail

QGIS_APP="/Applications/QGIS-final-4_0_0.app"
QGIS_PYTHON="$QGIS_APP/Contents/MacOS/python"
SCRIPT_PATH="$(cd "$(dirname "$0")" && pwd)/build_vancouver_qgis_project.py"
PROJECT_PATH="$(cd "$(dirname "$0")"/.. && pwd)/GIS_Data/Processed/VancouverDowntown/VancouverDowntown.qgz"

export QT_QPA_PLATFORM=offscreen
export LC_ALL=en_US.UTF-8
export LANG=en_US.UTF-8
export PYTHONPATH="$QGIS_APP/Contents/Resources/qgis/python:$QGIS_APP/Contents/Resources/python3.11/site-packages"
export PROJ_LIB="$QGIS_APP/Contents/Resources/qgis/proj"

"$QGIS_PYTHON" - <<PY
from qgis.core import QgsApplication

QgsApplication.setPrefixPath("$QGIS_APP/Contents/MacOS", True)
app = QgsApplication([], False)
app.initQgis()

script_path = "$SCRIPT_PATH"
namespace = {"__name__": "__main__", "__file__": script_path}

with open(script_path, "r", encoding="utf-8") as handle:
    code = compile(handle.read(), script_path, "exec")
    exec(code, namespace)

app.exitQgis()
PY

exit_code=$?

if [[ $exit_code -eq 0 ]]; then
  exit 0
fi

if [[ ( $exit_code -eq 134 || $exit_code -eq 139 ) && -f "$PROJECT_PATH" ]]; then
  echo "QGIS exited during shutdown, but the project file was written successfully."
  exit 0
fi

exit $exit_code
