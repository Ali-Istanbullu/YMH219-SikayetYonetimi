// Web uygulamasinin giris noktasi: tema, sunucu verisi onbellegi, oturum, sayfalar.
import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import { CssBaseline, ThemeProvider } from '@mui/material'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider } from 'react-router/dom'
import { ApiHatasi } from './api/istemci'
import { OturumSaglayici } from './oturum/OturumBaglami'
import { tema } from './tema/tema'
import { yonlendirici } from './yonlendirici'

const sorgular = new QueryClient({
  defaultOptions: {
    queries: {
      // 4xx tekrar denenmez (yetki/bulunamadi tekrar denenince duzelmez); ag/sunucu hatasi bir kez daha denenir.
      retry: (deneme, hata) => !(hata instanceof ApiHatasi && hata.durum >= 400 && hata.durum < 500) && deneme < 1,
      refetchOnWindowFocus: false,   // Ali karari: durum "sayfa acilinca" guncellenir, sekmeye donunce degil
    },
  },
})

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <ThemeProvider theme={tema} defaultMode="system">
      <CssBaseline enableColorScheme />
      <QueryClientProvider client={sorgular}>
        <OturumSaglayici>
          <RouterProvider router={yonlendirici} />
        </OturumSaglayici>
      </QueryClientProvider>
    </ThemeProvider>
  </StrictMode>,
)
