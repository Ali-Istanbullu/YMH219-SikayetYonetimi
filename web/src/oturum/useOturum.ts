import { useContext } from 'react'
import { OturumBaglami, type OturumDegeri } from './OturumBaglami'

export function useOturum(): OturumDegeri {
  const deger = useContext(OturumBaglami)
  if (!deger) throw new Error('useOturum, OturumSaglayici icinde kullanilmali.')
  return deger
}
