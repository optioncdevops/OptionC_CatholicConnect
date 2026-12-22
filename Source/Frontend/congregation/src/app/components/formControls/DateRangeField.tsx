import { useId } from 'react'
import { DatePicker } from './pickers/DatePicker'

export interface DateRange {
  from: string
  to: string
}

export interface DateRangeFieldProps {
  /** Id of the field (`dtpPeriod`); the two inputs get `{id}From` and `{id}To`. */
  id?: string
  label?: string
  value: DateRange
  onChange: (value: DateRange) => void
  error?: string
}

/** Two linked date inputs, side by side when there is room for both whole dates and one under the other when there is not; the end date cannot be earlier than the start. Values are `yyyy-MM-dd`. */
export function DateRangeField({ id, label, value, onChange, error }: DateRangeFieldProps) {
  const autoId = useId()
  const fromId = id ? `${id}From` : `${autoId}-from`
  const toId = id ? `${id}To` : `${autoId}-to`
  return (
    <fieldset id={id} data-date-range className="flex flex-col gap-1.5">
      {label && <legend className="mb-1.5 text-sm font-medium text-fg">{label}</legend>}
      <div className="grid grid-cols-[repeat(auto-fit,minmax(min(100%,11rem),1fr))] gap-3">
        <DatePicker name={fromId} label="From" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" maxDate={value.to || undefined} value={value.from} onChange={(from) => { onChange({ ...value, from }) }} />
        <DatePicker name={toId} label="To" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" minDate={value.from || undefined} value={value.to} onChange={(to) => { onChange({ ...value, to }) }} />
      </div>
      {error && <p role="alert" className="text-xs text-danger-700 dark:text-danger-400">{error}</p>}
    </fieldset>
  )
}
