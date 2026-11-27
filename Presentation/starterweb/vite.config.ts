import { defineConfig } from 'vite';
import plugin from '@vitejs/plugin-react';
import { Agent } from 'node:https';
import { getCACertificates } from 'node:tls';

const target = process.env.STARTER_API_URL ?? 'https://localhost:7024';

// https://vitejs.dev/config/
export default defineConfig({
    plugins: [plugin()],
    server: {
        port: 43121,
        strictPort: true,
        proxy: {
            '/api': {
                target,
                changeOrigin: true,
                agent: target.startsWith('https:') ? new Agent({ ca: [...getCACertificates('default'), ...getCACertificates('system')] }) : undefined,
            },
        },
    }
})
