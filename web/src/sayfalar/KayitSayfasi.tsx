import { useState } from 'react'
import { Alert, Button, Link, Stack, TextField, Typography } from '@mui/material'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Link as RouterLink } from 'react-router'
import { z } from 'zod'
import { kimlikApi } from '../api/kimlik'
import { KimlikKarti } from '../bilesenler/KimlikKarti'
import { adSoyad, eposta, sifre } from '../ortak/kurallar'
import { formAlani } from '../ortak/formAlani'
import { sunucuHatalariniYaz } from '../ortak/sunucuHatalari'

const sema = z.object({ adSoyad, eposta, sifre, sifreTekrar: z.string() })
  .refine((d) => d.sifre === d.sifreTekrar, { message: 'Şifreler aynı değil.', path: ['sifreTekrar'] })
type Form = z.infer<typeof sema>

export function KayitSayfasi() {
  const [gonderilen, setGonderilen] = useState<string | null>(null)
  const [hata, setHata] = useState<string | null>(null)
  const { register, handleSubmit, setError, formState: { errors, isSubmitting } } = useForm<Form>({ resolver: zodResolver(sema) })

  async function gonder(veri: Form) {
    setHata(null)
    try {
      await kimlikApi.kayitOl({ adSoyad: veri.adSoyad, eposta: veri.eposta, sifre: veri.sifre })
      setGonderilen(veri.eposta)
    } catch (e) {
      setHata(sunucuHatalariniYaz(e, ['adSoyad', 'eposta', 'sifre'], setError))
    }
  }

  if (gonderilen) {
    // Hesap zaten varsa da ayni mesaj (sunucu da ayni cevabi verir): kayitli e-postalar yoklanamaz.
    return (
      <KimlikKarti baslik="E-postanızı kontrol edin">
        <Typography>
          <b>{gonderilen}</b> adresine bir doğrulama bağlantısı gönderdik. Bağlantıyı açtıktan sonra giriş yapabilirsiniz.
        </Typography>
        <Link component={RouterLink} to="/giris">Giriş sayfasına dön</Link>
      </KimlikKarti>
    )
  }

  return (
    <KimlikKarti baslik="Hesap oluştur">
      <Stack component="form" spacing={2} onSubmit={handleSubmit(gonder)} noValidate>
        {hata && <Alert severity="error">{hata}</Alert>}
        <TextField label="Ad soyad" autoComplete="name" autoFocus {...formAlani(register('adSoyad'), errors.adSoyad)} />
        <TextField label="E-posta" type="email" autoComplete="email" {...formAlani(register('eposta'), errors.eposta)} />
        <TextField label="Şifre" type="password" autoComplete="new-password" {...formAlani(register('sifre'), errors.sifre)}
          helperText={errors.sifre?.message ?? 'En az 8 karakter; büyük harf, küçük harf, rakam ve özel karakter.'} />
        <TextField label="Şifre (tekrar)" type="password" autoComplete="new-password" {...formAlani(register('sifreTekrar'), errors.sifreTekrar)} />
        <Button type="submit" variant="contained" disabled={isSubmitting}>Hesap oluştur</Button>
        <Link component={RouterLink} to="/giris">Zaten hesabım var</Link>
      </Stack>
    </KimlikKarti>
  )
}
