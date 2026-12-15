import { useState } from 'react'
import { Alert, Button, Card, CardContent, Chip, Stack, TextField, Typography } from '@mui/material'
import { zodResolver } from '@hookform/resolvers/zod'
import { useQuery, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { useNavigate } from 'react-router'
import { z } from 'zod'
import { ApiHatasi } from '../api/istemci'
import { sikayetApi } from '../api/sikayetler'
import type { AnalizSonucuDto } from '../api/tipler'
import { baslik, sikayetMetni } from '../ortak/kurallar'
import { formAlani } from '../ortak/formAlani'
import { sunucuHatalariniYaz } from '../ortak/sunucuHatalari'
import { tarih } from '../ortak/etiketler'

const sema = z.object({ baslik, metin: sikayetMetni })
type Form = z.infer<typeof sema>

// Akis (Ali karari): metin yazilir -> "Yapay zeka ile duzenle" (1 hak) -> duzeltilmis metin gosterilir, vatandas
// isterse duzeltir ve onaylar. Hak yoksa ya da yapay zeka calismiyorsa sikayet yapay zekasiz gonderilir
// (departmani, onceligi ve oto-cozumu sunucuda yapay zeka sessizce bulur, hak dusmez; bulamazsa Yonlendirilmemis kuyruguna duser). Kisisel bilgiler (TC, telefon, e-posta, IBAN) yapay zekaya gitmeden maskelenir.
export function YeniSikayetSayfasi() {
  const git = useNavigate()
  const sorgular = useQueryClient()
  const kota = useQuery({ queryKey: ['kota'], queryFn: sikayetApi.kota })
  const [analiz, setAnaliz] = useState<AnalizSonucuDto | null>(null)
  const [orijinal, setOrijinal] = useState('')   // "duzeltmeyi geri al" icin
  const [aiUyarisi, setAiUyarisi] = useState<string | null>(null)
  const [hata, setHata] = useState<string | null>(null)
  const [mesgul, setMesgul] = useState(false)
  const { register, handleSubmit, getValues, setValue, setError, trigger, formState: { errors } } =
    useForm<Form>({ resolver: zodResolver(sema) })

  const hakYok = kota.data?.kalanHak === 0

  async function analizEt() {
    if (!(await trigger(['baslik', 'metin']))) return
    setHata(null)
    setAiUyarisi(null)
    setMesgul(true)
    try {
      const metin = getValues('metin')
      const sonuc = await sikayetApi.analizEt(metin)
      setOrijinal(metin)
      setAnaliz(sonuc)
      setValue('metin', sonuc.duzeltilmisMetin)
      sorgular.setQueryData(['kota'], (eski: typeof kota.data) => eski ? { ...eski, kalanHak: sonuc.kalanHak } : eski)
    } catch (e) {
      if (e instanceof ApiHatasi && e.durum === 429) {
        setAiUyarisi(`Yapay zekâ hakkınız doldu${e.yenilenmeZamani ? ` (yenilenme: ${tarih(e.yenilenmeZamani)})` : ''}. Şikayetinizi yapay zekâsız gönderebilirsiniz.`)
        await kota.refetch()
      } else if (e instanceof ApiHatasi && e.durum === 503) {
        setAiUyarisi('Yapay zekâ şu anda kullanılamıyor; hakkınız düşmedi. Şikayetinizi yapay zekâsız gönderebilirsiniz.')
      } else {
        setHata(sunucuHatalariniYaz(e, ['metin'], setError))
      }
    } finally {
      setMesgul(false)
    }
  }

  async function gonder(veri: Form, yapayZekali: boolean) {
    setHata(null)
    setMesgul(true)
    try {
      const { id } = await sikayetApi.olustur({ baslik: veri.baslik, metin: veri.metin, analizId: yapayZekali ? analiz!.analizId : null })
      await sorgular.invalidateQueries({ queryKey: ['sikayetler'] })
      git(`/sikayetler/${id}`, { replace: true, state: { yeni: true } })
    } catch (e) {
      setHata(sunucuHatalariniYaz(e, ['baslik', 'metin'], setError))
      setMesgul(false)
    }
  }

  return (
    <Stack spacing={2}>
      <Typography variant="h5" component="h1">Yeni şikayet</Typography>
      <Alert severity="info" variant="outlined">
        Yapay zekâ metninizi düzeltir ve ilgili departmanı belirler; basit sorunlarda hemen çözüm önerir.
        TC kimlik no, telefon, e-posta ve IBAN yapay zekâya gönderilmeden gizlenir.
      </Alert>
      {hata && <Alert severity="error">{hata}</Alert>}
      {aiUyarisi && <Alert severity="warning">{aiUyarisi}</Alert>}

      <Stack component="form" spacing={2} noValidate onSubmit={handleSubmit((v) => gonder(v, analiz !== null))}>
        <TextField label="Başlık" {...formAlani(register('baslik'), errors.baslik)} disabled={mesgul} />
        <TextField label={analiz ? 'Düzeltilmiş metin (isterseniz değiştirebilirsiniz)' : 'Şikayetiniz'} multiline minRows={6}
          {...formAlani(register('metin'), errors.metin)} disabled={mesgul} />

        {analiz && (
          <Card variant="outlined">
            <CardContent>
              <Stack spacing={1}>
                {/* Oncelik vatandasa gosterilmez (ic siralama; Ali karari 15.12), sadece calisan/admin gorur. */}
                <Stack direction="row" spacing={1}>
                  <Chip size="small" label={`Departman: ${analiz.onerilenDepartmanAdi ?? 'belirlenemedi (yönetici atayacak)'}`} />
                </Stack>
                {analiz.otoCozum && (
                  <Alert severity="success" variant="outlined">
                    Bu sorun için bir çözüm önerisi hazırlandı. Gönderdikten sonra şikayet sayfasında görüp "Çözdü" ya da "Çözmedi" diyebilirsiniz.
                  </Alert>
                )}
              </Stack>
            </CardContent>
          </Card>
        )}

        <Stack direction={{ xs: 'column', sm: 'row' }} spacing={1}>
          {!analiz && (
            <Button variant="contained" onClick={analizEt} disabled={mesgul || hakYok || kota.isPending}>
              Yapay zekâ ile düzenle{kota.data ? ` (kalan hak: ${kota.data.kalanHak})` : ''}
            </Button>
          )}
          {analiz && <Button type="submit" variant="contained" disabled={mesgul}>Onayla ve gönder</Button>}
          {analiz ? (
            // Hak zaten kullanildi; geri alinca kendi metniyle yapay zekasiz gonderebilir.
            <Button variant="text" disabled={mesgul} onClick={() => { setValue('metin', orijinal); setAnaliz(null) }}>
              Düzeltmeyi geri al
            </Button>
          ) : (
            <Button variant="outlined" disabled={mesgul} onClick={handleSubmit((v) => gonder(v, false))}>Yapay zekâsız gönder</Button>
          )}
        </Stack>
        {hakYok && kota.data?.yenilenmeZamani && (
          <Typography variant="body2" color="text.secondary">Yapay zekâ hakkınız {tarih(kota.data.yenilenmeZamani)} tarihinde yenilenecek.</Typography>
        )}
      </Stack>
    </Stack>
  )
}
