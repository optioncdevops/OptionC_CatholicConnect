import { useId, useState } from 'react'
import { X } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'
import { toPascalCase } from '@app/utilities/valueConvert'
import { FieldShell, fieldBase, fieldBorder, fieldMinHeight } from './FieldShell'

export interface TagInputProps {
  /** Id of the text box (`txtTags`); each remove button gets `{id}Remove` plus the tag. */
  id?: string
  label?: string
  hint?: string
  error?: string
  required?: boolean
  placeholder?: string
  value: string[]
  onChange: (value: string[]) => void
  maxTags?: number
  /** The most characters of one tag: the box stops taking characters there. */
  maxTagLength?: number
}

/** Free-text tags: Enter or comma adds, Backspace on an empty box removes the last one. */
export function TagInput({ id: givenId, label, hint = 'Press Enter to add', error, required, placeholder = 'Add...', value, onChange, maxTags, maxTagLength }: TagInputProps) {
  const autoId = useId()
  const id = givenId ?? autoId
  const [text, setText] = useState('')

  const add = (raw: string) => {
    const tag = raw.trim()
    if (!tag || value.includes(tag) || (maxTags !== undefined && value.length >= maxTags)) return
    onChange([...value, tag])
    setText('')
  }

  return (
    <FieldShell id={id} label={label} required={required} hint={hint} error={error}>
      <div className={cn(fieldBase, fieldBorder(error), fieldMinHeight, 'flex flex-wrap items-center gap-1.5 py-1 focus-within:border-primary-500 focus-within:ring-2 focus-within:ring-primary-500/25')}>
        {value.map((tag) => (
          <span key={tag} className="inline-flex max-w-full min-w-0 items-center gap-1 rounded bg-primary-50 px-2 py-0.5 text-xs font-medium text-primary-700 dark:bg-primary-950 dark:text-primary-200">
            {/* A long tag without a space wraps inside the chip, so its remove button stays in the box. */}
            <span className="min-w-0 [overflow-wrap:anywhere]">{tag}</span>
            <button id={`${id}Remove${toPascalCase(tag)}`} type="button" aria-label={`Remove ${tag}`} onClick={() => { onChange(value.filter((t) => t !== tag)) }} className="relative shrink-0 hover:text-danger-700 before:absolute before:-inset-1.5 dark:hover:text-danger-400"><X className="size-3" /></button>
          </span>
        ))}
        <input
          id={id}
          value={text}
          maxLength={maxTagLength}
          placeholder={value.length === 0 ? placeholder : ''}
          onChange={(e) => { setText(e.target.value) }}
          onBlur={() => { add(text) }}
          onKeyDown={(e) => {
            if (e.key === 'Enter' || e.key === ',') { e.preventDefault(); add(text) }
            else if (e.key === 'Backspace' && !text && value.length) onChange(value.slice(0, -1))
          }}
          className="min-w-24 flex-1 bg-transparent text-base text-fg outline-none placeholder:text-fg-subtle"
        />
      </div>
    </FieldShell>
  )
}
