import { Chip } from '@mui/material'
import type { SikayetDurumu } from '../api/tipler'
import { durumAdi, durumRenkleri } from '../ortak/etiketler'

export function DurumEtiketi({ durum }: { durum: string }) {
  return <Chip size="small" label={durumAdi(durum)} color={durumRenkleri[durum as SikayetDurumu] ?? 'default'} />
}
