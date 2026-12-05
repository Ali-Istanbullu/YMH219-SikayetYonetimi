// Form kurallari (Zod). Sunucudaki kurallarla AYNI (Application/Kimlik/SifreKurali, Sikayet sinirlari): kullanici
// hatasini gondermeden gorur. Son soz yine sunucunun; sunucunun alan hatalari da forma yazilir (sunucuHatalari.ts).
import { z } from 'zod'

export const SIFRE_EN_AZ = 8
export const BASLIK_EN_FAZLA = 200
export const METIN_EN_FAZLA = 5000
export const MESAJ_EN_FAZLA = 4000
export const EK_EN_FAZLA_BOYUT = 5 * 1024 * 1024
export const EK_EN_FAZLA_SAYI = 3
export const EK_TURLERI = ['image/jpeg', 'image/png', 'image/webp', 'application/pdf']

export const eposta = z.string().trim().min(1, 'E-posta boş olamaz.').max(256, 'E-posta en fazla 256 karakter olabilir.')
  .pipe(z.email('Geçerli bir e-posta adresi girin.'))

export const sifre = z.string()
  .min(SIFRE_EN_AZ, `Şifre en az ${SIFRE_EN_AZ} karakter olmalı.`)
  .max(128, 'Şifre en fazla 128 karakter olabilir.')
  .refine((s) => /\p{Lu}/u.test(s), 'Şifrede en az bir büyük harf olmalı.')
  .refine((s) => /\p{Ll}/u.test(s), 'Şifrede en az bir küçük harf olmalı.')
  .refine((s) => /\p{Nd}/u.test(s), 'Şifrede en az bir rakam olmalı.')
  .refine((s) => /[^\p{L}\p{Nd}]/u.test(s), 'Şifrede en az bir özel karakter olmalı (ör. ! . - _).')

export const adSoyad = z.string().trim().min(1, 'Ad soyad boş olamaz.').max(100, 'Ad soyad en fazla 100 karakter olabilir.')

export const baslik = z.string().trim().min(1, 'Başlık boş olamaz.').max(BASLIK_EN_FAZLA, `Başlık en fazla ${BASLIK_EN_FAZLA} karakter olabilir.`)

export const sikayetMetni = z.string().trim().min(1, 'Şikayet metni boş olamaz.')
  .max(METIN_EN_FAZLA, `Şikayet metni en fazla ${METIN_EN_FAZLA} karakter olabilir.`)

export const mesajMetni = z.string().trim().min(1, 'Mesaj boş olamaz.').max(MESAJ_EN_FAZLA, `Mesaj en fazla ${MESAJ_EN_FAZLA} karakter olabilir.`)

// Yeni sifre + tekrari (kayit ve sifre belirleme).
export const sifreTekrarli = z.object({ sifre, sifreTekrar: z.string() })
  .refine((d) => d.sifre === d.sifreTekrar, { message: 'Şifreler aynı değil.', path: ['sifreTekrar'] })

// Ek: tur ve boyut tarayicida da kontrol edilir (bosuna 5 MB yuklenmesin). Gercek kontrol sunucuda (dosya imzasi).
export function ekHatasi(dosya: File): string | null {
  if (!EK_TURLERI.includes(dosya.type)) return 'Sadece resim (JPEG, PNG, WebP) ve PDF dosyası eklenebilir.'
  if (dosya.size > EK_EN_FAZLA_BOYUT) return 'Dosya en fazla 5 MB olabilir.'
  return null
}
