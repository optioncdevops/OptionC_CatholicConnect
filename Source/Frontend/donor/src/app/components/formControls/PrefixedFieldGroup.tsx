import type { ReactNode } from 'react'
import { themeFieldWrapperClass } from '@designSystem/theme/styles/componentStyle'
import { FormFieldLabel } from './FormFieldLabel'

export interface PrefixedFieldGroupProps {
  /** The one visible label of both controls. */
  label: string
  /** The id of the first control. */
  htmlFor: string
  required?: boolean
  /** Exactly two controls with `hideLabel`: the short prefix (for example a country code), then the value. */
  children: ReactNode
}

/** A short prefix control and its value field under one label, lined up with the other fields of a form grid. */
export function PrefixedFieldGroup({ label, htmlFor, required, children }: PrefixedFieldGroupProps) {
  return (
    <div className={themeFieldWrapperClass}>
      <FormFieldLabel label={label} htmlFor={htmlFor} required={required} />
      <div className="grid min-w-0 grid-cols-[5.5rem_minmax(0,1fr)] items-start gap-2">{children}</div>
    </div>
  )
}
