import type { FieldError, UseFormRegisterReturn } from 'react-hook-form'

// React Hook Form kaydini MUI TextField'a baglar (ref input'a gitmeli, kok div'e degil) + hata metnini gosterir.
export function formAlani(kayit: UseFormRegisterReturn, hata?: FieldError) {
  const { ref, ...geriKalan } = kayit
  return { ...geriKalan, inputRef: ref, error: Boolean(hata), helperText: hata?.message }
}
