import { useState } from 'react'
import { Filter, X } from '@app/components/icons/fontAwesome'
import { Button } from '@app/components/ui/Button'
import { Icon } from '@app/components/ui/Icon'
import { SegmentedControl } from '@app/components/ui/SegmentedControl'
import { formatDate, monthEndIsoDate, monthStartIsoDate, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { DatePicker } from './pickers/DatePicker'

/*
 * The date filter of a list (Diocese app only, owner request 2026-12-22 after the Announcements QA review: the default range hid older records without saying so):
 * shortcuts All, This Month and Next 30 Days apply at once; Custom shows Date From and Date To (typed or picked, any past year) with Apply Filter and Clear Filter.
 * A line under it always says which range the list shows.
 */

/** The shortcut chosen in a date filter. */
export type DateRangePreset = 'thisMonth' | 'next30' | 'all' | 'custom'

/** A date filter's state: the shortcut and the two dates (`yyyy-MM-dd`; both `''` for All). */
export interface DateRangeValue {
  preset: DateRangePreset
  from: string
  to: string
}

/** The dates of a shortcut on a given day (`today` as `yyyy-MM-dd`): This Month is the first to the last day of the month, Next 30 Days today to 30 days on, All has no dates. Custom keeps the given dates. */
export const dateRangeOfPreset = (preset: DateRangePreset, custom: { from: string; to: string }, today: string = todayIsoDate()): { from: string; to: string } => {
  if (preset === 'thisMonth') return { from: monthStartIsoDate(today), to: monthEndIsoDate(today) }
  if (preset === 'next30') return { from: today, to: shiftIsoDate(today, 0, 30) }
  if (preset === 'all') return { from: '', to: '' }
  return custom
}

/** The filter a list opens with: All, so no record is hidden. */
export const ALL_DATES: DateRangeValue = Object.freeze({ preset: 'all', from: '', to: '' })

/** The checks of a Custom range before it is applied: both dates, and Date To on or after Date From. */
export const DATE_RANGE_MESSAGES = Object.freeze({
  required: 'Both Date From And Date To Are Required.',
  toBeforeFrom: 'Date To Must Be On Or After Date From.',
} as const)

/** The message that refuses a Custom range, or `undefined` when it can be applied. */
export const validateDateRange = (range: { from: string; to: string }): string | undefined => {
  if (range.from === '' || range.to === '') return DATE_RANGE_MESSAGES.required
  return range.to < range.from ? DATE_RANGE_MESSAGES.toBeforeFrom : undefined
}

const PRESETS: { key: DateRangePreset; label: string }[] = [
  { key: 'all', label: 'All' },
  { key: 'thisMonth', label: 'This Month' },
  { key: 'next30', label: 'Next 30 Days' },
  { key: 'custom', label: 'Custom Range' },
]

export interface DateRangeFilterProps {
  /** Id prefix of the controls (`filterAnnouncementDates` gives `filterAnnouncementDatesAll`, `dtpfilterAnnouncementDatesFrom`, `btnfilterAnnouncementDatesApply`, ...). */
  id: string
  /** Accessible name of the shortcuts ("Announcement Dates"). */
  label: string
  /** The range the list shows now. */
  value: DateRangeValue
  /** Called with the range to show: at once for a shortcut, on Apply Filter for a Custom range that passed its checks, and with All on Clear Filter. */
  onChange: (value: DateRangeValue) => void
}

/** Shortcuts, Date From and Date To with Apply Filter and Clear Filter for a Custom range, and a line saying which dates the list shows. */
export function DateRangeFilter({ id, label, value, onChange }: DateRangeFilterProps) {
  const [selected, setSelected] = useState<DateRangePreset>(value.preset)
  const [draft, setDraft] = useState({ from: value.preset === 'custom' ? value.from : '', to: value.preset === 'custom' ? value.to : '' })
  const [error, setError] = useState<string>()

  const choosePreset = (preset: DateRangePreset) => {
    setSelected(preset)
    setError(undefined)
    if (preset !== 'custom') onChange({ preset, ...dateRangeOfPreset(preset, draft) })
  }

  const apply = () => {
    const problem = validateDateRange(draft)
    setError(problem)
    if (!problem) onChange({ preset: 'custom', ...draft })
  }

  const clear = () => {
    setDraft({ from: '', to: '' })
    setError(undefined)
    setSelected('all')
    onChange(ALL_DATES)
  }

  const fromPart = value.from === '' ? '' : formatDate(value.from)
  const toPart = value.to === '' ? '' : formatDate(value.to)
  const summary = value.preset === 'all' ? 'Showing all dates.' : `Showing records active from ${fromPart} to ${toPart}.`
  return (
    <div id={id} className="flex min-w-0 flex-col gap-3">
      <SegmentedControl
        label={label}
        items={PRESETS.map((preset) => ({ ...preset, id: `${id}${preset.key.charAt(0).toUpperCase()}${preset.key.slice(1)}` }))}
        value={selected}
        onChange={choosePreset}
      />
      {selected === 'custom' && (
        <div className="grid grid-cols-1 items-start gap-3 sm:grid-cols-[minmax(0,14rem)_minmax(0,14rem)_auto] lg:max-w-3xl">
          <DatePicker name={`dtp${id}From`} label="Date From" clearable={false} placeholder="MM/DD/YYYY" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" value={draft.from} onChange={(from) => { setDraft((current) => ({ ...current, from: from ?? '' })); setError(undefined) }} />
          <DatePicker name={`dtp${id}To`} label="Date To" clearable={false} placeholder="MM/DD/YYYY" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" value={draft.to} onChange={(to) => { setDraft((current) => ({ ...current, to: to ?? '' })); setError(undefined) }} />
          <div className="flex gap-2 sm:pt-6">
            <Button id={`btn${id}Apply`} startIcon={<Icon as={Filter} />} onClick={apply}>Apply Filter</Button>
            <Button id={`btn${id}Clear`} variant="outline" startIcon={<Icon as={X} />} onClick={clear}>Clear Filter</Button>
          </div>
        </div>
      )}
      {error ? <p role="alert" className="text-sm text-danger-600 dark:text-danger-400">{error}</p> : <p aria-live="polite" className="text-sm text-fg-muted">{summary}</p>}
    </div>
  )
}
