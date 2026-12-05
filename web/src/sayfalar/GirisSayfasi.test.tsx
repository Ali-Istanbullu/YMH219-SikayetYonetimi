import { afterEach, describe, expect, it, vi } from 'vitest'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { RouterProvider, createMemoryRouter } from 'react-router'
import { OturumSaglayici } from '../oturum/OturumBaglami'
import { GirisSayfasi } from './GirisSayfasi'

function ciz(fetchSahte: (adres: string) => Response) {
  vi.stubGlobal('fetch', vi.fn(async (adres: string) => fetchSahte(adres)))
  const yonlendirici = createMemoryRouter([
    { path: '/giris', element: <GirisSayfasi /> },
    { path: '/sikayetler', element: <h1>Şikayetlerim</h1> },
  ], { initialEntries: ['/giris'] })
  render(
    <QueryClientProvider client={new QueryClient()}>
      <OturumSaglayici><RouterProvider router={yonlendirici} /></OturumSaglayici>
    </QueryClientProvider>,
  )
}

const cevap = (govde: unknown, durum: number) =>
  new Response(JSON.stringify(govde), { status: durum, headers: { 'Content-Type': 'application/json' } })

describe('Giris sayfasi', () => {
  afterEach(() => vi.unstubAllGlobals())

  it('bos formda alan hatalarini gosterir, sunucuya gitmez', async () => {
    const istekler: string[] = []
    ciz((adres) => { istekler.push(adres); return cevap({}, 401) })
    await userEvent.click(await screen.findByRole('button', { name: 'Giriş yap' }))
    expect(await screen.findByText('E-posta boş olamaz.')).toBeInTheDocument()
    expect(screen.getByText('Şifre boş olamaz.')).toBeInTheDocument()
    expect(istekler.filter((a) => a.includes('/giris'))).toHaveLength(0)
  })

  it('sunucunun hata mesajini gosterir', async () => {
    ciz((adres) => adres.includes('/giris')
      ? cevap({ title: 'Giriş yapılamadı', detail: 'E-posta ya da şifre hatalı.' }, 401)
      : cevap({}, 401))
    await userEvent.type(await screen.findByLabelText('E-posta'), 'ali@ornek.com')
    await userEvent.type(screen.getByLabelText('Şifre'), 'Yanlis.123')
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))
    expect(await screen.findByText('E-posta ya da şifre hatalı.')).toBeInTheDocument()
  })

  it('basarili giriste sikayetlerim sayfasina gider', async () => {
    ciz((adres) => adres.includes('/giris')
      ? cevap({ erisimAnahtari: 'a', kullanici: { id: '1', adSoyad: 'Ali', eposta: 'ali@ornek.com', rol: 'Vatandas' } }, 200)
      : cevap({}, 401))
    await userEvent.type(await screen.findByLabelText('E-posta'), 'ali@ornek.com')
    await userEvent.type(screen.getByLabelText('Şifre'), 'Guclu.Sifre1')
    await userEvent.click(screen.getByRole('button', { name: 'Giriş yap' }))
    expect(await screen.findByRole('heading', { name: 'Şikayetlerim' })).toBeInTheDocument()
  })
})
