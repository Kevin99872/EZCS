"""一鍵安裝腳本的單元測試 (stdlib unittest)。執行: python -m unittest discover -s scripts/setup -p "test_*.py"

winget / apt-get / brew 全部以替身取代，使用者 PATH 改寫到測試用的機碼；不會安裝任何軟體，也不會更動環境設定
"""
import hashlib
import os
import re
import shutil
import subprocess
import sys
import tempfile
import unittest
import zipfile
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parent.parent
PS1 = HERE / "install-languages.ps1"
SH = HERE / "install-languages.sh"
SERVICES = ROOT / "desktop" / "B3" / "Services"

WINDOWS = os.name == "nt"
GIT_BASH = Path(os.environ.get("ProgramFiles", "")) / "Git" / "bin" / "bash.exe"
BASH = (str(GIT_BASH) if GIT_BASH.is_file() else None) if WINDOWS else shutil.which("bash")   # 不用 PATH 上的 bash.exe，那是 WSL


class ConsistencyTests(unittest.TestCase):
    def test_compiler_download_matches_the_app(self):
        app = (SERVICES / "WinLibsInstaller.cs").read_text(encoding="utf-8-sig")
        script = PS1.read_text(encoding="utf-8-sig")
        for constant, variable in (("PinnedUrl", "WinLibsUrl"), ("PinnedSha256", "WinLibsSha256")):
            expected = re.search(rf'{constant} = "([^"]+)"', app).group(1)
            self.assertEqual(expected, re.search(rf"\${variable} = '([^']+)'", script).group(1))

    def test_both_scripts_cover_every_language_the_judge_supports(self):
        judge = (SERVICES / "CodeJudgeService.cs").read_text(encoding="utf-8-sig")
        languages = set(re.findall(r'^\s+"([^"]+)" => (?:Interpreted|await )', judge, re.M))
        self.assertGreaterEqual(len(languages), 10)
        self.assertEqual(languages, set(re.findall(r"@\{ Key = '\w+'; Name = '([^']+)'", PS1.read_text(encoding="utf-8-sig"))))
        name_of = re.search(r"name_of\(\) \{(.*?)\n\}", SH.read_text(encoding="utf-8"), re.S).group(1)
        self.assertEqual(languages, set(re.findall(r'echo "([^"]+)"', name_of)))

    def test_powershell_script_keeps_its_bom(self):
        self.assertTrue(PS1.read_bytes().startswith(b"\xef\xbb\xbf"), "Windows PowerShell 5.1 would misread the Chinese text")


@unittest.skipUnless(WINDOWS, "needs Windows PowerShell")
class PowerShellTests(unittest.TestCase):
    KEY = r"Software\EZCS-Setup-Test"

    def setUp(self):
        self.dir = Path(tempfile.mkdtemp(prefix="ezcs-test-"))
        self.addCleanup(shutil.rmtree, self.dir, True)
        source = PS1.read_text(encoding="utf-8-sig")
        self.source = source.replace("$UserEnvKey = 'Environment'", f"$UserEnvKey = '{self.KEY}'")
        self.assertNotEqual(source, self.source)

    def run_script(self, text, *args):
        script = self.dir / "script.ps1"
        script.write_text("﻿" + text, encoding="utf-8")
        # 模擬從 PowerShell 7 啟動：模組路徑指向別的版本，5.1 的部分內建指令會無法使用
        env = dict(os.environ, PSModulePath=str(self.dir))
        result = subprocess.run(["powershell.exe", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(script), *args],
                                capture_output=True, text=True, errors="replace", timeout=100, stdin=subprocess.DEVNULL, env=env)
        return result.returncode, result.stdout + result.stderr

    def run_functions(self, body):
        """只載入函式 (主流程之前的部分)，再執行 body"""
        functions, marker, _ = self.source.partition("# ---- 主流程 ----")
        self.assertTrue(marker)
        code, output = self.run_script(functions + body)
        self.assertEqual(0, code, output)
        return output.splitlines()

    def test_user_path_keeps_variables_and_has_no_duplicates(self):
        output = self.run_functions(rf"""
$key = [Microsoft.Win32.Registry]::CurrentUser.CreateSubKey('{self.KEY}')
try {{
    $key.SetValue('Path', '%SystemRoot%\one;C:\two\', 'ExpandString')
    Add-UserPath 'C:\three'
    Add-UserPath 'C:\TWO'
    Add-UserPath "$env:SystemRoot\one"
    Add-UserPath 'C:\zero' -First
    $key.GetValue('Path', '', 'DoNotExpandEnvironmentNames')
    $key.GetValueKind('Path')
}} finally {{ $key.Dispose(); [Microsoft.Win32.Registry]::CurrentUser.DeleteSubKey('{self.KEY}') }}
""")
        self.assertEqual([r"C:\zero;%SystemRoot%\one;C:\two\;C:\three", "ExpandString"], output)

    def test_a_single_match_on_path_counts_as_on_path(self):
        python = Path(sys.executable)
        language = f"@{{ Command = '{python.stem}'; Dirs = @('{python.parent}'); Files = @{{ 'main.py' = 'print(\"EZCS-OK\")' }}; Steps = @(, @('{{0}}', 'main.py')) }}"
        output = self.run_functions(f"""
$env:Path = '{python.parent}'
(Find-Language {language}).OnPath
$env:Path = "$env:SystemRoot\\System32"
$found = Find-Language {language}
$found.OnPath
$found.Exe
""")
        self.assertEqual(["True", "False", str(python)], output)

    def test_compiler_install_checks_the_hash_and_keeps_the_old_copy_on_failure(self):
        archive = self.dir / "gcc.zip"
        with zipfile.ZipFile(archive, "w") as z:
            z.writestr("mingw64/bin/g++.exe", "new")
        target = self.dir / "tools" / "winlibs"
        (target / "mingw64" / "bin").mkdir(parents=True)
        (target / "mingw64" / "bin" / "g++.exe").write_text("old")
        body = f"$WinLibsFreeBytes = 1\ntry {{ Install-WinLibs '{archive.as_uri()}' '%s' '{target}' }} catch {{ 'failed' }}"

        self.assertIn("failed", self.run_functions(body % ("0" * 64)))
        self.assertEqual("old", (target / "mingw64" / "bin" / "g++.exe").read_text())
        self.assertEqual(["winlibs"], os.listdir(target.parent))

        self.assertNotIn("failed", self.run_functions(body % hashlib.sha256(archive.read_bytes()).hexdigest()))
        self.assertEqual("new", (target / "mingw64" / "bin" / "g++.exe").read_text())
        self.assertEqual(["winlibs"], os.listdir(target.parent))

    def run_with_fake_winget(self, install, *args):
        """完整執行主流程：winget 換成函式 (優先於真正的 winget)，Ruby 換成不存在的指令"""
        tools = self.dir / "tools"
        tools.mkdir()
        log = self.dir / "winget.log"
        fake = f"""
$env:Path += ';{tools}'
function winget {{
    Add-Content -LiteralPath '{log}' -Value ($args -join ' ')
    {install}
}}
"""
        text = self.source.replace("$ErrorActionPreference = 'Stop'", "$ErrorActionPreference = 'Stop'\n" + fake, 1)
        text = text.replace("Command = 'ruby'", "Command = 'ezcs-fake-ruby'")
        code, output = self.run_script(text, "-Only", "ruby", *args)
        return code, output, log.read_text() if log.exists() else ""

    def test_installs_a_missing_language_and_verifies_it(self):
        tool = self.dir / "tools" / "ezcs-fake-ruby.cmd"
        code, output, log = self.run_with_fake_winget(f"Set-Content -LiteralPath '{tool}' -Value '@echo EZCS-OK'; cmd /c exit 0", "-Yes")
        self.assertEqual(0, code, output)
        self.assertEqual(1, log.count("install --id RubyInstallerTeam.Ruby.3.4 -e"))

    def test_a_failed_install_is_reported(self):
        code, output, log = self.run_with_fake_winget("cmd /c exit 5", "-Yes")
        self.assertEqual(1, code, output)
        self.assertIn("install --id", log)

    def test_nothing_is_installed_without_consent(self):
        for args in (["-Check"], ["-DryRun"], []):
            with self.subTest(args=args):
                shutil.rmtree(self.dir / "tools", True)
                code, output, log = self.run_with_fake_winget("cmd /c exit 0", *args)
                self.assertEqual("", log, output)
                self.assertEqual(0 if args == ["-DryRun"] else 1, code, output)


@unittest.skipUnless(BASH, "needs bash")
class ShellTests(unittest.TestCase):
    def setUp(self):
        self.dir = Path(tempfile.mkdtemp(prefix="ezcs-test-"))
        self.addCleanup(shutil.rmtree, self.dir, True)
        self.stub("id", "echo 1000")
        self.stub("sudo", 'exec "$@"')
        # 排在 PATH 最前面的壞掉版本，遮住這台機器上真正的 ruby / php
        self.stub("ruby", "exit 1")
        self.stub("php", "exit 1")

    def stub(self, name, body):
        path = self.dir / name
        path.write_text("#!/bin/sh\n" + body + "\n", encoding="utf-8", newline="\n")
        path.chmod(0o755)

    def run_script(self, *args, system="Linux", stdin="", lang="C"):
        self.stub("uname", f"echo {system}")
        script = self.dir / "install-languages.sh"
        script.write_text(SH.read_text(encoding="utf-8"), encoding="utf-8", newline="\n")
        command = 'cd "$1" && PATH="$PWD:/usr/bin:/bin" && shift && exec bash ./install-languages.sh "$@"'
        env = dict(os.environ, LC_ALL=lang)
        result = subprocess.run([BASH, "-c", command, "test", self.dir.as_posix(), *args], input=stdin.encode(),
                                capture_output=True, timeout=100, env=env)
        log = self.dir / "log"
        return result.returncode, (result.stdout + result.stderr).decode("utf-8", "replace"), log.read_text().splitlines() if log.exists() else []

    def fake_apt(self):
        """ruby 裝得起來，php 找不到套件"""
        self.stub("apt-get", 'echo "$*" >>log; case "$*" in *ruby) printf "#!/bin/sh\\necho EZCS-OK\\n" >ruby ;; *php-cli) exit 100 ;; esac')

    def test_one_failed_package_does_not_stop_the_others(self):
        self.fake_apt()
        code, output, log = self.run_script("--yes", "--only", "php,ruby")
        self.assertEqual(["update", "install -y php-cli", "install -y ruby"], log, output)
        self.assertEqual(1, code, output)
        self.assertIn("[OK] Ruby", output)
        self.assertRegex(output, r"Still not working: php\n")

    def test_success_and_second_run_installs_nothing(self):
        self.fake_apt()
        self.assertEqual(0, self.run_script("--only=ruby", stdin="y\n")[0])
        code, output, log = self.run_script("--yes", "--only", "ruby")
        self.assertEqual(0, code, output)
        self.assertEqual(2, len(log), log)

    def test_nothing_is_installed_without_consent(self):
        self.fake_apt()
        for args, stdin, expected in ((["--check"], "", 1), (["--dry-run"], "", 0), ([], "n\n", 1), ([], "", 1)):
            with self.subTest(args=args, stdin=stdin):
                code, output, log = self.run_script("--only", "ruby", *args, stdin=stdin)
                self.assertEqual((expected, []), (code, log), output)

    def test_c_and_cpp_share_one_macos_install(self):
        self.stub("brew", 'echo "brew $*" >>log')
        self.stub("xcode-select", 'case "$1" in -p) exit 1 ;; esac; echo "xcode $*" >>log')
        self.stub("gcc", "exit 1")
        self.stub("g++", "exit 1")
        code, output, log = self.run_script("--yes", "--only", "c,cpp,php", system="Darwin")
        self.assertEqual(["xcode --install", "brew install php"], log, output)
        self.assertEqual(1, code)

    def test_bad_arguments_and_unsupported_systems_are_rejected(self):
        for args in (["--nope"], ["--only"], ["--only", "cobol"], ["--only", ","]):
            with self.subTest(args=args):
                self.assertEqual(2, self.run_script(*args)[0])
        self.assertEqual(2, self.run_script("--check", system="MINGW64_NT")[0])

    def test_messages_follow_the_system_language(self):
        self.assertIn("無法使用", self.run_script("--check", "--only", "ruby", lang="zh_TW.UTF-8")[1])


if __name__ == "__main__":
    unittest.main()
