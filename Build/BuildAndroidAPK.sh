#!/usr/bin/env bash
set -euo pipefail

# Script oficial para compilar o APK do MOTOVLOG BETA via linha de comando do Unity 6 LTS
# Uso: ./Build/BuildAndroidAPK.sh /caminho/para/Unity/6000.0.85f2/Editor/Unity

PROJECT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
UNITY_BIN="${1:-${UNITY_EDITOR_PATH:-}}"

if [ -z "$UNITY_BIN" ]; then
  if [ -x "/opt/unity/Editor/Unity" ]; then
    UNITY_BIN="/opt/unity/Editor/Unity"
  elif [ -x "$HOME/Unity/Hub/Editor/6000.0.85f2/Editor/Unity" ]; then
    UNITY_BIN="$HOME/Unity/Hub/Editor/6000.0.85f2/Editor/Unity"
  else
    echo "ERRO: Informe o caminho do executável do Unity 6000.0.85f2."
    echo "Exemplo (Linux):   ./Build/BuildAndroidAPK.sh ~/Unity/Hub/Editor/6000.0.85f2/Editor/Unity"
    echo "Exemplo (Windows): \"C:\\Program Files\\Unity\\Hub\\Editor\\6000.0.85f2\\Editor\\Unity.exe\" -batchmode -quit -projectPath . -buildTarget Android -executeMethod MotoVlogBeta.Editor.AndroidBuildTools.BuildAndroidAPK"
    exit 1
  fi
fi

echo "Compilando MOTOVLOG BETA APK em: $PROJECT_DIR/Build/MotoVlogBeta.apk"
"$UNITY_BIN" \
  -batchmode \
  -quit \
  -projectPath "$PROJECT_DIR" \
  -buildTarget Android \
  -executeMethod MotoVlogBeta.Editor.AndroidBuildTools.BuildAndroidAPK \
  -logFile "$PROJECT_DIR/Build/unity_apk_build.log"

echo "Build finalizado! Confira: $PROJECT_DIR/Build/MotoVlogBeta.apk"
