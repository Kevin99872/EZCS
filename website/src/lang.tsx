import { createContext, useContext } from 'react'
import type { Lang, Text } from './content/site'

export const LangContext = createContext<Lang>('zh')

/** 目前語言、取字函式，以及 public/ 檔案的相對路徑 (英文頁在 en/ 子資料夾) */
export function useLang() {
  const lang = useContext(LangContext)
  return {
    lang,
    t: (text: Text) => text[lang],
    file: (path: string) => (lang === 'en' ? '../' : './') + path,
  }
}
