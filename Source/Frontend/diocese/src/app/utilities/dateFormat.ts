import { format, isValid, parseISO } from 'date-fns'

const toDate = (value: string | Date | null | undefined): Date | null => {
  if (!value) return null
  const date = typeof value === 'string' ? parseISO(value) : value
  return isValid(date) ? date : null
}

/** `06 Nov 2026`, or `-` when the value is empty or not a date. */
export const formatDate = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'dd MMM yyyy') : '-'
}

/** `06 Nov 2026, 14:05`. */
export const formatDateTime = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'dd MMM yyyy, HH:mm') : '-'
}

/** `yyyy-MM-dd`, the value of a native date input. */
export const toInputDate = (value: string | Date | null | undefined): string => {
  const date = toDate(value)
  return date ? format(date, 'yyyy-MM-dd') : ''
}
