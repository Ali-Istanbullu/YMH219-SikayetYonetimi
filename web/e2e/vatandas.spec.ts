import { expect, test, type Page } from '@playwright/test'
import { baglantiBekle } from './posta'

const SIFRE = 'Guclu.Sifre1'

function yeniEposta(): string {
  return `e2e-${Date.now()}-${Math.floor(Math.random() * 1e6)}@e2e.test`
}

async function kayitOlVeDogrula(sayfa: Page, eposta: string) {
  await sayfa.goto('/kayit')
  await sayfa.getByLabel('Ad soyad').fill('Ayşe Yılmaz')
  await sayfa.getByLabel('E-posta').fill(eposta)
  await sayfa.getByLabel('Şifre', { exact: true }).fill(SIFRE)
  await sayfa.getByLabel('Şifre (tekrar)').fill(SIFRE)
  await sayfa.getByRole('button', { name: 'Hesap oluştur' }).click()
  await expect(sayfa.getByText('E-postanızı kontrol edin')).toBeVisible()

  const baglanti = await baglantiBekle(eposta, 'doğrulayın')
  await sayfa.goto(baglanti)
  await expect(sayfa.getByText('E-posta adresiniz doğrulandı.')).toBeVisible()
}

async function girisYap(sayfa: Page, eposta: string) {
  await sayfa.goto('/giris')
  await sayfa.getByLabel('E-posta').fill(eposta)
  await sayfa.getByLabel('Şifre').fill(SIFRE)
  await sayfa.getByRole('button', { name: 'Giriş yap' }).click()
  await expect(sayfa.getByRole('heading', { name: 'Şikayetlerim' })).toBeVisible()
}

test('kayıt, doğrulama, giriş, yapay zekâsız şikayet, ek ve liste', async ({ page: sayfa }) => {
  const eposta = yeniEposta()
  await kayitOlVeDogrula(sayfa, eposta)
  await girisYap(sayfa, eposta)
  await expect(sayfa.getByText('Henüz şikayetiniz yok.')).toBeVisible()

  await sayfa.getByRole('link', { name: 'Yeni şikayet' }).first().click()
  await sayfa.getByLabel('Başlık').fill('Kargo gecikti')
  await sayfa.getByLabel('Şikayetiniz').fill('Siparişim bir haftadır gelmedi, telefonum 0532 123 45 67.')

  // Yapay zeka kapali (gelistirme ayari "Yok"): uyari cikar, hak dusmez, sikayet yapay zekasiz gonderilir.
  await sayfa.getByRole('button', { name: /Yapay zekâ ile düzenle/ }).click()
  await expect(sayfa.getByText(/Yapay zekâ şu anda kullanılamıyor/)).toBeVisible()
  await sayfa.getByRole('button', { name: 'Yapay zekâsız gönder' }).click()

  await expect(sayfa.getByText('Şikayetiniz alındı.')).toBeVisible()
  await expect(sayfa.getByRole('heading', { name: 'Kargo gecikti' })).toBeVisible()
  await expect(sayfa.getByText('İnceleniyor')).toBeVisible()

  // Ek: gercek PNG imzasi.
  const png = Buffer.from([0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a, 1, 2, 3, 4])
  await sayfa.getByTestId('ek-secici').setInputFiles({ name: 'fatura.png', mimeType: 'image/png', buffer: png })
  await expect(sayfa.getByText('fatura.png')).toBeVisible()

  // Mesaj (yonlendirilmemis sikayete vatandas yazabilir).
  await sayfa.getByLabel('Mesajınız').fill('Ek olarak faturayı yükledim.')
  await sayfa.getByRole('button', { name: 'Gönder' }).click()
  await expect(sayfa.getByText('Ek olarak faturayı yükledim.')).toBeVisible()

  await sayfa.getByRole('link', { name: '← Şikayetlerim' }).click()
  await expect(sayfa.getByText('Kargo gecikti')).toBeVisible()
})

test('sayfa yenilenince oturum korunur, çıkışta biter', async ({ page: sayfa }) => {
  const eposta = yeniEposta()
  await kayitOlVeDogrula(sayfa, eposta)
  await girisYap(sayfa, eposta)

  // Erisim anahtari bellekte; yenilemede kaybolur, HttpOnly cerezdeki yenileme anahtariyla geri gelir.
  await sayfa.reload()
  await expect(sayfa.getByRole('heading', { name: 'Şikayetlerim' })).toBeVisible()

  await sayfa.getByRole('button', { name: 'Çıkış' }).click()
  await expect(sayfa.getByRole('heading', { name: 'Giriş yap' })).toBeVisible()
  await sayfa.goto('/sikayetler')
  await expect(sayfa.getByRole('heading', { name: 'Giriş yap' })).toBeVisible()
})

test('giriş gerektiren sayfa giriş sayfasına yönlendirir, sonra geri döner', async ({ page: sayfa }) => {
  const eposta = yeniEposta()
  await kayitOlVeDogrula(sayfa, eposta)
  await sayfa.goto('/sikayetler/yeni')
  await expect(sayfa.getByRole('heading', { name: 'Giriş yap' })).toBeVisible()
  await sayfa.getByLabel('E-posta').fill(eposta)
  await sayfa.getByLabel('Şifre').fill(SIFRE)
  await sayfa.getByRole('button', { name: 'Giriş yap' }).click()
  await expect(sayfa.getByRole('heading', { name: 'Yeni şikayet' })).toBeVisible()
})

test('yanlış şifre ve zayıf şifre Türkçe hata gösterir', async ({ page: sayfa }) => {
  await sayfa.goto('/giris')
  await sayfa.getByLabel('E-posta').fill(yeniEposta())
  await sayfa.getByLabel('Şifre').fill('Yanlis.Sifre1')
  await sayfa.getByRole('button', { name: 'Giriş yap' }).click()
  await expect(sayfa.getByText('E-posta ya da şifre hatalı.')).toBeVisible()

  await sayfa.goto('/kayit')
  await sayfa.getByLabel('Şifre', { exact: true }).fill('zayif')
  await sayfa.getByRole('button', { name: 'Hesap oluştur' }).click()
  await expect(sayfa.getByText('Şifre en az 8 karakter olmalı.')).toBeVisible()
})
