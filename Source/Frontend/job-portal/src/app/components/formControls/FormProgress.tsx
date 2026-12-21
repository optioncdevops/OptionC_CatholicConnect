import { createContext, useContext, useEffect } from 'react'
import { get, useFormState, useWatch, type Control, type FieldPath, type FieldValues } from 'react-hook-form'

/**
 * How a section learns about its fields: a required field reports `filled` `true` or `false` (`undefined` for a field that is not required), every field
 * reports `invalid` while it shows an error, and a field that leaves reports `filled` `undefined` and `invalid` `false`. Outside a section nothing listens.
 */
export type ReportRequired = (key: string, filled: boolean | undefined, invalid: boolean) => void

export const SectionProgressContext = createContext<ReportRequired | null>(null)

/** A form value counts as filled when it holds text (rich text: text once the tags are removed), a choice, at least one item, or a ticked box. */
export function isFilled(value: unknown): boolean {
  if (typeof value === 'string') return value.replace(/<[^>]*>/g, '').trim() !== ''
  if (Array.isArray(value)) return value.length > 0
  if (typeof value === 'boolean') return value
  return value !== undefined && value !== null
}

/**
 * Renders nothing: tells the section around a field whether the field is filled now (a required field), so the section header can say "3 Of 5 Required",
 * and whether it shows an error, so the header never says Complete beside a field error.
 */
export function RequiredReporter<T extends FieldValues>({ control, name, required }: { control: Control<T>; name: FieldPath<T>; required?: boolean }) {
  const report = useContext(SectionProgressContext)
  const value: unknown = useWatch({ control, name })
  const { errors } = useFormState({ control, name })
  const invalid = get(errors, name) !== undefined
  const filled = required ? isFilled(value) : undefined
  useEffect(() => {
    if (!report || (filled === undefined && !invalid)) return undefined
    report(name, filled, invalid)
    return () => { report(name, undefined, false) }
  }, [report, name, filled, invalid])
  return null
}
