import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

// base 用相對路徑：同一份建置結果在 github.io/EZCS/ 子路徑與自訂網域根目錄都能用
export default defineConfig({
  base: './',
  plugins: [react()],
  build: { assetsInlineLimit: 0 },
})
