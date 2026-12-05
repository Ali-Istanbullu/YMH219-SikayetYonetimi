import { describe, expect, it } from 'vitest'
import { ekHatasi, eposta, sifre, sifreTekrarli } from './kurallar'

function mesajlar(sonuc: { success: boolean; error?: { issues: { message: string }[] } }): string[] {
  return sonuc.success ? [] : sonuc.error!.issues.map((i) => i.message)
}

describe('sifre kurali (sunucudakiyle ayni)', () => {
  it('kurallara uyan sifreyi kabul eder', () => {
    expect(sifre.safeParse('Guclu.Sifre1').success).toBe(true)
  })

  it('Turkce buyuk/kucuk harfleri de harf sayar', () => {
    expect(sifre.safeParse('Şifreğü.1').success).toBe(true)
  })

  it('eksik her kural icin ayri Turkce mesaj verir', () => {
    expect(mesajlar(sifre.safeParse('kisa'))).toEqual([
      'Şifre en az 8 karakter olmalı.',
      'Şifrede en az bir büyük harf olmalı.',
      'Şifrede en az bir rakam olmalı.',
      'Şifrede en az bir özel karakter olmalı (ör. ! . - _).',
    ])
  })

  it('tekrar ayni degilse tekrar alanina hata yazar', () => {
    const sonuc = sifreTekrarli.safeParse({ sifre: 'Guclu.Sifre1', sifreTekrar: 'Guclu.Sifre2' })
    expect(sonuc.success).toBe(false)
    expect(sonuc.error!.issues[0].path).toEqual(['sifreTekrar'])
  })
})

describe('e-posta kurali', () => {
  it('bosluklari kirpar', () => {
    expect(eposta.parse('  ali@ornek.com ')).toBe('ali@ornek.com')
  })

  it('gecersiz adresi reddeder', () => {
    expect(mesajlar(eposta.safeParse('ali@'))).toEqual(['Geçerli bir e-posta adresi girin.'])
  })
})

describe('ek kontrolu', () => {
  const dosya = (tur: string, boyut: number) => new File([new Uint8Array(boyut)], 'x', { type: tur })

  it('resim ve PDF kabul', () => {
    expect(ekHatasi(dosya('image/png', 10))).toBeNull()
    expect(ekHatasi(dosya('application/pdf', 10))).toBeNull()
  })

  it('baska tur reddedilir', () => {
    expect(ekHatasi(dosya('application/x-msdownload', 10))).toMatch(/Sadece resim/)
  })

  it('5 MB ustu reddedilir', () => {
    expect(ekHatasi(dosya('image/jpeg', 5 * 1024 * 1024 + 1))).toBe('Dosya en fazla 5 MB olabilir.')
  })
})
