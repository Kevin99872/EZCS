// 全站文案與資料的唯一來源：改字、改題庫、加問答都在這裡
// 每段文字都有 zh / en 兩份，缺一個 TypeScript 就會報錯

export type Lang = 'zh' | 'en'
export type Text = Record<Lang, string>

export const REPO = 'https://github.com/Kevin99872/EZCS'
export const links = {
  repo: REPO,
  releases: `${REPO}/releases/latest`,
  issues: `${REPO}/issues`,
  pulls: `${REPO}/pulls`,
}

export const meta = {
  title: {
    zh: 'EZCS｜免費的程式考照練習軟體',
    en: 'EZCS | Free practice app for programming certification exams',
  },
  description: {
    zh: '在自己的電腦上練 TQC+、CPE、APCS 與電腦軟體設計檢定。支援 10 種程式語言，提交後實際執行並比對測資，可離線使用。Windows、macOS、Linux 免費下載。',
    en: 'Practise for TQC+, CPE, APCS and Taiwan’s software design skill tests on your own computer. Ten languages, real judging against test cases, works offline. Free for Windows, macOS and Linux.',
  },
}

/** 側欄的檔案樹；ext 是模仿副檔名的標籤，顏色在 styles.css 的 [data-ext] */
export const nav: { href: string; label: Text; ext: string }[] = [
  { href: '#home', ext: 'MD', label: { zh: '首頁', en: 'Home' } },
  { href: '#try', ext: 'JS', label: { zh: '試寫一題', en: 'Try a question' } },
  { href: '#guide', ext: 'MP4', label: { zh: '操作影片', en: 'Video guides' } },
  { href: '#features', ext: 'EXE', label: { zh: '功能', en: 'Features' } },
  { href: '#banks', ext: 'CSV', label: { zh: '題庫', en: 'Question banks' } },
  { href: '#install', ext: 'MSI', label: { zh: '安裝', en: 'Install' } },
  { href: '#source', ext: 'C#', label: { zh: '原始碼', en: 'Source' } },
  { href: '#faq', ext: 'MD', label: { zh: '常見問題', en: 'FAQ' } },
]

export const hero = {
  // 以詞組切開，換行時不會把一個詞拆成兩半
  title: {
    zh: ['考前，', '先在自己的', '電腦考一次'],
    en: ['Sit the exam ', 'on your own ', 'computer first'],
  },
  body: {
    zh: 'EZCS 是免費的桌面程式，用來準備 TQC+、CPE、APCS 和電腦軟體設計技能檢定。寫好程式按下提交，它會在你的電腦上實際執行，逐筆比對測資。',
    en: 'EZCS is a free desktop app for practising TQC+, CPE, APCS and Taiwan’s software design skill tests. Write your answer, press submit, and it runs your code on your machine against every test case.',
  },
  download: { zh: '下載', en: 'Download' },
  try: { zh: '試寫一題', en: 'Try a question' },
  pane: { zh: '作答畫面', en: 'Exam screen' },
  watch: { zh: '看操作影片', en: 'Watch the guides' },
  platforms: {
    zh: 'Windows、macOS、Linux 都有安裝檔，不用註冊帳號',
    en: 'Installers for Windows, macOS and Linux. No account needed',
  },
  videoLabel: {
    zh: 'EZCS 作答畫面：輸入程式、提交，判題結果顯示正確',
    en: 'EZCS exam screen: typing a solution, submitting it, and getting a correct verdict',
  },
  pause: { zh: '暫停動畫', en: 'Pause animation' },
  play: { zh: '播放動畫', en: 'Play animation' },
}

export const tryIt = {
  title: { zh: '先寫一題看看', en: 'Try one question here' },
  body: {
    zh: '這是原創題庫的第一題，下面的程式還差一點。改到五筆測資全部通過為止。',
    en: 'This is the first question in our original bank. The code below is almost right. Fix it until all five test cases pass.',
  },
  code: 'EZPY001',
  name: { zh: '攝氏轉華氏', en: 'Celsius to Fahrenheit' },
  statement: {
    zh: '給你一個整數攝氏溫度 C，請用 F = C × 9 / 5 + 32 換算成華氏溫度，並顯示到小數點後 1 位。',
    en: 'Given an integer temperature C in Celsius, convert it with F = C × 9 / 5 + 32 and print it to 1 decimal place.',
  },
  question: { zh: '題目', en: 'Question' },
  results: { zh: '測試結果', en: 'Test results' },
  next: { zh: '下載 EZCS，繼續練習', en: 'Download EZCS and keep going' },
  sampleIn: { zh: '範例輸入', en: 'Sample input' },
  sampleOut: { zh: '範例輸出', en: 'Sample output' },
  editor: { zh: '你的 JavaScript 程式', en: 'Your JavaScript' },
  starter: {
    zh: '// input 是讀到的文字，例如 "100"\nconst c = Number(input);\nconsole.log(c * 9 / 5 + 32);',
    en: '// input is the text that was read, e.g. "100"\nconst c = Number(input);\nconsole.log(c * 9 / 5 + 32);',
  },
  solution: {
    zh: '// toFixed(1) 會固定顯示 1 位小數\nconst c = Number(input);\nconsole.log((c * 9 / 5 + 32).toFixed(1));',
    en: '// toFixed(1) always prints 1 decimal place\nconst c = Number(input);\nconsole.log((c * 9 / 5 + 32).toFixed(1));',
  },
  submit: { zh: '提交答案', en: 'Submit' },
  running: { zh: '判題中', en: 'Judging' },
  reset: { zh: '還原程式', en: 'Reset code' },
  reveal: { zh: '看解答', en: 'Show solution' },
  caseLabel: { zh: '測資', en: 'Test case' },
  idle: { zh: '尚未提交', en: 'Not submitted yet' },
  correct: { zh: '判題結果：正確', en: 'Result: correct' },
  wrong: { zh: '判題結果：錯誤', en: 'Result: wrong' },
  passed: { zh: '通過', en: 'passed' },
  failed: { zh: '未通過', en: 'failed' },
  input: { zh: '輸入', en: 'Input' },
  expected: { zh: '預期', en: 'Expected' },
  actual: { zh: '實際', en: 'Actual' },
  empty: { zh: '（沒有輸出）', en: '(no output)' },
  timeout: { zh: '執行超過 2 秒，已中止', en: 'Stopped after running for 2 seconds' },
  note: {
    zh: '這一題用瀏覽器執行 JavaScript，程式不會上傳。桌面版支援 10 種語言，並使用你電腦上的編譯器。',
    en: 'This demo runs JavaScript in your browser and uploads nothing. The desktop app supports ten languages and uses the compilers on your computer.',
  },
  cases: [
    { input: '100', expected: '212.0' },
    { input: '37', expected: '98.6' },
    { input: '-40', expected: '-40.0' },
    { input: '0', expected: '32.0' },
    { input: '25', expected: '77.0' },
  ],
}

export type GuideId = 'import' | 'exam' | 'ai' | 'themes'
export const guide = {
  title: { zh: '操作影片', en: 'Video guides' },
  body: {
    zh: '四段短片，全部錄自 2.1.0 版程式。影片沒有聲音，步驟寫在字幕裡。',
    en: 'Four short clips recorded from the real app, version 2.1.0. They are silent; the captions explain each step.',
  },
  chapters: { zh: '跳到這一步', en: 'Jump to a step' },
  items: [
    {
      id: 'import',
      title: { zh: '匯入第一份題庫', en: 'Import your first bank' },
      body: {
        zh: '程式剛裝好時沒有題目。貼上題庫的 CSV 連結就能載入。',
        en: 'A fresh install has no questions. Paste a bank’s CSV link to load it.',
      },
    },
    {
      id: 'exam',
      title: { zh: '完成一場模擬考', en: 'Take a mock exam' },
      body: {
        zh: '設定題數與時間，作答、試跑、提交，最後看成績。',
        en: 'Set the length and time, answer, run, submit, then review your score.',
      },
    },
    {
      id: 'ai',
      title: { zh: '請 AI 助教看程式', en: 'Ask the AI tutor' },
      body: {
        zh: '在成績頁問它哪裡錯了。影片使用本機的 Ollama 模型。',
        en: 'Ask what went wrong from the results page. This clip uses a local Ollama model.',
      },
      note: {
        zh: '回覆內容未經修改。錄影前已先載入模型，第一次提問通常要等比較久，速度也會因電腦而異。',
        en: 'The reply is unedited. The model was loaded before recording; your first question usually takes longer, and speed depends on your computer.',
      },
    },
    {
      id: 'themes',
      title: { zh: '換主題與字級', en: 'Change theme and text size' },
      body: {
        zh: '在樣式頁挑選主題、調整字體大小，點了就會套用。',
        en: 'Pick a theme and adjust the font size on the Style page. Changes apply right away.',
      },
    },
  ] as { id: GuideId; title: Text; body: Text; note?: Text }[],
}

export const features = {
  judge: {
    title: { zh: '真的執行你的程式', en: 'It really runs your code' },
    body: {
      zh: '提交後，程式會用你電腦上的編譯器或直譯器執行，再把輸出和每一筆測資比對。答錯時會列出輸入、預期輸出和實際輸出。',
      en: 'When you submit, your code runs with the compilers and interpreters on your computer, and its output is compared with every test case. If it fails, you see the input, the expected output and what you printed.',
    },
    langTitle: { zh: '支援 10 種語言', en: 'Ten languages' },
    autoKey: { zh: '可在設定頁自動安裝', en: 'Can be installed from Settings' },
    manualKey: { zh: '需自行安裝', en: 'Install it yourself' },
  },
  offline: {
    title: { zh: '匯入後就不用連網', en: 'No internet needed after import' },
    body: {
      zh: '題庫和作答紀錄都存在你的電腦，沒有帳號，也不會上傳。只有從網址載入題庫、下載模型、檢查新版本或使用雲端 AI 時才會連線。',
      en: 'Question banks and your answers stay on your computer. There is no account and nothing is uploaded. It goes online only to load a bank from a URL, download a model, check for updates or use a cloud AI service.',
    },
    pane: { zh: '已載入題庫', en: 'Loaded Banks' },
    alt: { zh: '已載入題庫頁面，顯示題數、作答數與正確率', en: 'Loaded Banks page showing question count, attempts and accuracy' },
  },
  ai: {
    title: { zh: '答錯了，就問助教', en: 'Stuck? Ask the tutor' },
    body: {
      zh: 'AI 助教知道題目、你的程式和判題輸出。可以用 Ollama 在本機免費執行，也可以填入 OpenAI、Claude 或其他相容服務的 API Key。',
      en: 'The AI tutor can see the question, your code and the judge output. Run it free on your own machine with Ollama, or add an API key for OpenAI, Claude or a compatible service.',
    },
    pane: { zh: '本機 AI', en: 'Local AI' },
    alt: { zh: '本機 AI 頁面，可以下載與管理模型', en: 'Local AI page for downloading and managing models' },
  },
}

export const languages: { name: string; auto: boolean }[] = [
  { name: 'Python', auto: true },
  { name: 'C++', auto: true },
  { name: 'C#', auto: true },
  { name: 'Java', auto: true },
  { name: 'C', auto: false },
  { name: 'JavaScript', auto: false },
  { name: 'Go', auto: false },
  { name: 'Rust', auto: false },
  { name: 'Ruby', auto: false },
  { name: 'PHP', auto: false },
]

export const banksText = {
  title: { zh: '14 份題庫，1,307 題', en: '14 banks, 1,307 questions' },
  body: {
    zh: '複製連結，貼到程式「匯入」頁的「表單匯入」，按「從網址載入」，確認後再按「匯入 / 更新」。',
    en: 'Copy a link, paste it under Import → Spreadsheet Import in the app, press Load from URL, then Import / Update.',
  },
  bank: { zh: '題庫', en: 'Bank' },
  count: { zh: '題數', en: 'Questions' },
  actions: { zh: '取得題庫', en: 'Get it' },
  copy: { zh: '複製連結', en: 'Copy link' },
  copied: { zh: '已複製', en: 'Copied' },
  copyFailed: { zh: '無法複製，請改用下載', en: 'Could not copy. Use Download instead' },
  file: { zh: '下載 CSV', en: 'Download CSV' },
  browse: { zh: '瀏覽題目', en: 'Browse' },
  scale: { zh: '題庫名稱下面的短線，每 10 題一段。', en: 'Each mark under a bank’s name is about 10 questions.' },
  own: {
    zh: '你也可以用 CSV、XLS 或 XLSX 匯入自己的題目，匯入頁提供範本。',
    en: 'You can also import your own questions from CSV, XLS or XLSX. The Import page has a template.',
  },
  disclaimer: {
    zh: 'TQC+、CPE、APCS、ICPC 等名稱屬於各主辦單位，本專案與它們沒有隸屬關係。',
    en: 'TQC+, CPE, APCS, ICPC and other names belong to their organisers. This project is not affiliated with them.',
  },
}

/** dir / file 對應 repo 內的資料夾與 CSV；題數由 scripts/check-content.mjs 與實際 CSV 核對 */
export const banks: { name: Text; count: number; dir: string; file: string }[] = [
  { name: { zh: 'CPE 大學程式能力檢定', en: 'CPE' }, count: 500, dir: 'CPE-problem-list', file: 'CPE-problems.csv' },
  { name: { zh: 'ICPC 程式競賽', en: 'ICPC World Finals Selection' }, count: 105, dir: 'ICPC-problem-list', file: 'ICPC-problems.csv' },
  { name: { zh: '工科技藝競賽 電腦軟體設計', en: 'Skills Competition, Software Design' }, count: 114, dir: 'Skills-Contest-problem-list', file: 'Skills-Contest-problems.csv' },
  { name: { zh: 'TQC+ Python', en: 'TQC+ Python' }, count: 90, dir: 'TQC-problem-list', file: 'TQC-problems.csv' },
  { name: { zh: 'TQC+ C#', en: 'TQC+ C#' }, count: 60, dir: 'TQC-CSharp-problem-list', file: 'TQC-CSharp-problems.csv' },
  { name: { zh: 'TQC+ Java', en: 'TQC+ Java' }, count: 54, dir: 'TQC-Java-problem-list', file: 'TQC-Java-problems.csv' },
  { name: { zh: 'APCS 觀念題', en: 'APCS Concepts' }, count: 57, dir: 'APCS-concept-problem-list', file: 'APCS-concept-problems.csv' },
  { name: { zh: 'APCS 實作題', en: 'APCS Implementation' }, count: 52, dir: 'APCS-implementation-problem-list', file: 'APCS-implementation-problems.csv' },
  { name: { zh: '電腦軟體設計 丙級', en: 'Software Design, Class C' }, count: 55, dir: 'SWD-C-problem-list', file: 'SWD-C-problems.csv' },
  { name: { zh: '電腦軟體設計 乙級', en: 'Software Design, Class B' }, count: 20, dir: 'SWD-B-problem-list', file: 'SWD-B-problems.csv' },
  { name: { zh: 'EZCS 原創 Python 基礎', en: 'EZCS Original: Python Basics' }, count: 50, dir: 'EZCS-Original-Python-problem-list', file: 'EZCS-Original-Python-problems.csv' },
  { name: { zh: 'EZCS 原創 演算法', en: 'EZCS Original: Algorithms' }, count: 50, dir: 'EZCS-Original-Algorithms-problem-list', file: 'EZCS-Original-Algorithms-problems.csv' },
  { name: { zh: 'EZCS 原創 資料結構', en: 'EZCS Original: Data Structures' }, count: 50, dir: 'EZCS-Original-DataStructures-problem-list', file: 'EZCS-Original-DataStructures-problems.csv' },
  { name: { zh: 'EZCS 原創 字串與數學', en: 'EZCS Original: Strings & Math' }, count: 50, dir: 'EZCS-Original-StringsMath-problem-list', file: 'EZCS-Original-StringsMath-problems.csv' },
]

export type Os = 'windows' | 'macos' | 'linux'
/** match 用來從 GitHub Release 的檔案清單找出對應檔案 */
export const install = {
  title: { zh: '安裝', en: 'Install' },
  body: {
    zh: '安裝檔已包含執行環境，不用另外裝 .NET。升級或移除程式都不會刪掉作答紀錄。',
    en: 'Installers include the runtime, so you don’t need .NET. Upgrading or uninstalling keeps your answers.',
  },
  osLabel: { zh: '作業系統', en: 'Operating system' },
  checksum: { zh: '核對檔案用的 SHA256SUMS.txt', en: 'SHA256SUMS.txt for verifying downloads' },
  allFiles: { zh: '所有版本與檔案', en: 'All versions and files' },
  os: [
    {
      id: 'windows',
      name: 'Windows',
      requires: { zh: 'Windows 10 或 11，64 位元', en: 'Windows 10 or 11, 64-bit' },
      files: [
        { match: 'windows-x64.msi', label: { zh: '安裝檔 (.msi)', en: 'Installer (.msi)' } },
        { match: 'windows-x64-portable.zip', label: { zh: '免安裝版 (.zip)', en: 'Portable (.zip)' } },
      ],
      steps: {
        zh: ['下載 .msi 並開啟。', '依照精靈完成安裝，不需要系統管理員權限。'],
        en: ['Download the .msi and open it.', 'Follow the wizard. No admin rights are needed.'],
      },
    },
    {
      id: 'macos',
      name: 'macOS',
      requires: { zh: 'Apple 晶片或 Intel', en: 'Apple silicon or Intel' },
      files: [
        { match: 'macos-arm64.dmg', label: { zh: 'Apple 晶片 (.dmg)', en: 'Apple silicon (.dmg)' } },
        { match: 'macos-x64.dmg', label: { zh: 'Intel (.dmg)', en: 'Intel (.dmg)' } },
      ],
      steps: {
        zh: [
          '開啟 .dmg，把 EZCS 拖到「應用程式」。',
          '第一次開啟會被 macOS 擋下，因為 App 沒有經過 Apple 公證。',
          '到「系統設定 → 隱私權與安全性」，按「強制打開」。',
        ],
        en: [
          'Open the .dmg and drag EZCS to Applications.',
          'macOS blocks the first launch because the app is not notarized by Apple.',
          'Go to System Settings → Privacy & Security and click Open Anyway.',
        ],
      },
    },
    {
      id: 'linux',
      name: 'Linux',
      requires: { zh: '64 位元 (x64)', en: '64-bit (x64)' },
      files: [
        { match: 'amd64.deb', label: { zh: 'Debian、Ubuntu (.deb)', en: 'Debian, Ubuntu (.deb)' } },
        { match: 'linux-x64.tar.gz', label: { zh: '其他發行版 (.tar.gz)', en: 'Other distributions (.tar.gz)' } },
      ],
      steps: {
        zh: ['Debian、Ubuntu：在下載資料夾執行下面的指令。', '其他發行版：解壓縮後執行 ./install.sh，會安裝到 ~/.local。'],
        en: ['Debian, Ubuntu: run the command below in your downloads folder.', 'Other distributions: extract the archive and run ./install.sh. It installs to ~/.local.'],
      },
      command: 'sudo apt install ./{deb}',
    },
  ] as {
    id: Os
    name: string
    requires: Text
    files: { match: string; label: Text }[]
    steps: Record<Lang, string[]>
    command?: string
  }[],
}

export const source = {
  title: { zh: '原始碼都在 GitHub', en: 'The source is on GitHub' },
  body: {
    zh: 'EZCS 用 C#、Avalonia 和 SQLite 寫成。想改功能、補題目或回報問題，都可以直接參與。',
    en: 'EZCS is written in C# with Avalonia and SQLite. Change a feature, add questions or report a problem.',
  },
  build: { zh: '從原始碼執行（需要 .NET 10 SDK）', en: 'Run from source (needs the .NET 10 SDK)' },
  commands: 'git clone https://github.com/Kevin99872/EZCS.git\ncd EZCS/desktop/B3\ndotnet run',
  terminal: { zh: '終端機', en: 'Terminal' },
  copy: { zh: '複製指令', en: 'Copy commands' },
  actions: [
    { href: links.repo, label: { zh: '看原始碼', en: 'View the source' }, note: { zh: '程式、題庫與打包腳本', en: 'App, question banks and packaging scripts' } },
    { href: links.issues, label: { zh: '回報問題', en: 'Report a problem' }, note: { zh: '程式錯誤、題目錯字、功能建議', en: 'Bugs, typos in questions, feature ideas' } },
    { href: links.pulls, label: { zh: '送出修改', en: 'Send a change' }, note: { zh: 'Pull Request 會自動執行測試', en: 'Tests run on every pull request' } },
  ] as { href: string; label: Text; note: Text }[],
  // 與根目錄的 LICENSE、LICENSE-QUESTION-BANKS.md 一致
  license: {
    zh: '程式碼採用 MIT 授權，是開源軟體。EZCS 原創題庫採用 MIT-NC，不得作商業用途。其他題庫不在這兩種授權範圍內。',
    en: 'The code is open source under the MIT licence. The EZCS Original banks use MIT-NC, which does not allow commercial use. The other banks are not covered by either licence.',
  },
}

export const faq = {
  title: { zh: '常見問題', en: 'Questions' },
  items: [
    {
      q: { zh: '要付費嗎？', en: 'Does it cost anything?' },
      a: {
        zh: '不用。程式和題庫都可以免費下載。如果選擇用 OpenAI 或 Claude 當助教，費用由該服務向你收取。',
        en: 'No. The app and the banks are free to download. If you use OpenAI or Claude as the tutor, that service bills you.',
      },
    },
    {
      q: { zh: '打開後為什麼沒有題目？', en: 'Why are there no questions when I open it?' },
      a: {
        zh: '程式不附題庫，要自己匯入。從上面的題庫清單複製連結，貼到「匯入」頁就可以。',
        en: 'The app ships without banks. Copy a link from the list above and paste it on the Import page.',
      },
    },
    {
      q: { zh: '試跑時說找不到編譯器怎麼辦？', en: 'It says a compiler is missing. What do I do?' },
      a: {
        zh: '到「設定 → 資料管理 → 執行環境」。Python、C++、.NET 和 Java 可以按「自動安裝」，其他語言請先自行安裝，再填入路徑。',
        en: 'Go to Settings → Data Management → Runtime Environment. Use Auto Install for Python, C++, .NET and Java. Install other languages yourself, then set their path there.',
      },
    },
    {
      q: { zh: 'AI 助教一定要連網嗎？', en: 'Does the AI tutor need the internet?' },
      a: {
        zh: '用 Ollama 的話，下載模型後就能離線使用。用雲端服務時，題目、你的程式和判題輸出會傳給你設定的服務。',
        en: 'With Ollama, it works offline once the model is downloaded. With a cloud service, the question, your code and the judge output are sent to the service you set up.',
      },
    },
    {
      q: { zh: '換電腦時，作答紀錄可以帶走嗎？', en: 'Can I move my answers to another computer?' },
      a: {
        zh: '可以。在「設定 → 資料管理」備份，再到新電腦還原，題庫和作答紀錄都會保留。',
        en: 'Yes. Back up under Settings → Data Management and restore on the new computer. Banks and answers both come along.',
      },
    },
  ] as { q: Text; a: Text }[],
}

export const ui = {
  skip: { zh: '跳到主要內容', en: 'Skip to content' },
  home: { zh: 'EZCS 首頁', en: 'EZCS home' },
  navLabel: { zh: '主選單', en: 'Main' },
  switchTo: { zh: 'English', en: '繁體中文' },
  copied: { zh: '已複製', en: 'Copied' },
  free: { zh: '免費，不用註冊帳號', en: 'Free, no account needed' },
  downloadFor: { zh: '下載 {os} 版', en: 'Download for {os}' },
  // 手機與平板不能安裝，改說明這是電腦程式
  downloadDesktop: { zh: '下載電腦版', en: 'Get the desktop app' },
  footer: { zh: '獻給寧願動手練習的人。', en: 'Made for people who would rather practise.' },
}
