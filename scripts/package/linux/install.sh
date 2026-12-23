#!/bin/sh
# EZCS - Linux 安裝腳本 (適用沒有 apt 的發行版；Debian / Ubuntu 請直接安裝 .deb)
#   一般使用者執行: 安裝到 ~/.local (不需要 sudo)
#   以 root 執行:   安裝到 /opt，所有使用者都可用
set -eu

APP_ID="ezcs"
HERE="$(cd "$(dirname "$0")" && pwd)"

if [ "$(id -u)" -eq 0 ]; then
    INSTALL_DIR="/opt/$APP_ID"
    BIN_DIR="/usr/local/bin"
    DESKTOP_DIR="/usr/share/applications"
    ICON_DIR="/usr/share/icons/hicolor/256x256/apps"
else
    INSTALL_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/$APP_ID"
    BIN_DIR="$HOME/.local/bin"
    DESKTOP_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
    ICON_DIR="${XDG_DATA_HOME:-$HOME/.local/share}/icons/hicolor/256x256/apps"
fi

echo "安裝到 $INSTALL_DIR"
rm -rf "$INSTALL_DIR"
mkdir -p "$INSTALL_DIR" "$BIN_DIR" "$DESKTOP_DIR" "$ICON_DIR"
cp -R "$HERE/app/." "$INSTALL_DIR/"
chmod 0755 "$INSTALL_DIR/EZCS"

ln -sf "$INSTALL_DIR/EZCS" "$BIN_DIR/$APP_ID"
cp "$HERE/$APP_ID.png" "$ICON_DIR/$APP_ID.png"
ESC_EXEC=$(printf '%s' "$INSTALL_DIR/EZCS" | sed 's/[\\&|]/\\&/g')
sed "s|^Exec=.*|Exec=\"$ESC_EXEC\"|" "$HERE/$APP_ID.desktop" > "$DESKTOP_DIR/$APP_ID.desktop"

if command -v update-desktop-database >/dev/null 2>&1; then update-desktop-database -q "$DESKTOP_DIR" || true; fi
if command -v gtk-update-icon-cache >/dev/null 2>&1; then gtk-update-icon-cache -q -t -f "$(dirname "$(dirname "$(dirname "$ICON_DIR")")")" || true; fi

echo "完成。從應用程式選單開啟「EZCS」，或執行: $APP_ID"
case ":$PATH:" in *":$BIN_DIR:"*) ;; *) echo "提醒：$BIN_DIR 不在 PATH 中，直接用指令啟動請改用完整路徑。" ;; esac
