import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";
import basicSsl from "@vitejs/plugin-basic-ssl";

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), basicSsl()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      "/api": {
        target: "https://localhost:7233",
        changeOrigin: false,
        secure: false,
      },
      "/signin-google": {
        target: "https://localhost:7233",
        changeOrigin: false,
        secure: false,
      },
      "/signin-microsoft": {
        target: "https://localhost:7233",
        changeOrigin: false,
        secure: false,
      },
    },
  },
});
