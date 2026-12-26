import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

const backendTarget = process.env.VITE_API_PROXY_TARGET || 'https://localhost:7062'
const frigateTarget = process.env.VITE_FRIGATE_PROXY_TARGET || 'http://localhost:5050'

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      ...Object.fromEntries(
        ['/auth', '/lab', '/camera', '/entryLog', '/visitor', '/dashboardAccount', '/registrationRequest', '/warning']
          .map(path => [path, { target: backendTarget, changeOrigin: true, secure: false }]),
      ),
      '/frigate': {
        target: frigateTarget,
        changeOrigin: true,
        ws: true,
        rewrite: path => path.replace(/^\/frigate/, ''),
      },
    },
  },
})
