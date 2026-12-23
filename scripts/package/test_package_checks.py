"""打包腳本的單元測試 (stdlib unittest)。執行: python -m unittest discover -s scripts/package -p "test_*.py"

涵蓋打包前檢查 (verify_clean_stage) 與不需要實際發布的純邏輯 (.deb / .app / tar 的組成)，任何系統都能執行。
"""
import contextlib
import hashlib
import io
import plistlib
import sqlite3
import struct
import sys
import tarfile
import tempfile
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import package  # noqa: E402


def make_db(path: Path, rows: int) -> None:
    con = sqlite3.connect(str(path))
    con.execute("CREATE TABLE Questions (Id INTEGER PRIMARY KEY, Title TEXT)")
    for i in range(rows):
        con.execute("INSERT INTO Questions (Title) VALUES (?)", (f"q{i}",))
    con.commit()
    con.close()


class VerifyCleanStageTests(unittest.TestCase):
    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.stage = Path(self._tmp.name)
        (self.stage / "EZCS").write_bytes(b"binary")
        (self.stage / "a.deps.json").write_text('{"x": 1}', encoding="utf-8")

    def tearDown(self):
        self._tmp.cleanup()

    def check(self):
        """回傳 (是否通過, 輸出文字)"""
        buf = io.StringIO()
        with contextlib.redirect_stdout(buf):
            try:
                package.verify_clean_stage(self.stage)
            except SystemExit as ex:
                self.assertEqual(ex.code, 1)
                return False, buf.getvalue()
        return True, buf.getvalue()

    def test_clean_dir_passes(self):
        ok, _ = self.check()
        self.assertTrue(ok)

    def test_empty_db_passes(self):
        make_db(self.stage / "data.db", 0)
        ok, _ = self.check()
        self.assertTrue(ok)

    def test_non_empty_db_fails(self):
        make_db(self.stage / "data.db", 2)
        ok, out = self.check()
        self.assertFalse(ok)
        self.assertIn("Questions", out)

    def test_corrupt_db_fails(self):
        (self.stage / "bad.db").write_bytes(b"this is not sqlite" * 20)
        ok, _ = self.check()
        self.assertFalse(ok)

    def test_settings_json_fails(self):
        (self.stage / "settings.json").write_text("{}", encoding="utf-8")
        ok, out = self.check()
        self.assertFalse(ok)
        self.assertIn("settings.json", out)

    def test_log_file_fails(self):
        (self.stage / "app.log").write_text("x", encoding="utf-8")
        ok, _ = self.check()
        self.assertFalse(ok)

    def test_wal_file_fails(self):
        (self.stage / "data.db-wal").write_bytes(b"")
        ok, _ = self.check()
        self.assertFalse(ok)

    def test_secret_like_text_fails(self):
        (self.stage / "config.json").write_text('{"k": "sk-ant-' + "a" * 30 + '"}', encoding="utf-8")
        ok, out = self.check()
        self.assertFalse(ok)
        self.assertIn("config.json", out)

    def test_secret_in_nested_dir_fails(self):
        sub = self.stage / "sub"
        sub.mkdir()
        (sub / "notes.txt").write_text("AIza" + "B" * 35, encoding="utf-8")
        ok, _ = self.check()
        self.assertFalse(ok)

    def test_db_in_path_with_special_chars(self):
        sub = self.stage / "a b#c"
        sub.mkdir()
        make_db(sub / "data.db", 1)
        ok, _ = self.check()
        self.assertFalse(ok)

    def test_bank_folder_fails(self):
        bank = self.stage / "TQC-problem-list"
        bank.mkdir()
        (bank / "PYD101.txt").write_text("x", encoding="utf-8")
        ok, out = self.check()
        self.assertFalse(ok)
        self.assertIn("TQC-problem-list", out)

    def test_empty_bank_folder_fails(self):
        (self.stage / "EZCS-Original-Python-problem-list").mkdir()
        ok, _ = self.check()
        self.assertFalse(ok)

    def test_nested_bank_folder_is_case_insensitive(self):
        bank = self.stage / "data" / "cpe-Problem-List"
        bank.mkdir(parents=True)
        (bank / "README.md").write_text("x", encoding="utf-8")
        ok, _ = self.check()
        self.assertFalse(ok)

    def test_loose_bank_spreadsheets_fail(self):
        for name in ("CPE-problems.csv", "bank.XLSX", "old.xls"):
            with self.subTest(name=name):
                path = self.stage / name
                path.write_bytes(b"x")
                ok, out = self.check()
                self.assertFalse(ok)
                self.assertIn(name, out)
                path.unlink()

    def test_similar_names_are_not_banks(self):
        (self.stage / "ProblemList.dll").write_bytes(b"x")
        self.assertEqual(package.find_bank_files(self.stage), [])

    def test_real_bank_folder_names_are_all_recognised(self):
        """儲存庫裡現有的題庫資料夾名稱都要能被檢查辨識"""
        folders = [p for p in package.ROOT.iterdir() if p.is_dir() and list(p.glob("*-problems.csv"))]
        self.assertTrue(folders)
        for folder in folders:
            (self.stage / folder.name).mkdir()
        self.assertEqual(len(package.find_bank_files(self.stage)), len(folders))

    def test_dotenv_secret_fails(self):
        (self.stage / ".env").write_text("KEY=sk-ant-" + "a" * 30, encoding="utf-8")
        ok, _ = self.check()
        self.assertFalse(ok)

    def test_finish_stage_adds_notices_and_strips_pdb(self):
        (self.stage / "EZCS.pdb").write_bytes(b"x")
        with contextlib.redirect_stdout(io.StringIO()):
            package.finish_stage(self.stage)
        self.assertFalse((self.stage / "EZCS.pdb").exists())
        self.assertEqual((self.stage / "THIRD_PARTY_NOTICES.md").read_bytes(), package.NOTICES.read_bytes())


def read_ar(data: bytes) -> dict:
    """讀出 .deb (ar 封存) 的成員：名稱 → 內容"""
    assert data[:8] == b"!<arch>\n"
    members, pos = {}, 8
    while pos < len(data):
        header = data[pos:pos + 60]
        assert header[58:60] == b"`\n"
        size = int(header[48:58])
        members[header[:16].decode().strip()] = data[pos + 60:pos + 60 + size]
        pos += 60 + size + size % 2
    return members


class PackageLayoutTests(unittest.TestCase):
    """用假的發布資料夾組出套件，檢查內容 (macOS 的簽署與 .dmg 只能在 macOS runner 上驗證)"""

    def setUp(self):
        self._tmp = tempfile.TemporaryDirectory()
        self.tmp = Path(self._tmp.name)
        self.stage = self.tmp / "stage"
        (self.stage / "zh-Hant").mkdir(parents=True)
        for name in ("EZCS", "createdump", "EZCS.dll", "libSkiaSharp.so", "libSkiaSharp.dylib",
                     "EZCS.runtimeconfig.json", "THIRD_PARTY_NOTICES.md", "zh-Hant/a.resources.dll"):
            (self.stage / name).write_bytes(name.encode())

    def tearDown(self):
        self._tmp.cleanup()

    def test_deb_layout(self):
        members = read_ar(package.build_deb(self.stage, "9.8.7", self.tmp).read_bytes())
        self.assertEqual(list(members), ["debian-binary", "control.tar.xz", "data.tar.xz"])
        self.assertEqual(members["debian-binary"], b"2.0\n")

        with tarfile.open(fileobj=io.BytesIO(members["control.tar.xz"])) as tar:
            control = tar.extractfile("./control").read().decode("utf-8")
            sums = dict(reversed(line.split("  ", 1)) for line in
                        tar.extractfile("./md5sums").read().decode("utf-8").splitlines())
            self.assertEqual(tar.getmember("./postinst").mode, 0o755)
        self.assertIn("Package: ezcs\nVersion: 9.8.7\nArchitecture: amd64\n", control)
        self.assertIn("libssl3", control)
        self.assertTrue(control.endswith("\n"))
        self.assertNotIn("\n\n", control)

        with tarfile.open(fileobj=io.BytesIO(members["data.tar.xz"])) as tar:
            entries = {m.name: m for m in tar.getmembers()}
            for m in entries.values():
                self.assertEqual((m.uid, m.gid, m.uname, m.gname), (0, 0, "root", "root"), m.name)
                self.assertTrue(m.name == "." or m.name.startswith("./"), m.name)
                if m.isfile():
                    digest = hashlib.md5(tar.extractfile(m).read()).hexdigest()
                    self.assertEqual(sums.pop(m.name[2:]), digest, m.name)
            self.assertEqual(sums, {})   # md5sums 沒有多列不存在的檔案
        self.assertEqual(entries["./opt/ezcs/EZCS"].mode, 0o755)
        self.assertEqual(entries["./opt/ezcs/libSkiaSharp.so"].mode, 0o755)
        self.assertEqual(entries["./opt/ezcs/EZCS.dll"].mode, 0o644)
        self.assertEqual(entries["./opt/ezcs/THIRD_PARTY_NOTICES.md"].mode, 0o644)
        self.assertEqual(entries["./opt/ezcs/zh-Hant"].mode, 0o755)
        self.assertTrue(entries["./usr/bin/ezcs"].issym())
        self.assertEqual(entries["./usr/bin/ezcs"].linkname, "/opt/ezcs/EZCS")

    def test_desktop_entry(self):
        lines = package.desktop_entry().decode("utf-8").splitlines()
        self.assertEqual(lines[0], "[Desktop Entry]")
        for expected in ("Type=Application", "Exec=ezcs", "Icon=ezcs", "Terminal=false", "StartupWMClass=EZCS"):
            self.assertIn(expected, lines)

    def test_app_bundle(self):
        app = package.make_app_bundle(self.stage, "9.8.7", self.tmp)
        contents = app / "Contents"
        info = plistlib.loads((contents / "Info.plist").read_bytes())
        self.assertEqual(app.name, "EZCS.app")
        self.assertEqual(info["CFBundleIdentifier"], "com.ezcs.app")
        self.assertEqual(info["CFBundleShortVersionString"], "9.8.7")
        self.assertTrue((contents / "MacOS" / info["CFBundleExecutable"]).is_file())
        self.assertTrue((contents / "Resources" / f"{info['CFBundleIconFile']}.icns").is_file())
        self.assertTrue((contents / "Resources" / "THIRD_PARTY_NOTICES.md").is_file())
        self.assertFalse((contents / "MacOS" / "THIRD_PARTY_NOTICES.md").exists())

    def test_app_bundle_tar_modes(self):
        app = package.make_app_bundle(self.stage, "9.8.7", self.tmp)
        buf = io.BytesIO()
        with tarfile.open(fileobj=buf, mode="w") as tar:
            package.tar_add_tree(tar, app, app.name, 0)
        buf.seek(0)
        with tarfile.open(fileobj=buf) as tar:
            modes = {m.name: m.mode for m in tar.getmembers()}
        for name, mode in (("EZCS", 0o755), ("createdump", 0o755), ("libSkiaSharp.dylib", 0o755), ("EZCS.dll", 0o644)):
            self.assertEqual(modes[f"EZCS.app/Contents/MacOS/{name}"], mode, name)
        self.assertEqual(modes["EZCS.app/Contents/Info.plist"], 0o644)

    def test_icns_structure(self):
        out = self.tmp / "a.icns"
        package.build_icns(out)
        data = out.read_bytes()
        self.assertEqual(data[:4], b"icns")
        self.assertEqual(struct.unpack(">I", data[4:8])[0], len(data))
        kinds, pos = [], 8
        while pos < len(data):
            size = struct.unpack(">I", data[pos + 4:pos + 8])[0]
            kinds.append(data[pos:pos + 4])
            self.assertEqual(data[pos + 8:pos + 16], b"\x89PNG\r\n\x1a\n")
            pos += size
        self.assertEqual(kinds, [b"icp4", b"icp5", b"icp6", b"ic07", b"ic08"])

    def test_macos_readme_formats(self):
        text = package.MACOS_README.format(version="9.8.7", arch="arm64")
        self.assertIn("Library/Application Support/B3ExamSystem", text)

    def test_version_is_msi_compatible(self):
        self.assertRegex(package.read_version(), r"^\d{1,3}\.\d{1,3}\.\d{1,5}$")

    def test_scripts_are_packaged_with_lf(self):
        for script in ("install.sh", "uninstall.sh"):
            self.assertNotIn(b"\r", package.lf(package.PKG / "linux" / script))


if __name__ == "__main__":
    unittest.main()
