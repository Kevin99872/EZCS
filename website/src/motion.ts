import { useEffect, useState, type CSSProperties } from 'react'

export const reducedMotion = () => matchMedia('(prefers-reduced-motion: reduce)').matches

/** 依序進場的順位，motion.css 用 --i 計算延遲 */
export const order = (index: number) => ({ '--i': index }) as CSSProperties

/**
 * 捲動進場：只把還在畫面下方的 [data-reveal] 設為等待，捲到時再顯示。
 * 狀態由這裡加上而不寫在 HTML，因此沒有 JavaScript 時內容照常可見。
 */
export function useReveal() {
  useEffect(() => {
    if (reducedMotion()) return
    const observer = new IntersectionObserver(
      (entries) => {
        for (const { target, isIntersecting } of entries) {
          if (!isIntersecting) continue
          target.setAttribute('data-motion', 'in')
          observer.unobserve(target)
        }
      },
      // 上方不設限：快速捲過或跳過的區塊也算已顯示
      { rootMargin: '1000000px 0px -12% 0px' },
    )
    const waiting = [...document.querySelectorAll('[data-reveal]')].filter((element) => element.getBoundingClientRect().top > innerHeight)
    for (const element of waiting) {
      element.setAttribute('data-motion', 'wait')
      observer.observe(element)
    }
    return () => {
      observer.disconnect()
      for (const element of waiting) element.removeAttribute('data-motion')
    }
  }, [])
}

/** 目前位於畫面中央的段落 id，供導覽列標示位置 */
export function useCurrentSection() {
  const [current, setCurrent] = useState('')
  useEffect(() => {
    const observer = new IntersectionObserver(
      (entries) => {
        for (const { target, isIntersecting } of entries)
          setCurrent((id) => (isIntersecting ? target.id : id === target.id ? '' : id))
      },
      { rootMargin: '-45% 0px -55% 0px' },
    )
    for (const section of document.querySelectorAll('main > section')) observer.observe(section)
    return () => observer.disconnect()
  }, [])
  return current
}
