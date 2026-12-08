import { useRef, useState } from 'react'
import { UserRound } from '@app/components/icons/fontAwesome'
import { appConfig } from '@app/config/app.config'
import { cn } from '@app/utilities/cn'
import { megabytesToBytes } from '@app/utilities/fileSize'
import { FieldShell } from './FieldShell'

export interface PhotoPickerProps {
  /** Id of the file input (`filePhoto`); the buttons get `{id}Browse` and `{id}Remove`. */
  id?: string
  label?: string
  /** The picture to show (an object URL), or undefined for the placeholder. */
  src?: string
  alt?: string
  /** Called with a chosen file that passed the type and size checks. */
  onSelect: (file: File) => void
  /** Shows the Remove link and calls this when it is pressed. */
  onRemove?: () => void
  disabled?: boolean
  /** Allowed extensions without the dot; defaults to the app list. */
  extensions?: readonly string[]
  maxSizeMb?: number
  /** Reports a rejected file (wrong type or too large). */
  onReject?: (message: string) => void
}

const extensionOf = (name: string) => name.split('.').pop()?.toLowerCase() ?? ''

/** A square photo frame (the person's picture or a placeholder) with a Browse and a Remove button under it, as the directory pages of the school system show a portrait. It only collects the file; the service sends it. */
export function PhotoPicker({ id: givenId, label, src, alt = 'Photo', onSelect, onRemove, disabled, extensions = appConfig.allowedFileExtensions, maxSizeMb = appConfig.maxFileSizeMb, onReject }: PhotoPickerProps) {
  const input = useRef<HTMLInputElement>(null)
  const [problem, setProblem] = useState<string>()
  const id = givenId ?? 'photoPicker'

  const accept = (file: File | undefined) => {
    if (!file) return
    if (!extensions.includes(extensionOf(file.name))) {
      const message = `${file.name}: type not allowed (${extensions.join(', ')})`
      setProblem(message)
      onReject?.(message)
    } else if (file.size > megabytesToBytes(maxSizeMb)) {
      const message = `${file.name}: larger than ${maxSizeMb} MB`
      setProblem(message)
      onReject?.(message)
    } else {
      setProblem(undefined)
      onSelect(file)
    }
  }

  return (
    <FieldShell id={id} label={label} error={problem}>
      <div className="flex w-32 flex-col items-center">
        <div className={cn('flex size-32 items-center justify-center overflow-hidden rounded-md border bg-surface-muted', problem ? 'border-danger-500' : 'border-line')}>
          {src ? <img src={src} alt={alt} className="size-full object-cover" /> : <UserRound className="size-14 text-fg-subtle" aria-hidden />}
        </div>
        <div className="mt-1 flex w-full flex-col gap-1.5">
          <button id={`${id}Browse`} type="button" disabled={disabled} onClick={() => input.current?.click()} className="inline-flex h-8 w-full cursor-pointer items-center justify-center rounded-md border border-primary-600 bg-background px-3 text-sm font-semibold text-primary-600 transition-colors hover:bg-primary-50 disabled:cursor-not-allowed disabled:opacity-50 dark:border-primary-300 dark:text-primary-300 dark:hover:bg-primary-950">Browse</button>
          {onRemove && <button id={`${id}Remove`} type="button" disabled={disabled} onClick={onRemove} className="inline-flex h-8 w-full cursor-pointer items-center justify-center rounded-md border border-danger-600 bg-background px-3 text-sm font-semibold text-danger-700 transition-colors hover:bg-danger-50 disabled:cursor-not-allowed disabled:opacity-50 dark:border-danger-400 dark:text-danger-400 dark:hover:bg-danger-950">Remove</button>}
        </div>        <input
          ref={input}
          id={id}
          type="file"
          className="sr-only"
          accept={extensions.map((e) => `.${e}`).join(',')}
          onChange={(e) => { accept(e.target.files?.[0]); e.target.value = '' }}
        />
      </div>
    </FieldShell>
  )
}