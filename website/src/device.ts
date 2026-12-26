import { useEffect, useState } from 'react'
import type { Os } from './content/site'

type Device = { os: Os; mobile: boolean }

function detect(): Device {
  const agent = navigator.userAgent
  // iPhone 的 userAgent 也含有 Mac 字樣，要先排除手機與平板
  if (/Android|iPhone|iPad|iPod/i.test(agent)) return { os: 'windows', mobile: true }
  if (/Mac/i.test(agent)) return { os: 'macos', mobile: false }
  if (/Linux|X11/i.test(agent)) return { os: 'linux', mobile: false }
  return { os: 'windows', mobile: false }
}

/** 訪客的裝置；預先產生的 HTML 沒有這項資訊，載入後才會有值 */
export function useDevice() {
  const [device, setDevice] = useState<Device>()
  useEffect(() => setDevice(detect()), [])
  return device
}
