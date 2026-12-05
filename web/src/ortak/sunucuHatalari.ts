// Sunucunun 400 cevabindaki alan hatalarini (ornek: { "Sifre": ["..."] }) React Hook Form alanlarina yazar.
// Sunucudaki alan adi C# bicimi (Sifre); formdaki ad kucuk harfle baslar (sifre). Esi olmayan hatalar genel mesaja.
import type { FieldValues, Path, UseFormSetError } from 'react-hook-form'
import { ApiHatasi } from '../api/istemci'

export function sunucuHatalariniYaz<T extends FieldValues>(hata: unknown, alanlar: readonly Path<T>[], setError: UseFormSetError<T>,
  esleme: Partial<Record<string, Path<T>>> = {}): string | null {
  if (!(hata instanceof ApiHatasi)) return 'Beklenmeyen bir hata oluştu.'
  const kalan: string[] = []
  for (const [sunucuAdi, mesajlar] of Object.entries(hata.alanHatalari)) {
    const formAdi = esleme[sunucuAdi] ?? (sunucuAdi.charAt(0).toLowerCase() + sunucuAdi.slice(1)) as Path<T>
    if (alanlar.includes(formAdi)) {
      setError(formAdi, { type: 'sunucu', message: mesajlar.join(' ') })
    } else {
      kalan.push(...mesajlar)
    }
  }
  if (Object.keys(hata.alanHatalari).length === 0) return hata.message
  return kalan.length > 0 ? kalan.join(' ') : null
}

export function hataMesaji(hata: unknown): string {
  return hata instanceof ApiHatasi ? hata.message : 'Beklenmeyen bir hata oluştu.'
}
