#!/bin/sh
# EZCS - Linux 解除安裝 (只移除程式；使用者的作答紀錄與設定在 ~/.local/share/B3ExamSystem 與 ~/.config/B3ExamSystem，不會刪除)
set -eu

APP_ID="ezcs"

if [ "$(id -u)" -eq 0 ]; then
    INSTALL_DIR="/opt/$APP_ID"
    BIN="/usr/local/bin/$APP_ID"
    DESKTOP="/usr/share/applications/$APP_ID.desktop"
    ICON="/usr/share/icons/hicolor/256x256/apps/$APP_ID.png"
else
    DATA="${XDG_DATA_HOME:-$HOME/.local/share}"
    INSTALL_DIR="$DATA/$APP_ID"
    BIN="$HOME/.local/bin/$APP_ID"
    DESKTOP="$DATA/applications/$APP_ID.desktop"
    ICON="$DATA/icons/hicolor/256x256/apps/$APP_ID.png"
fi

rm -rf "$INSTALL_DIR"
rm -f "$BIN" "$DESKTOP" "$ICON"
echo "已移除 EZCS (使用者資料保留)。"
