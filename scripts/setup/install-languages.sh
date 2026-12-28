#!/usr/bin/env bash
# 一鍵安裝 EZCS 支援的所有程式語言 (Linux / macOS)
# Python / C / C++ / C# / Java / JavaScript / Go / Rust / Ruby / PHP
#
# 用法: bash install-languages.sh [選項]
#   --check          只檢查，不安裝
#   --dry-run        列出會執行的安裝指令，不實際執行
#   --yes            不詢問，直接安裝
#   --only go,rust   只處理指定語言: python,c,cpp,csharp,java,javascript,go,rust,ruby,php
#
# 支援 apt (Debian / Ubuntu)、dnf (Fedora)、pacman (Arch)、Homebrew (macOS)
# 已經能用的語言會略過；裝完後以和 EZCS 判題相同的方式，實際編譯並執行一個小程式確認可用
# 需相容 macOS 內建的 bash 3.2：不可使用關聯陣列、mapfile 等新語法
set -u

ALL="python c cpp csharp java javascript go rust ruby php"

case "${LC_ALL:-${LC_MESSAGES:-${LANG:-}}}" in zh*) ZH=1 ;; *) ZH=0 ;; esac
t() { if [ "$ZH" = 1 ]; then printf '%s\n' "$1"; else printf '%s\n' "$2"; fi; }
die() { t "$1" "$2" >&2; exit 2; }

CHECK=0 DRY_RUN=0 YES=0 ONLY=""
while [ $# -gt 0 ]; do
    case "$1" in
        --check) CHECK=1 ;;
        --dry-run) DRY_RUN=1 ;;
        --yes | -y) YES=1 ;;
        --only) [ $# -ge 2 ] || die "--only 需要指定語言" "--only needs a list of languages"; ONLY="$2"; shift ;;
        --only=*) ONLY="${1#--only=}" ;;
        -h | --help) sed -n '2,13s/^# \{0,1\}//p' "$0"; exit 0 ;;
        *) die "不認得的選項：$1" "Unknown option: $1" ;;
    esac
    shift
done

SELECTED="$ALL"
if [ -n "$ONLY" ]; then
    SELECTED=$(printf '%s' "$ONLY" | tr ',' ' ' | tr '[:upper:]' '[:lower:]')
    [ -n "${SELECTED// /}" ] || die "--only 需要指定語言" "--only needs a list of languages"
    for lang in $SELECTED; do
        case " $ALL " in *" $lang "*) ;; *) die "不認得的語言：$lang。可用：$ALL" "Unknown language: $lang. Available: $ALL" ;; esac
    done
fi

case "$(uname -s)" in
    Darwin) MANAGER=brew ;;
    Linux)
        MANAGER=""
        for candidate in apt-get dnf pacman; do
            if command -v "$candidate" >/dev/null 2>&1; then MANAGER="$candidate"; break; fi
        done ;;
    *) die "這份腳本只支援 Linux 與 macOS；Windows 請執行 install-languages.cmd" "This script supports Linux and macOS only; on Windows run install-languages.cmd" ;;
esac

SUDO=""
if [ "$MANAGER" != brew ] && [ "$(id -u)" != 0 ]; then SUDO="sudo"; fi

name_of() {
    case "$1" in
        python) echo "Python" ;; c) echo "C" ;; cpp) echo "C++" ;; csharp) echo "C#" ;; java) echo "Java" ;;
        javascript) echo "JavaScript" ;; go) echo "Go" ;; rust) echo "Rust" ;; ruby) echo "Ruby" ;; php) echo "PHP" ;;
    esac
}

# EZCS 使用的指令
command_of() {
    case "$1" in
        python) echo python3 ;; c) echo gcc ;; cpp) echo g++ ;; csharp) echo dotnet ;; java) echo java ;;
        javascript) echo node ;; go) echo go ;; rust) echo rustc ;; ruby) echo ruby ;; php) echo php ;;
    esac
}

# 套件名稱
package_of() {
    case "$MANAGER:$1" in
        apt-get:python) echo python3 ;;
        apt-get:c) echo "gcc libc6-dev" ;;
        apt-get:cpp) echo g++ ;;
        apt-get:csharp) echo dotnet-sdk-10.0 ;;
        apt-get:java) echo default-jdk-headless ;;
        apt-get:javascript) echo nodejs ;;
        apt-get:go) echo golang-go ;;
        apt-get:rust) echo rustc ;;
        apt-get:php) echo php-cli ;;
        dnf:python) echo python3 ;;
        dnf:c) echo gcc ;;
        dnf:cpp) echo gcc-c++ ;;
        dnf:csharp) echo dotnet-sdk-10.0 ;;
        dnf:java) echo java-latest-openjdk-devel ;;
        dnf:javascript) echo nodejs ;;
        dnf:go) echo golang ;;
        dnf:rust) echo rust ;;
        dnf:php) echo php-cli ;;
        pacman:c | pacman:cpp) echo gcc ;;
        pacman:csharp) echo dotnet-sdk ;;
        pacman:java) echo jdk-openjdk ;;
        pacman:javascript) echo nodejs ;;
        brew:c | brew:cpp) echo xcode ;;
        brew:csharp) echo dotnet-sdk ;;
        brew:java) echo openjdk@21 ;;
        brew:javascript) echo node ;;
        *) echo "$1" ;;
    esac
}

# 某語言的安裝指令
install_command() {
    local package
    package=$(package_of "$1")
    case "$MANAGER" in
        apt-get) echo "$SUDO apt-get install -y $package" ;;
        dnf) echo "$SUDO dnf install -y $package" ;;
        pacman) echo "$SUDO pacman -S --needed --noconfirm $package" ;;
        brew)
            case "$1" in
                c | cpp) echo "xcode-select --install" ;;
                csharp) echo "brew install --cask $package" ;;
                *) echo "brew install $package" ;;
            esac ;;
    esac
}

# 在目前資料夾建立並執行小程式；$1 語言 $2 執行檔。編譯參數與 CodeJudgeService 相同
run_sample() {
    case "$1" in
        python) echo 'print(f"EZCS-OK")' >main.py && "$2" main.py ;;
        c) printf '#include <stdio.h>\nint main(void){puts("EZCS-OK");return 0;}\n' >main.c && "$2" main.c -std=gnu11 -O2 -o main.exe -lm && ./main.exe ;;
        cpp) printf '#include <iostream>\nint main(){std::cout<<"EZCS-OK";}\n' >main.cpp && "$2" main.cpp -std=c++17 -O2 -o main.exe && ./main.exe ;;
        csharp)
            echo 'System.Console.WriteLine("EZCS-OK");' >Program.cs
            echo '<Project Sdk="Microsoft.NET.Sdk"><PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net10.0</TargetFramework></PropertyGroup></Project>' >Test.csproj
            MSBUILDDISABLENODEREUSE=1 "$2" build Test.csproj -o bin --nologo -v q && "$2" bin/Test.dll ;;
        java)
            echo 'public class Main { public static void main(String[] a) { System.out.println("EZCS-OK"); } }' >Main.java
            "$2" -m jdk.compiler/com.sun.tools.javac.Main -d out Main.java && "$2" -cp out Main ;;
        javascript) echo 'console.log("EZCS-OK");' >main.js && "$2" main.js ;;
        go) printf 'package main\nimport "fmt"\nfunc main() { fmt.Println("EZCS-OK") }\n' >main.go && "$2" build -o main.exe main.go && ./main.exe ;;
        rust) echo 'fn main() { println!("EZCS-OK"); }' >main.rs && "$2" main.rs -O --edition 2021 -o main.exe && ./main.exe ;;
        ruby) echo 'puts "EZCS-OK"' >main.rb && "$2" main.rb ;;
        php) echo '<?php echo "EZCS-OK";' >main.php && "$2" -f main.php ;;
    esac
}

# 找出可用的執行檔，寫入 FOUND；都不能用時 FOUND 為空，PROBLEM 為原因
find_language() {
    local command candidate dir output status
    command=$(command_of "$1")
    FOUND="" PROBLEM=""
    # Homebrew 的 openjdk 與 ruby 不會自動連結到 PATH，要另外找
    for candidate in "$(command -v "$command" 2>/dev/null)" \
        "/opt/homebrew/bin/$command" "/usr/local/bin/$command" \
        "/opt/homebrew/opt/openjdk@21/bin/$command" "/usr/local/opt/openjdk@21/bin/$command" \
        "/opt/homebrew/opt/ruby/bin/$command" "/usr/local/opt/ruby/bin/$command" \
        "/usr/local/share/dotnet/$command"; do
        [ -n "$candidate" ] && [ -x "$candidate" ] || continue
        # 沒裝 Command Line Tools 時，macOS 的 /usr/bin/gcc 等是會跳出安裝視窗的替身
        if [ "$MANAGER" = brew ] && ! xcode-select -p >/dev/null 2>&1; then
            case "$candidate" in /usr/bin/gcc | /usr/bin/g++ | /usr/bin/python3) continue ;; esac
        fi
        dir=$(mktemp -d) || return 1
        output=$(cd "$dir" && run_sample "$1" "$candidate" 2>&1 </dev/null)
        status=$?
        rm -rf "$dir"
        case "$output" in *EZCS-OK*) FOUND="$candidate"; PROBLEM=""; return 0 ;; esac
        PROBLEM=$(printf '%s\n' "$output" | sed -n '/./{p;q;}')
        PROBLEM="${PROBLEM:-exit $status}"
    done
    return 1
}

# 檢查並列出一種語言的狀態
report() {
    if find_language "$1"; then
        printf '  [OK] %-11s %s\n' "$(name_of "$1")" "$FOUND"
        return 0
    fi
    if [ -n "$PROBLEM" ]; then
        printf '  [--] %-11s %s\n' "$(name_of "$1")" "$(t "無法使用：$PROBLEM" "not working: $PROBLEM")"
    else
        printf '  [--] %-11s %s\n' "$(name_of "$1")" "$(t "未安裝" "not installed")"
    fi
    return 1
}

echo
t "檢查語言 (會實際編譯執行小程式，請稍候)" "Checking languages by compiling and running a small program"
MISSING=""
for lang in $SELECTED; do report "$lang" || MISSING="$MISSING $lang"; done

if [ -z "$MISSING" ]; then
    echo
    t "全部可用，不需要安裝。" "Everything works; nothing to install."
    exit 0
fi
[ "$CHECK" = 0 ] || exit 1

[ -n "$MANAGER" ] || die "找不到 apt、dnf 或 pacman，請手動安裝上面缺少的語言" "None of apt, dnf or pacman was found; install the missing languages yourself"
if [ "$MANAGER" = brew ] && ! command -v brew >/dev/null 2>&1; then
    die "找不到 Homebrew，請先安裝：https://brew.sh" "Homebrew not found; install it first: https://brew.sh"
fi

# 逐一安裝而不是一次全裝：某個套件不存在時，其他語言仍然裝得起來
COMMANDS=""
for lang in $MISSING; do
    line=$(install_command "$lang")
    line="${line# }"
    case "$COMMANDS" in *"$line
"*) ;; *) COMMANDS="$COMMANDS$line
" ;; esac
done
if [ "$MANAGER" = apt-get ]; then
    line="$SUDO apt-get update"
    COMMANDS="${line# }
$COMMANDS"
fi

echo
t "將會執行：" "This will run:"
printf '%s' "$COMMANDS" | sed 's/^/  /'
[ "$DRY_RUN" = 0 ] || exit 0

if [ "$YES" = 0 ]; then
    printf '%s ' "$(t "要繼續嗎？[y/N]" "Continue? [y/N]")"
    read -r answer || answer=""
    case "$answer" in y | Y | yes | YES | Yes) ;; *) exit 1 ;; esac
fi

# 從另一個檔案代號讀清單，安裝程式的標準輸入才能維持在終端機 (例如 sudo 詢問密碼)
while IFS= read -r line <&3; do
    [ -n "$line" ] || continue
    printf '\n>>> %s\n' "$line"
    # shellcheck disable=SC2086  # 內容由本腳本產生，需要依空白拆開
    $line || t "指令失敗 (結束代碼 $?)，繼續安裝其他語言" "Command failed (exit code $?); continuing with the others"
done 3<<EOF
$COMMANDS
EOF

echo
t "確認安裝結果" "Verifying"
hash -r
FAILED=""
for lang in $MISSING; do report "$lang" || FAILED="$FAILED $lang"; done

if [ "$MANAGER" = brew ]; then
    echo
    t "macOS 的 App 不會讀取終端機的 PATH。請到 EZCS「設定 → 資料管理 → 執行環境」填入上面列出的完整路徑。" \
        "macOS apps do not see your terminal PATH. Enter the full paths above in EZCS under Settings > Data Management > Runtime Environment."
fi
if [ -n "$FAILED" ]; then
    echo
    t "仍無法使用：$FAILED" "Still not working:$FAILED"
    case "$FAILED" in *csharp*)
        t "C#：系統套件庫可能沒有 .NET 10，請參考 https://learn.microsoft.com/dotnet/core/install/linux" \
            "C#: your package source may not carry .NET 10; see https://learn.microsoft.com/dotnet/core/install/linux" ;;
    esac
    case "$MANAGER:$FAILED" in brew:*" c"*)
        t "C / C++：請先完成系統跳出的 Command Line Tools 安裝視窗，再執行一次本腳本。" \
            "C / C++: finish the Command Line Tools installer window, then run this script again." ;;
    esac
    exit 1
fi
echo
t "完成。如果 EZCS 正在執行，請重新啟動它。" "Done. If EZCS is running, restart it."
