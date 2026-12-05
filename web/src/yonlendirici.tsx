// Sayfa adresleri. Mail baglantilari API'deki adreslerle ayni olmali: /eposta-dogrula, /sifre-belirle.
// Sayfalar ihtiyac olunca yuklenir (lazy): ilk acilista butun sayfalarin kodu inmez.
import { Navigate, createBrowserRouter, type RouteObject } from 'react-router'
import { KorumaliAlan } from './bilesenler/KorumaliAlan'
import { Yerlesim } from './bilesenler/Yerlesim'

export const sayfalar: RouteObject[] = [
  {
    element: <Yerlesim />,
    children: [
      { path: '/giris', lazy: async () => ({ Component: (await import('./sayfalar/GirisSayfasi')).GirisSayfasi }) },
      { path: '/kayit', lazy: async () => ({ Component: (await import('./sayfalar/KayitSayfasi')).KayitSayfasi }) },
      { path: '/eposta-dogrula', lazy: async () => ({ Component: (await import('./sayfalar/EpostaDogrulamaSayfasi')).EpostaDogrulamaSayfasi }) },
      { path: '/sifremi-unuttum', lazy: async () => ({ Component: (await import('./sayfalar/SifremiUnuttumSayfasi')).SifremiUnuttumSayfasi }) },
      { path: '/sifre-belirle', lazy: async () => ({ Component: (await import('./sayfalar/SifreBelirlemeSayfasi')).SifreBelirlemeSayfasi }) },
      {
        element: <KorumaliAlan />,
        children: [
          { path: '/', element: <Navigate to="/sikayetler" replace /> },
          { path: '/sikayetler', lazy: async () => ({ Component: (await import('./sayfalar/SikayetlerimSayfasi')).SikayetlerimSayfasi }) },
          { path: '/sikayetler/yeni', lazy: async () => ({ Component: (await import('./sayfalar/YeniSikayetSayfasi')).YeniSikayetSayfasi }) },
          { path: '/sikayetler/:id', lazy: async () => ({ Component: (await import('./sayfalar/SikayetDetaySayfasi')).SikayetDetaySayfasi }) },
        ],
      },
      { path: '*', lazy: async () => ({ Component: (await import('./sayfalar/BulunamadiSayfasi')).BulunamadiSayfasi }) },
    ],
  },
]

export const yonlendirici = createBrowserRouter(sayfalar)
