import { useId, useMemo, useRef, useState, type ReactNode } from 'react'
import { Check, ChevronDown, Search, X } from 'lucide-react'
import { Spinner } from '@app/components/ui/Spinner'
import { useClickOutside } from '@app/hooks/useClickOutside'
import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'
import { FieldShell, fieldBase, fieldBorder, fieldMinHeight } from './FieldShell'
import type { Option } from './NativeSelect'

export interface OptionPickerProps {
  label?: string
  hint?: string
  error?: string
  required?: boolean
  placeholder?: string
  options: Option[]
  selected: string[]
  multiple: boolean
  searchable?: boolean
  clearable?: boolean
  disabled?: boolean
  loading?: boolean
  /** Called when the user types in the search box (server-side search). Without it the list is filtered here. */
  onSearch?: (text: string) => void
  onChange: (values: string[]) => void
  /** Id of the picker button (`ddlCountry`); the search box gets `{id}Search`, the clear button `{id}Clear`, each option `{id}Option` plus its value and each chip's remove button `{id}Remove` plus its value. */
  id?: string
  footer?: ReactNode
  /** Icon at the start of the field, as in `TextField`. */
  startIcon?: ReactNode
}

/** Shared engine of `Select` and `MultiSelect`: a button that opens a searchable, keyboard-navigable listbox. */
export function OptionPicker({ label, hint, error, required, placeholder = 'Select...', options, selected, multiple, searchable = true, clearable = true, disabled, loading, onSearch, onChange, id, footer, startIcon }: OptionPickerProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  const [open, setOpen] = useState(false)
  const [text, setText] = useState('')
  const [active, setActive] = useState(0)
  const ref = useRef<HTMLDivElement>(null)
  useClickOutside(ref, () => { setOpen(false) }, open)

  const visible = useMemo(() => {
    if (onSearch || !text.trim()) return options
    const needle = text.trim().toLowerCase()
    return options.filter((o) => o.label.toLowerCase().includes(needle))
  }, [options, text, onSearch])

  const labelOf = (value: string) => options.find((o) => o.value === value)?.label ?? value

  const pick = (value: string) => {
    if (multiple) onChange(selected.includes(value) ? selected.filter((v) => v !== value) : [...selected, value])
    else { onChange([value]); setOpen(false) }
  }

  const onKey = (e: React.KeyboardEvent) => {
    if (e.key === 'ArrowDown') { e.preventDefault(); setOpen(true); setActive((i) => Math.min(i + 1, visible.length - 1)) }
    else if (e.key === 'ArrowUp') { e.preventDefault(); setActive((i) => Math.max(i - 1, 0)) }
    else if (e.key === 'Enter' && open) { e.preventDefault(); const o = visible[active]; if (o && !o.disabled) pick(o.value) }
    else if (e.key === 'Escape') setOpen(false)
  }

  const hasValue = selected.length > 0

  return (
    <FieldShell id={fieldId} label={label} required={required} hint={hint} error={error}>
      <div ref={ref} className="relative" onKeyDown={onKey}>
        <button
          type="button"
          id={fieldId}
          disabled={disabled}
          role="combobox"
          aria-expanded={open}
          aria-haspopup="listbox"
          aria-controls={`${fieldId}-list`}
          aria-invalid={error ? true : undefined}
          onClick={() => { setOpen((v) => !v) }}
          className={cn(fieldBase, fieldBorder(error), cn(fieldMinHeight, 'flex items-center justify-between gap-2 py-1 text-left'))}
        >
          {startIcon && <span className="shrink-0 text-fg-subtle">{startIcon}</span>}
          <span className="flex min-w-0 flex-1 flex-wrap items-center gap-1">
            {!hasValue && <span className="text-fg-subtle">{placeholder}</span>}
            {hasValue && !multiple && <span className="truncate">{labelOf(selected[0] ?? '')}</span>}
            {hasValue && multiple && selected.map((v) => (
              <span key={v} className="inline-flex items-center gap-1 rounded bg-primary-50 px-2 py-0.5 text-xs font-medium text-primary-700 dark:bg-primary-950 dark:text-primary-200">
                {labelOf(v)}
                <span id={`${fieldId}Remove${toPascalCase(v)}`} role="button" tabIndex={-1} aria-label={`Remove ${labelOf(v)}`} onClick={(e) => { e.stopPropagation(); pick(v) }} className="cursor-pointer hover:text-danger-600"><X className="size-3" /></span>
              </span>
            ))}
          </span>
          <span className="flex shrink-0 items-center gap-1 text-fg-subtle">
            {clearable && hasValue && !disabled && (
              <span id={`${fieldId}Clear`} role="button" tabIndex={-1} aria-label="Clear Selection" onClick={(e) => { e.stopPropagation(); onChange([]) }} className="cursor-pointer rounded p-0.5 hover:bg-surface-muted hover:text-fg"><X className="size-4" /></span>
            )}
            <ChevronDown className={cn('size-4 transition-transform', open && 'rotate-180')} aria-hidden />
          </span>
        </button>

        {open && (
          <div className="absolute z-40 mt-1 w-full animate-pop-in rounded-lg border border-line bg-surface-raised shadow-pop">
            {searchable && (
              <div className="relative border-b border-line p-2">
                <Search className="pointer-events-none absolute top-1/2 left-4 size-4 -translate-y-1/2 text-fg-subtle" aria-hidden />
                <input
                  id={`${fieldId}Search`}
                  autoFocus
                  value={text}
                  onChange={(e) => { setText(e.target.value); setActive(0); onSearch?.(e.target.value) }}
                  placeholder="Search..."
                  aria-label="Search Options"
                  className="h-9 w-full rounded-md bg-surface-muted pr-3 pl-8 text-sm text-fg outline-none placeholder:text-fg-subtle"
                />
              </div>
            )}
            <ul id={`${fieldId}-list`} role="listbox" aria-multiselectable={multiple} className="max-h-60 overflow-y-auto p-1">
              {loading && <li className="flex justify-center px-3 py-2"><Spinner /></li>}
              {!loading && visible.length === 0 && <li className="px-3 py-2 text-sm text-fg-muted">No results</li>}
              {visible.map((o, index) => {
                const isSelected = selected.includes(o.value)
                return (
                  <li
                    key={o.value}
                    id={`${fieldId}Option${toPascalCase(o.value)}`}
                    role="option"
                    aria-selected={isSelected}
                    aria-disabled={o.disabled}
                    onMouseEnter={() => { setActive(index) }}
                    onClick={() => { if (!o.disabled) pick(o.value) }}
                    className={cn('flex cursor-pointer items-center justify-between gap-2 rounded-md px-3 py-2 text-sm', index === active && 'bg-surface-muted', isSelected && 'font-medium text-primary-700 dark:text-primary-300', o.disabled && 'cursor-not-allowed opacity-40')}
                  >
                    <span className="min-w-0">
                      <span className="block truncate">{o.label}</span>
                      {o.description && <span className="block truncate text-xs text-fg-muted">{o.description}</span>}
                    </span>
                    {isSelected && <Check className="size-4 shrink-0" aria-hidden />}
                  </li>
                )
              })}
            </ul>
            {footer && <div className="border-t border-line p-2">{footer}</div>}
          </div>
        )}
      </div>
    </FieldShell>
  )
}
