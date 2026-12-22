import { createContext, useContext, useEffect } from 'react'
import { get, useFormState, useWatch, type Control, type FieldPath, type FieldValues } from 'react-hook-form'

/** How a section learns which of its required fields hold a value: a bound control reports `true` (filled) or `false` (empty), and `undefined` when it leaves. Outside a section nothing listens. */
export type ReportRequired = (key: string, filled: boolean | undefined) => void

export const SectionProgressContext = createContext<ReportRequired | null>(null)

/** A form value counts as filled when it holds text (rich text: text once the tags are removed), a choice, at least one item, or a ticked box. */
export function isFilled(value: unknown): boolean {
  if (typeof value === 'string') return value.replace(/<[^>]*>/g, '').trim() !== ''
  if (Array.isArray(value)) return value.length > 0
  if (typeof value === 'boolean') return value
  return value !== undefined && value !== null
}

/**
 * Renders nothing: tells the section around a required field whether the field is done now, so the section header can say "3 of 5 required". A field is done when it holds a
 * value and the form shows no error for it (a zip code of "45" is filled but not done), so "Complete" is not shown over a field the form refuses.
 */
export function RequiredReporter<T extends FieldValues>({ control, name, required }: { control: Control<T>; name: FieldPath<T>; required?: boolean }) {
  const report = useContext(SectionProgressContext)
  const value: unknown = useWatch({ control, name })
  const { errors } = useFormState({ control, name })
  const filled = required ? isFilled(value) && !get(errors, name) : undefined
  useEffect(() => {
    if (!report || filled === undefined) return undefined
    report(name, filled)
    return () => { report(name, undefined) }
  }, [report, name, filled])
  return null
}
