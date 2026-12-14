import { useEffect, useId, useLayoutEffect, useMemo, useRef, useState, type KeyboardEvent, type ReactNode } from 'react'
import { Check, ChevronDown, Search, X } from '@app/components/icons/fontAwesome'
import { Spinner } from '@app/components/ui/Spinner'
import { useClickOutside } from '@app/hooks/useClickOutside'
import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'
import { FieldShell, fieldBase, fieldBorder, fieldMinHeight } from './FieldShell'
import type { Option } from './NativeSelect'

/** Room the open list needs: the search box and up to 15 rem of options. */
const LIST_HEIGHT = 320

export interface OptionPickerProps {
  label?: string
  hint?: string
  /** Help text in a tooltip from an info icon beside the label. */
  info?: string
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
  /** Hide the label visually (a screen reader still reads it) and drop the line reserved for a message, for a control in a toolbar. */
  hideLabel?: boolean
}

/** Shared engine of `Select` and `MultiSelect`: a combobox button that opens a searchable, keyboard-navigable listbox. The clear and chip-remove controls are real buttons beside it. */
export function OptionPicker({ label, hint, info, error, required, placeholder = 'Select...', options, selected, multiple, searchable = true, clearable = true, disabled, loading, onSearch, onChange, id, footer, startIcon, hideLabel }: OptionPickerProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  const [open, setOpen] = useState(false)
  const [text, setText] = useState('')
  const [active, setActive] = useState(0)
  const ref = useRef<HTMLDivElement>(null)
  const triggerRef = useRef<HTMLButtonElement>(null)
  const listRef = useRef<HTMLUListElement>(null)
  useClickOutside(ref, () => { setOpen(false) }, open)

  const visible = useMemo(() => {
    if (onSearch || !text.trim()) return options
    const needle = text.trim().toLowerCase()
    return options.filter((o) => o.label.toLowerCase().includes(needle))
  }, [options, text, onSearch])

  const labelOf = (value: string) => options.find((o) => o.value === value)?.label ?? value
  const optionId = (value: string) => `${fieldId}Option${toPascalCase(value)}`
  const activeOption = open ? visible[Math.min(active, visible.length - 1)] : undefined
  const activeId = activeOption ? optionId(activeOption.value) : undefined

  /** Keep the highlighted option visible in the scrolled list. */
  useEffect(() => {
    if (!open) return
    listRef.current?.querySelectorAll<HTMLElement>('[role="option"]')[active]?.scrollIntoView({ block: 'nearest' })
  }, [open, active])

  // Opens upwards when the list would not fit below the field (inside the window or the nearest scrolling or clipping parent).
  const [up, setUp] = useState(false)
  useLayoutEffect(() => {
    const box = ref.current
    if (!open || !box) return
    const rect = box.getBoundingClientRect()
    let bottom = window.innerHeight
    let top = 0
    for (let el = box.parentElement; el; el = el.parentElement) {
      const { overflowY } = getComputedStyle(el)
      if (overflowY === 'visible') continue
      const r = el.getBoundingClientRect()
      bottom = Math.min(bottom, r.bottom)
      top = Math.max(top, r.top)
    }
    const below = bottom - rect.bottom
    setUp(below < LIST_HEIGHT && rect.top - top > below)
  }, [open])

  const focusTrigger = () => { triggerRef.current?.focus({ preventScroll: true }) }

  const pick = (value: string) => {
    if (multiple) onChange(selected.includes(value) ? selected.filter((v) => v !== value) : [...selected, value])
    else { onChange([value]); setOpen(false); focusTrigger() }
  }

  const onKey = (e: KeyboardEvent) => {
    const onControl = e.target === triggerRef.current || (e.target instanceof HTMLInputElement && e.target.id === `${fieldId}Search`)
    if (e.key === 'Escape') { if (open) { setOpen(false); focusTrigger() }; return }
    if (!onControl) return
    if (e.key === 'ArrowDown') { e.preventDefault(); if (open) setActive((i) => Math.min(i + 1, visible.length - 1)); else setOpen(true) }
    else if (e.key === 'ArrowUp') { e.preventDefault(); if (open) setActive((i) => Math.max(i - 1, 0)); else setOpen(true) }
    else if (e.key === 'Home' && open && e.target === triggerRef.current) { e.preventDefault(); setActive(0) }
    else if (e.key === 'End' && open && e.target === triggerRef.current) { e.preventDefault(); setActive(Math.max(visible.length - 1, 0)) }
    else if (e.key === 'Enter' && open) { e.preventDefault(); const o = visible[active]; if (o && !o.disabled) pick(o.value) }
  }

  const hasValue = selected.length > 0
  const removeClass = 'inline-flex cursor-pointer items-center rounded hover:text-danger-600 focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none disabled:cursor-not-allowed dark:hover:text-danger-400 dark:focus-visible:ring-primary-400'

  return (
    <FieldShell id={fieldId} label={label} required={required} hint={hint} info={info} error={error} hideLabel={hideLabel}>
      <div ref={ref} className="relative" onKeyDown={onKey}>
        <div
          className={cn(
            fieldBase,
            fieldBorder(error),
            fieldMinHeight,
            'flex items-center gap-2 bg-field! py-1 focus-within:border-primary-500 focus-within:ring-2 focus-within:ring-primary-500/35 dark:focus-within:ring-primary-400/50',
            error && 'focus-within:border-danger-500 focus-within:ring-danger-500/25',
            disabled && 'cursor-not-allowed bg-surface-muted! text-fg-subtle opacity-60 shadow-none in-data-[readonly=true]:cursor-default in-data-[readonly=true]:text-fg in-data-[readonly=true]:opacity-100',
          )}
        >
          {startIcon && <span className="shrink-0 text-fg-subtle">{startIcon}</span>}
          <span className="flex min-w-0 flex-1 flex-wrap items-center gap-1">
            {hasValue && multiple && selected.map((v) => (
              <span key={v} className="inline-flex items-center gap-1 rounded-md bg-primary-50 px-2 py-0.5 text-xs font-medium text-primary-700 ring-1 ring-primary-100 ring-inset dark:bg-primary-950 dark:text-primary-200 dark:ring-primary-900">
                {labelOf(v)}
                <button
                  type="button"
                  id={`${fieldId}Remove${toPascalCase(v)}`}
                  aria-label={`Remove ${labelOf(v)}`}
                  disabled={disabled}
                  onClick={() => { pick(v); focusTrigger() }}
                  className={removeClass}
                >
                  <X className="size-3" aria-hidden />
                </button>
              </span>
            ))}
            <button
              type="button"
              id={fieldId}
              ref={triggerRef}
              disabled={disabled}
              role="combobox"
              aria-expanded={open}
              aria-haspopup="listbox"
              aria-controls={`${fieldId}-list`}
              aria-activedescendant={searchable ? undefined : activeId}
              aria-invalid={error ? true : undefined}
              onClick={() => { setOpen((v) => !v) }}
              className="flex min-h-6 min-w-16 flex-1 cursor-[inherit] items-center justify-between gap-2 text-left outline-none"
            >
              <span className="min-w-0 flex-1 truncate">
                {!hasValue && <span className="text-fg-subtle">{placeholder}</span>}
                {hasValue && !multiple && labelOf(selected[0] ?? '')}
              </span>
              <ChevronDown className={cn('size-4 shrink-0 text-fg-subtle transition-transform', open && 'rotate-180')} aria-hidden />
            </button>
          </span>
          {clearable && hasValue && !disabled && (
            <button
              type="button"
              id={`${fieldId}Clear`}
              aria-label="Clear Selection"
              onClick={() => { onChange([]); focusTrigger() }}
              className="shrink-0 cursor-pointer rounded p-0.5 text-fg-subtle hover:bg-surface-muted hover:text-fg focus-visible:ring-2 focus-visible:ring-primary-500 focus-visible:outline-none dark:focus-visible:ring-primary-400"
            >
              <X className="size-4" aria-hidden />
            </button>
          )}
        </div>

        {open && (
          <div className={cn('absolute z-40 w-full animate-pop-in rounded-lg border border-line bg-surface-raised shadow-pop', up ? 'bottom-full mb-1' : 'mt-1')}>
            {searchable && (
              <div className="relative border-b border-line p-2">
                <Search className="pointer-events-none absolute top-1/2 left-4 size-4 -translate-y-1/2 text-fg-subtle" aria-hidden />
                <input
                  id={`${fieldId}Search`}
                  autoFocus
                  role="combobox"
                  aria-expanded
                  aria-controls={`${fieldId}-list`}
                  aria-autocomplete="list"
                  aria-activedescendant={activeId}
                  value={text}
                  onChange={(e) => { setText(e.target.value); setActive(0); onSearch?.(e.target.value) }}
                  placeholder="Search..."
                  aria-label="Search Options"
                  className="h-9 w-full rounded-md bg-surface-muted pr-3 pl-8 text-sm text-fg placeholder:text-fg-subtle focus:ring-2 focus:ring-primary-500/50 focus:outline-none dark:focus:ring-primary-400/60"
                />
              </div>
            )}
            <ul
              ref={listRef}
              id={`${fieldId}-list`}
              role="listbox"
              aria-multiselectable={multiple}
              aria-label={label ?? 'Options'}
              onMouseDown={(e) => { e.preventDefault() }}
              className="max-h-60 overflow-y-auto p-1 [scrollbar-width:thin]"
            >
              {loading && <li className="flex justify-center px-3 py-2"><Spinner /></li>}
              {!loading && visible.length === 0 && <li className="px-3 py-2 text-sm text-fg-muted">No results</li>}
              {visible.map((o, index) => {
                const isSelected = selected.includes(o.value)
                return (
                  <li
                    key={o.value}
                    id={optionId(o.value)}
                    role="option"
                    aria-selected={isSelected}
                    aria-disabled={o.disabled}
                    onMouseEnter={() => { setActive(index) }}
                    onClick={() => { if (!o.disabled) pick(o.value) }}
                    className={cn('flex cursor-pointer items-center justify-between gap-2 rounded-md px-3 py-2 text-sm', index === active && 'bg-primary-50 dark:bg-primary-950/60', isSelected && 'bg-primary-100/70 font-medium text-primary-800 dark:bg-primary-900/40 dark:text-primary-200', o.disabled && 'cursor-not-allowed opacity-40')}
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
