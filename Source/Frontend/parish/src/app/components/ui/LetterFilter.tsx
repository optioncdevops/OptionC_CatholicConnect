import { cn } from '@app/utilities/cn'

const ALPHABET = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ'.split('')

export interface LetterFilterProps {
  /** Id of the group (`filterFamilyLetter`); each button gets `{id}{Letter}` and `{id}All`. */
  id: string
  /** The accessible name of the group (Title Case). */
  ariaLabel: string
  /** The letters that have entries; the others are disabled. Upper case. */
  available: readonly string[]
  /** The chosen letter, or '' for all. */
  value: string
  onChange: (letter: string) => void
  /** The text of the first button. */
  allLabel?: string
}

/** A row of toggle buttons "All, A to Z" that narrows a list to the entries whose name starts with a letter; letters without entries are disabled. */
export function LetterFilter({ id, ariaLabel, available, value, onChange, allLabel = 'All' }: LetterFilterProps) {
  const base = 'inline-flex h-8 min-w-8 items-center justify-center rounded-md px-2 text-sm font-medium transition-colors focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none'
  const tone = (pressed: boolean) => (pressed ? 'bg-primary-700 text-white dark:bg-primary-600' : 'text-fg-muted hover:bg-surface-muted hover:text-fg')
  return (
    <div id={id} role="group" aria-label={ariaLabel} className="flex flex-wrap gap-1">
      <button id={`${id}All`} type="button" aria-pressed={value === ''} onClick={() => { onChange('') }} className={cn(base, tone(value === ''))}>{allLabel}</button>
      {ALPHABET.map((letter) => {
        const enabled = available.includes(letter)
        return (
          <button
            key={letter}
            id={`${id}${letter}`}
            type="button"
            aria-pressed={value === letter}
            disabled={!enabled}
            onClick={() => { onChange(letter) }}
            className={cn(base, enabled ? tone(value === letter) : 'cursor-not-allowed text-fg-subtle/50')}
          >
            {letter}
          </button>
        )
      })}
    </div>
  )
}
