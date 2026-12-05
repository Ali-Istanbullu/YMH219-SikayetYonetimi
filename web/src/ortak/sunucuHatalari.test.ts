import { describe, expect, it, vi } from 'vitest'
import { ApiHatasi } from '../api/istemci'
import { sunucuHatalariniYaz } from './sunucuHatalari'

type Form = { sifre: string; eposta: string }

describe('sunucu alan hatalari', () => {
  it('C# alan adini form alanina esler, esi olmayani genel mesaja koyar', () => {
    const setError = vi.fn()
    const hata = new ApiHatasi(400, 'Geçersiz istek', 'Girilen bilgilerde hata var.', { Sifre: ['A.', 'B.'], Baska: ['C.'] }, null)
    const genel = sunucuHatalariniYaz<Form>(hata, ['sifre', 'eposta'], setError)
    expect(setError).toHaveBeenCalledWith('sifre', { type: 'sunucu', message: 'A. B.' })
    expect(genel).toBe('C.')
  })

  it('ozel esleme kullanilir (YeniSifre -> sifre)', () => {
    const setError = vi.fn()
    const hata = new ApiHatasi(400, 'x', undefined, { YeniSifre: ['Kısa.'] }, null)
    expect(sunucuHatalariniYaz<Form>(hata, ['sifre'], setError, { YeniSifre: 'sifre' })).toBeNull()
    expect(setError).toHaveBeenCalledWith('sifre', { type: 'sunucu', message: 'Kısa.' })
  })

  it('alan hatasi yoksa sunucunun mesajini doner', () => {
    const hata = new ApiHatasi(409, 'İşlem yapılamadı', 'Bu e-posta ile kayıtlı bir hesap var.', {}, null)
    expect(sunucuHatalariniYaz<Form>(hata, ['eposta'], vi.fn())).toBe('Bu e-posta ile kayıtlı bir hesap var.')
  })
})
