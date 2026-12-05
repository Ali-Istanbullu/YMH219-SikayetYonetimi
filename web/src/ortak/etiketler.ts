// Sunucudaki enum degerlerinin kullaniciya gosterilen Turkce adlari.
import type { SikayetDurumu } from '../api/tipler'

export const durumAdlari: Record<SikayetDurumu, string> = {
  OtoCozumBekliyor: 'Cevabınızı bekliyor',
  Yonlendirilmemis: 'İnceleniyor',
  Departmanda: 'Departmanda',
  Cozuldu: 'Çözüldü',
}

export const durumRenkleri: Record<SikayetDurumu, 'warning' | 'info' | 'primary' | 'success'> = {
  OtoCozumBekliyor: 'warning',
  Yonlendirilmemis: 'info',
  Departmanda: 'primary',
  Cozuldu: 'success',
}

export const oncelikAdlari: Record<string, string> = { Normal: 'Normal', Yuksek: 'Yüksek' }

export const hareketAdlari: Record<string, string> = {
  Olusturuldu: 'Şikayet oluşturuldu',
  DepartmanaAtandi: 'Departmana atandı',
  Aktarildi: 'Başka departmana aktarıldı',
  OtoCozumKabulEdildi: 'Otomatik çözümü kabul ettiniz',
  OtoCozumReddedildi: 'Otomatik çözüm sorunu çözmedi',
  OtoCozumZamanAsimi: 'Cevap gelmediği için departmana iletildi',
  Cozuldu: 'Çözüldü',
}

export function durumAdi(durum: string): string {
  return durumAdlari[durum as SikayetDurumu] ?? durum
}

export function tarih(iso: string): string {
  return new Date(iso).toLocaleString('tr-TR', { dateStyle: 'medium', timeStyle: 'short' })
}
