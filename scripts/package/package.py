#!/usr/bin/env python3
"""
EZCS - 打包腳本 (Windows / Linux / macOS 共用，本機與 CI 都呼叫同一支)

用法:
    python scripts/package/package.py all            # 這台機器能做的全部
    python scripts/package/package.py windows        # MSI 安裝檔 + 免安裝 zip      (只能在 Windows 上做)
    python scripts/package/package.py linux          # .deb 安裝檔 + tar.gz (含安裝腳本)
    python scripts/package/package.py macos          # .app 的 tar.gz；在 macOS 上另外產生 .dmg 並簽署
    加上 --no-publish 可沿用 dist/stage 內已發布的檔案 (只重新包裝)

輸出: dist/<版本>/  (dist/ 已列入 .gitignore，不會進版控)
版本號唯一來源: desktop/B3/B3.csproj 的 <Version>

為什麼這樣分工:
  - MSI 需要 WiX (只能在 Windows 執行)，.dmg 需要 macOS 的 hdiutil，所以三種安裝檔無法在同一台機器全部產生。
    .github/workflows/release.yml 會在三種系統的 runner 上各跑一次本腳本，推送 v* 標籤即自動發布。
  - .deb 以純 Python 組成 (ar + tar)，Windows / Linux / macOS 都能產生同樣的檔案。
"""
import argparse
import gzip
import hashlib
import io
import lzma
import plistlib
import re
import shutil
import sqlite3
import struct
import subprocess
import sys
import tarfile
import time
import zipfile
from pathlib import Path

# CI 的 Windows runner 輸出被導向時預設用 cp1252，印中文會丟出 UnicodeEncodeError，因此固定用 UTF-8
for _stream in (sys.stdout, sys.stderr):
    _stream.reconfigure(encoding="utf-8", errors="replace")

ROOT = Path(__file__).resolve().parents[2]
PROJECT = ROOT / "desktop" / "B3" / "B3.csproj"
ASSETS = ROOT / "desktop" / "B3" / "Assets"
DIST = ROOT / "dist"
PKG = Path(__file__).resolve().parent
NOTICES = ROOT / "THIRD_PARTY_NOTICES.md"      # 第三方元件授權聲明，每種安裝包都要附上

EXE_NAME = "EZCS"                    # dotnet publish 產生的主程式名稱
APP_ID = "ezcs"                      # Linux 套件名 / 指令名 / 安裝資料夾
DISPLAY_NAME = "EZCS"
DESCRIPTION = "簡易 IT 程式設計考照系統"
BUNDLE_ID = "com.ezcs.app"
HOMEPAGE = "https://github.com/Kevin99872/EZCS"
WIX_UI_EXT = "WixToolset.UI.wixext/5.0.2"   # 版本需與 .config/dotnet-tools.json 的 wix 一致


# ---------------------------------------------------------------- 共用

def run(cmd, **kwargs):
    print("+", " ".join(str(c) for c in cmd), flush=True)
    subprocess.run([str(c) for c in cmd], check=True, **kwargs)


def read_version() -> str:
    match = re.search(r"<Version>([^<]+)</Version>", PROJECT.read_text(encoding="utf-8-sig"))
    if not match:
        sys.exit("找不到 B3.csproj 的 <Version>")
    return match.group(1).strip()


def publish(rid: str, version: str, no_publish: bool) -> Path:
    """dotnet publish 自包含版本 (使用者不需另外安裝 .NET)；回傳發布資料夾"""
    stage = DIST / "stage" / rid
    if no_publish and stage.exists():
        print(f">>> 沿用已發布的 {rid}")
        finish_stage(stage)
        return stage

    if stage.exists():
        shutil.rmtree(stage)

    args = ["dotnet", "publish", PROJECT, "-c", "Release", "-r", rid, "--self-contained", "true", "-o", stage,
            "-p:PublishSingleFile=false", "-p:PublishTrimmed=false", "-p:DebugType=none", "-p:DebugSymbols=false",
            # 預先編譯成機器碼：安裝檔較大，但不必在每次啟動時即時編譯，開啟時間約少一半
            "-p:PublishReadyToRun=true",
            f"-p:Version={version}"]
    if rid.startswith("linux"):
        # 不依賴系統的 ICU 函式庫，Linux 發行版沒裝 libicu 也能啟動 (介面語言由程式自己處理，不受影響)
        args.append("-p:InvariantGlobalization=true")
    print(f"\n>>> 發布 {rid}", flush=True)
    run(args)
    finish_stage(stage)
    return stage


def finish_stage(stage: Path) -> None:
    """發布後的共同步驟：刪除除錯符號、放入第三方授權聲明，再確認沒有夾帶不該散布的檔案"""
    strip_debug_symbols(stage)
    shutil.copyfile(NOTICES, stage / NOTICES.name)
    verify_clean_stage(stage)


def find_bank_files(stage: Path) -> list:
    """找出題庫檔案：*-problem-list 資料夾 (含其內容) 與任何試算表。題庫由使用者自行匯入，不得隨安裝包散布"""
    found = []
    for path in sorted(stage.rglob("*")):
        rel = path.relative_to(stage)
        in_bank_dir = any(part.lower().endswith("-problem-list") for part in rel.parts)
        if in_bank_dir or path.suffix.lower() in (".csv", ".xls", ".xlsx"):
            found.append(rel)
    return found


def verify_clean_stage(stage: Path) -> None:
    """打包前確認發布資料夾不含任何使用者資料：資料庫必須為空、不得附題庫 / 設定檔 / 日誌 / 金鑰。
    發現問題就直接中止打包，避免把開發者的作答紀錄或 API Key 打包出去。"""
    problems = []

    # 1) 資料庫：不附帶 .db 最理想；若有，所有資料表都必須是 0 筆
    db_exts = (".db", ".sqlite", ".sqlite3")
    wal_exts = (".db-wal", ".db-shm", ".db-journal", ".sqlite-wal", ".sqlite-shm", ".sqlite-journal")
    for db in sorted(stage.rglob("*")):
        name = db.name.lower()
        rel = db.relative_to(stage)
        if not db.is_file():
            continue
        if name.endswith(wal_exts):
            problems.append(f"不應附帶的資料庫暫存檔: {rel}")
            continue
        if not name.endswith(db_exts):
            continue
        try:
            con = sqlite3.connect(f"{db.resolve().as_uri()}?mode=ro", uri=True)
            try:
                tables = [r[0] for r in con.execute(
                    "SELECT name FROM sqlite_master WHERE type='table' AND name NOT LIKE 'sqlite_%'")]
                for table in tables:
                    count = con.execute(f'SELECT COUNT(*) FROM "{table}"').fetchone()[0]
                    if count:
                        problems.append(f"資料庫不是空的: {rel} 的 {table} 有 {count} 筆")
            finally:
                con.close()
        except sqlite3.Error as ex:
            problems.append(f"無法確認資料庫是否為空: {rel} ({ex})")

    # 2) 使用者設定 / 日誌不得進安裝包
    for name in ("settings.json*", "*.log"):
        for f in stage.rglob(name):
            problems.append(f"不應附帶的使用者檔案: {f.relative_to(stage)}")

    # 3) 掃描文字檔是否夾帶 API Key
    key_patterns = [re.compile(r"sk-ant-[A-Za-z0-9_\-]{20,}"), re.compile(r"sk-[A-Za-z0-9]{32,}"),
                    re.compile(r"hf_[A-Za-z0-9]{30,}"), re.compile(r"AIza[0-9A-Za-z_\-]{35}")]
    for f in stage.rglob("*"):
        # 檔名就叫 .env 時 suffix 是空字串，因此另外比對檔名
        if f.name.lower() != ".env" and f.suffix.lower() not in (
                ".json", ".config", ".txt", ".md", ".xml", ".yml", ".yaml", ".ini", ".env"):
            continue
        try:
            text = f.read_text(encoding="utf-8", errors="ignore")
        except OSError:
            continue
        if any(p.search(text) for p in key_patterns):
            problems.append(f"疑似夾帶 API Key: {f.relative_to(stage)}")

    # 4) 題庫
    problems += [f"不應附帶的題庫檔案: {rel}" for rel in find_bank_files(stage)]

    if problems:
        print("\n>>> 打包前檢查失敗:", flush=True)
        for item in problems:
            print("   -", item, flush=True)
        sys.exit(1)
    print(">>> 打包前檢查通過 (資料庫為空 / 無題庫 / 無使用者檔案 / 無 API Key)", flush=True)


def strip_debug_symbols(stage: Path) -> None:
    """刪除 .pdb：SkiaSharp / HarfBuzzSharp 的 NuGet 套件自帶 Windows 原生函式庫的除錯符號 (約 100 MB)，使用者用不到"""
    for pdb in stage.rglob("*.pdb"):
        pdb.unlink()


def is_executable(path: Path) -> bool:
    """從 Windows 打包時沒有 Unix 權限資訊，依檔名判斷：沒有副檔名的 (主程式 EZCS、createdump) 與共用函式庫"""
    return "." not in path.name or path.suffix in (".so", ".dylib", ".sh", ".command")


def tar_info(name: str, mode: int, mtime: float, kind=tarfile.REGTYPE, size: int = 0, link: str = "") -> tarfile.TarInfo:
    info = tarfile.TarInfo(name)
    info.type = kind
    info.mode = mode
    info.size = size
    info.mtime = int(mtime)
    info.uid = info.gid = 0
    info.uname = info.gname = "root"
    info.linkname = link
    return info


def tar_add_tree(tar: tarfile.TarFile, src: Path, arc: str, mtime: float) -> None:
    """把資料夾加入 tar，資料夾 0755、可執行檔 0755、其他 0644、擁有者 root (保留執行權限是這裡存在的原因)"""
    tar.addfile(tar_info(arc, 0o755, mtime, tarfile.DIRTYPE))
    for path in sorted(src.rglob("*")):
        name = f"{arc}/{path.relative_to(src).as_posix()}"
        if path.is_dir():
            tar.addfile(tar_info(name, 0o755, mtime, tarfile.DIRTYPE))
        else:
            size = path.stat().st_size
            with path.open("rb") as f:
                tar.addfile(tar_info(name, 0o755 if is_executable(path) else 0o644, mtime, size=size), f)


def tar_add_bytes(tar: tarfile.TarFile, name: str, data: bytes, mode: int, mtime: float) -> None:
    tar.addfile(tar_info(name, mode, mtime, size=len(data)), io.BytesIO(data))


def lf(path: Path) -> bytes:
    """讀文字檔並轉成 LF 換行 (Windows 版 git 可能把 .sh 檢出成 CRLF，shell 腳本遇到 CRLF 會壞掉)"""
    return path.read_bytes().replace(b"\r\n", b"\n")


def sha256(path: Path) -> str:
    digest = hashlib.sha256()
    with path.open("rb") as f:
        for chunk in iter(lambda: f.read(1 << 20), b""):
            digest.update(chunk)
    return digest.hexdigest()


def clean_dir(path: Path) -> Path:
    if path.exists():
        shutil.rmtree(path)
    path.mkdir(parents=True)
    return path


# ---------------------------------------------------------------- Windows

def package_windows(version: str, out: Path, no_publish: bool) -> list:
    if sys.platform != "win32":
        print("略過 Windows：MSI 需要在 Windows 上以 WiX 建置")
        return []

    stage = publish("win-x64", version, no_publish)
    made = []

    # 免安裝 zip
    zip_path = out / f"EZCS-{version}-windows-x64-portable.zip"
    with zipfile.ZipFile(zip_path, "w", zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        for path in sorted(stage.rglob("*")):
            if path.is_file():
                z.write(path, f"EZCS-{version}-windows-x64/{path.relative_to(stage).as_posix()}")
    made.append(zip_path)

    # MSI (WiX 5：以 dotnet 本機工具安裝，版本鎖在 .config/dotnet-tools.json)
    msi = out / f"EZCS-{version}-windows-x64.msi"
    run(["dotnet", "tool", "restore"], cwd=ROOT)
    run(["dotnet", "wix", "extension", "add", "-g", WIX_UI_EXT], cwd=ROOT)
    run(["dotnet", "wix", "build", PKG / "windows" / "B3.wxs",
         "-arch", "x64", "-culture", "zh-TW", "-ext", "WixToolset.UI.wixext",
         "-d", f"Version={version}", "-d", f"PublishDir={stage}", "-d", f"IconFile={ASSETS / 'app-icon.ico'}",
         "-pdbtype", "none",   # .wixpdb 含本機路徑，且 CI 會把 dist/<版本>/ 全部上傳，不可產生
         "-o", msi], cwd=ROOT)
    made.append(msi)
    return made


# ---------------------------------------------------------------- Linux

def desktop_entry() -> bytes:
    return f"""[Desktop Entry]
Type=Application
Name={DISPLAY_NAME}
Name[en]=EZCS
Comment={DESCRIPTION}
Exec={APP_ID}
Icon={APP_ID}
Terminal=false
Categories=Education;
StartupWMClass={EXE_NAME}
""".encode("utf-8")


ICON_SIZES = (16, 32, 48, 64, 128, 256)


def ar_member(name: str, data: bytes, mtime: int) -> bytes:
    header = f"{name:<16}{mtime:<12}{0:<6}{0:<6}{'100644':<8}{len(data):<10}`\n"
    assert len(header) == 60
    return header.encode("ascii") + data + (b"\n" if len(data) % 2 else b"")


def build_deb(stage: Path, version: str, out: Path) -> Path:
    """純 Python 組成 .deb (ar 封存 + control.tar.xz + data.tar.xz)；CI 會再用 dpkg-deb 驗證格式"""
    now = int(time.time())
    install_dir = f"opt/{APP_ID}"

    data = io.BytesIO()
    md5sums = []
    installed_size = 0
    with tarfile.open(fileobj=data, mode="w:xz", format=tarfile.GNU_FORMAT) as tar:
        for d in ("./", "./opt", f"./{install_dir}", "./usr", "./usr/bin", "./usr/share", "./usr/share/applications",
                  "./usr/share/icons", "./usr/share/icons/hicolor"):
            tar.addfile(tar_info(d, 0o755, now, tarfile.DIRTYPE))

        for path in sorted(stage.rglob("*")):
            rel = path.relative_to(stage).as_posix()
            name = f"./{install_dir}/{rel}"
            if path.is_dir():
                tar.addfile(tar_info(name, 0o755, now, tarfile.DIRTYPE))
                continue
            size = path.stat().st_size
            installed_size += size
            with path.open("rb") as f:
                content = f.read()
            md5sums.append(f"{hashlib.md5(content).hexdigest()}  {install_dir}/{rel}\n")
            tar.addfile(tar_info(name, 0o755 if is_executable(path) else 0o644, now, size=size), io.BytesIO(content))

        tar.addfile(tar_info(f"./usr/bin/{APP_ID}", 0o777, now, tarfile.SYMTYPE, link=f"/{install_dir}/{EXE_NAME}"))
        entry = desktop_entry()
        installed_size += len(entry)
        md5sums.append(f"{hashlib.md5(entry).hexdigest()}  usr/share/applications/{APP_ID}.desktop\n")
        tar_add_bytes(tar, f"./usr/share/applications/{APP_ID}.desktop", entry, 0o644, now)

        for size in ICON_SIZES:
            icon_dir = f"./usr/share/icons/hicolor/{size}x{size}"
            for d in (icon_dir, f"{icon_dir}/apps"):
                tar.addfile(tar_info(d, 0o755, now, tarfile.DIRTYPE))
            png = (ASSETS / f"app-icon-{size}.png").read_bytes()
            installed_size += len(png)
            md5sums.append(f"{hashlib.md5(png).hexdigest()}  usr/share/icons/hicolor/{size}x{size}/apps/{APP_ID}.png\n")
            tar_add_bytes(tar, f"{icon_dir}/apps/{APP_ID}.png", png, 0o644, now)

    control_text = f"""Package: {APP_ID}
Version: {version}
Architecture: amd64
Maintainer: EZCS <noreply@example.com>
Installed-Size: {installed_size // 1024 + 1}
Depends: libc6 (>= 2.31), libgcc-s1, libstdc++6, zlib1g, libssl3t64 | libssl3 | libssl1.1, ca-certificates, libx11-6, libice6, libsm6, libfontconfig1, libfreetype6
Recommends: libxcursor1, libxrandr2, libxi6
Section: education
Priority: optional
Homepage: {HOMEPAGE}
Description: {DESCRIPTION}
 EZCS (簡易 IT 程式設計考照系統)：TQC、CPE、APCS 等資訊證照程式題的練習與模擬考試系統，
 內建程式碼編輯器 (語法上色)、自動判題與 AI 助教。
 自包含版本，不需另外安裝 .NET。
"""
    postinst = f"""#!/bin/sh
set -e
chmod 0755 /{install_dir}/{EXE_NAME} 2>/dev/null || true
if command -v update-desktop-database >/dev/null 2>&1; then update-desktop-database -q /usr/share/applications || true; fi
if command -v gtk-update-icon-cache >/dev/null 2>&1; then gtk-update-icon-cache -q -t -f /usr/share/icons/hicolor || true; fi
exit 0
"""
    control = io.BytesIO()
    with tarfile.open(fileobj=control, mode="w:xz", format=tarfile.GNU_FORMAT) as tar:
        tar.addfile(tar_info("./", 0o755, now, tarfile.DIRTYPE))
        tar_add_bytes(tar, "./control", control_text.encode("utf-8"), 0o644, now)
        tar_add_bytes(tar, "./md5sums", "".join(md5sums).encode("utf-8"), 0o644, now)
        tar_add_bytes(tar, "./postinst", postinst.encode("utf-8"), 0o755, now)

    deb = out / f"{APP_ID}_{version}_amd64.deb"
    deb.write_bytes(b"!<arch>\n" + ar_member("debian-binary", b"2.0\n", now)
                    + ar_member("control.tar.xz", control.getvalue(), now)
                    + ar_member("data.tar.xz", data.getvalue(), now))
    return deb


def package_linux(version: str, out: Path, no_publish: bool) -> list:
    stage = publish("linux-x64", version, no_publish)
    now = time.time()
    made = []

    # 安裝腳本 + tar.gz：沒有 apt 的發行版 (Fedora、Arch ...) 使用
    tgz = out / f"EZCS-{version}-linux-x64.tar.gz"
    root = f"EZCS-{version}-linux-x64"
    with tarfile.open(tgz, "w:gz", format=tarfile.GNU_FORMAT, compresslevel=9) as tar:
        tar_add_tree(tar, stage, f"{root}/app", now)
        for script in ("install.sh", "uninstall.sh"):
            tar_add_bytes(tar, f"{root}/{script}", lf(PKG / "linux" / script), 0o755, now)
        tar_add_bytes(tar, f"{root}/{APP_ID}.desktop", desktop_entry(), 0o644, now)
        tar_add_bytes(tar, f"{root}/{APP_ID}.png", (ASSETS / "app-icon-256.png").read_bytes(), 0o644, now)
    made.append(tgz)

    made.append(build_deb(stage, version, out))
    return made


# ---------------------------------------------------------------- macOS

def build_icns(out: Path) -> None:
    """icns = 檔頭 + 多個 (類型, PNG 資料) 區塊；類型 icp4/5/6 = 16/32/64，ic07/ic08 = 128/256"""
    chunks = b""
    for kind, size in (("icp4", 16), ("icp5", 32), ("icp6", 64), ("ic07", 128), ("ic08", 256)):
        png = (ASSETS / f"app-icon-{size}.png").read_bytes()
        chunks += kind.encode("ascii") + struct.pack(">I", len(png) + 8) + png
    out.write_bytes(b"icns" + struct.pack(">I", len(chunks) + 8) + chunks)


def make_app_bundle(stage: Path, version: str, dest: Path) -> Path:
    app = dest / f"{DISPLAY_NAME}.app"
    macos_dir = app / "Contents" / "MacOS"
    resources = app / "Contents" / "Resources"
    shutil.copytree(stage, macos_dir)
    resources.mkdir(parents=True)
    build_icns(resources / f"{EXE_NAME}.icns")
    # Contents/MacOS 只放程式；說明文件依 Apple 慣例放 Resources
    notices = macos_dir / NOTICES.name
    if notices.exists():
        notices.rename(resources / NOTICES.name)

    plist = {
        "CFBundleName": DISPLAY_NAME,
        "CFBundleDisplayName": DISPLAY_NAME,
        "CFBundleIdentifier": BUNDLE_ID,
        "CFBundleExecutable": EXE_NAME,
        "CFBundleIconFile": EXE_NAME,
        "CFBundlePackageType": "APPL",
        "CFBundleInfoDictionaryVersion": "6.0",
        "CFBundleShortVersionString": version,
        "CFBundleVersion": version,
        "LSMinimumSystemVersion": "12.0",
        "LSApplicationCategoryType": "public.app-category.education",
        "NSHighResolutionCapable": True,
        "NSPrincipalClass": "NSApplication",
    }
    with (app / "Contents" / "Info.plist").open("wb") as f:
        plistlib.dump(plist, f)
    return app


MACOS_README = """EZCS {version} (macOS {arch})

安裝：
  1. 把「EZCS.app」拖到「應用程式」資料夾。
  2. 這個版本沒有經過 Apple 公證，第一次開啟前請在終端機執行一次 (只需要做一次)：
         xattr -cr /Applications/EZCS.app
         codesign --force --deep --sign - /Applications/EZCS.app
     或先開啟一次 (會被擋下)，再到「系統設定 → 隱私權與安全性」按「強制打開」。
     (macOS 14 以前也可以在 Finder 對 App 按右鍵 → 打開。)
  (從 GitHub Releases 下載 .dmg 版本時，已經做過簽署的步驟。)

資料與設定存放在 ~/Library/Application Support/B3ExamSystem，刪除 App 不會刪除它們。
"""


def package_macos(version: str, out: Path, no_publish: bool) -> list:
    made = []
    on_mac = sys.platform == "darwin"
    for rid, arch in (("osx-arm64", "arm64"), ("osx-x64", "x64")):
        stage = publish(rid, version, no_publish)
        work = clean_dir(DIST / "work" / f"macos-{arch}")
        app = make_app_bundle(stage, version, work)

        if on_mac:
            # Apple Silicon 要求所有執行檔至少有 ad-hoc 簽署，否則啟動時直接被系統終止
            run(["codesign", "--force", "--deep", "--sign", "-", app])
            dmg_root = clean_dir(DIST / "work" / f"dmg-{arch}")
            # 必須用 ditto：非 Mach-O 檔 (.dll / .json) 的簽章存在延伸屬性，
            # Python 的 shutil 在 macOS 不複製延伸屬性，會讓 .dmg 內的 App 簽章失效
            run(["ditto", app, dmg_root / app.name])
            run(["codesign", "--verify", "--deep", dmg_root / app.name])
            (dmg_root / "Applications").symlink_to("/Applications")
            dmg = out / f"EZCS-{version}-macos-{arch}.dmg"
            if dmg.exists():
                dmg.unlink()
            run(["hdiutil", "create", "-volname", f"{DISPLAY_NAME} {version}", "-srcfolder", dmg_root,
                 "-ov", "-format", "UDZO", dmg])
            made.append(dmg)

        now = time.time()
        tgz = out / f"EZCS-{version}-macos-{arch}.app.tar.gz"
        with tarfile.open(tgz, "w:gz", format=tarfile.PAX_FORMAT, compresslevel=9) as tar:
            tar_add_tree(tar, app, app.name, now)
            tar_add_bytes(tar, "安裝說明.txt", MACOS_README.format(version=version, arch=arch).encode("utf-8"), 0o644, now)
        made.append(tgz)

    if not on_mac:
        print("提醒：.dmg 只能在 macOS 上產生 (需要 hdiutil)。這裡只產生 .app 的 tar.gz；"
              "推送 v* 標籤後 CI 會在 macOS runner 上產生已簽署的 .dmg")
    return made


# ---------------------------------------------------------------- 主程式

def main() -> None:
    parser = argparse.ArgumentParser(description="EZCS 打包腳本")
    parser.add_argument("target", choices=["all", "windows", "linux", "macos"])
    parser.add_argument("--no-publish", action="store_true", help="沿用 dist/stage 內已發布的檔案，只重新包裝")
    args = parser.parse_args()

    version = read_version()
    out = DIST / version
    out.mkdir(parents=True, exist_ok=True)
    print(f"EZCS v{version} 打包 -> {out}")

    made = []
    if args.target in ("all", "windows"):
        made += package_windows(version, out, args.no_publish)
    if args.target in ("all", "linux"):
        made += package_linux(version, out, args.no_publish)
    if args.target in ("all", "macos"):
        made += package_macos(version, out, args.no_publish)

    if not made:
        sys.exit("沒有產生任何檔案")

    sums = out / f"SHA256SUMS-{args.target}.txt"
    lines = [f"{sha256(p)}  {p.name}\n" for p in made]
    sums.write_bytes("".join(lines).encode("utf-8"))   # 固定 LF：Windows 的 write_text 會寫成 CRLF，sha256sum --check 會找不到檔案

    print("\n完成：")
    for p in made:
        print(f"  {p.stat().st_size / 1e6:8.1f} MB  {p.name}")
    print(f"  SHA-256 清單: {sums}")


if __name__ == "__main__":
    main()
