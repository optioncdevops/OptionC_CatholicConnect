import { createContext, useContext, useEffect } from 'react'
import { useWatch, type Control, type FieldPath, type FieldValues } from 'react-hook-form'
import { hasRichText } from '@app/utilities/hasRichText'
import { richTextLength } from '@app/utilities/richText'

/** How a section learns which of its required fields hold a value: a bound control reports `true` (filled) or `false` (empty), and `undefined` when it leaves. Outside a section nothing listens. */
export type ReportRequired = (key: string, filled: boolean | undefined) => void

export const SectionProgressContext = createContext<ReportRequired | null>(null)

/** A form value counts as filled when it holds text (rich text: visible text once the tags, entities and white space are removed, so a body of only spaces or &nbsp; is empty, as the form's required rule says), a choice, at least one item, or a ticked box. */
export function isFilled(value: unknown): boolean {
  if (typeof value === 'string') return hasRichText(value)
  if (Array.isArray(value)) return value.length > 0
  if (typeof value === 'boolean') return value
  return value !== undefined && value !== null
}

/**
 * Renders nothing: tells the section around a required field whether the field is filled now, so the section header can say "3 of 5 required". With
 * `maxTextLength` (a rich-text field), text over the limit does not count as filled, so the section never shows "Complete" for a body that cannot be saved.
 */
export function RequiredReporter<T extends FieldValues>({ control, name, required, maxTextLength }: { control: Control<T>; name: FieldPath<T>; required?: boolean; maxTextLength?: number }) {
  const report = useContext(SectionProgressContext)
  const value: unknown = useWatch({ control, name })
  const withinLimit = maxTextLength === undefined || typeof value !== 'string' || richTextLength(value) <= maxTextLength
  const filled = required ? isFilled(value) && withinLimit : undefined
  useEffect(() => {
    if (!report || filled === undefined) return undefined
    report(name, filled)
    return () => { report(name, undefined) }
  }, [report, name, filled])
  return null
}
