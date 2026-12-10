import { useId, useRef, useState, type ReactNode } from 'react'
import { FileText, Trash2, UploadCloud } from '@app/components/icons/fontAwesome'
import { Button } from '@app/components/ui/Button'
import { appConfig } from '@app/config/app.config'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { cn } from '@app/utilities/cn'
import { formatFileSize, megabytesToBytes } from '@app/utilities/fileSize'
import { toPascalCase } from '@app/utilities/valueConvert'
import { FieldShell } from './FieldShell'

export interface FileDropzoneProps {
  /** Id of the file input (`filePhoto`); the browse button gets `{id}Browse` and each remove button `{id}Remove` plus the file name. */
  id?: string
  label?: string
  hint?: string
  error?: string
  required?: boolean
  value: File[]
  onChange: (files: File[]) => void
  multiple?: boolean
  /** Allowed extensions without the dot; defaults to the app list. */
  extensions?: readonly string[]
  maxSizeMb?: number
  /** Reports a rejected file (wrong type or too large). */
  onReject?: (message: string) => void
  /** Shown at the start of the drop area (the current photo or logo as an `Avatar`), so the picture and its upload take one row. */
  preview?: ReactNode
  /** A taller drop area (144 px), for a page where the drop area stands beside a large preview. */
  tall?: boolean
}

/** A small picture of a chosen image file; any other file gets the document icon. */
function FileThumb({ file }: { file: File }) {
  const isImage = file.type.startsWith('image/')
  const url = useObjectUrl(isImage ? file : null)
  if (isImage && url) return <img src={url} alt="" className="size-12 shrink-0 rounded border border-line bg-surface object-cover" />
  return <FileText className="size-5 shrink-0 text-fg-subtle" aria-hidden />
}

/** The round mark at the start of the drop area (the EventGive / Donor look, 2026-12-04): the chosen image when there is one, otherwise the upload icon. */
function DropBadge({ file }: { file?: File }) {
  const url = useObjectUrl(file?.type.startsWith('image/') ? file : null)
  if (url) return <img src={url} alt="" className="size-10 shrink-0 rounded-full border border-line bg-surface object-cover" />
  return <span className="flex size-10 shrink-0 items-center justify-center rounded-full bg-primary-50 text-primary-600 dark:bg-primary-950 dark:text-primary-300" aria-hidden><UploadCloud className="size-5" /></span>
}

const extensionOf = (name: string) => name.split('.').pop()?.toLowerCase() ?? ''

/** Drag-and-drop or click-to-browse upload with type and size checks and a removable file list. It only collects files; the service sends them. */
export function FileDropzone({ id: givenId, label, hint, error, required, value, onChange, multiple, extensions = appConfig.allowedFileExtensions, maxSizeMb = appConfig.maxFileSizeMb, onReject, preview, tall }: FileDropzoneProps) {
  const autoId = useId()
  const id = givenId ?? autoId
  const input = useRef<HTMLInputElement>(null)
  const [dragging, setDragging] = useState(false)
  const [problem, setProblem] = useState<string>()

  const accept = (incoming: FileList | File[]) => {
    const good: File[] = []
    const problems: string[] = []
    for (const file of Array.from(incoming)) {
      if (!extensions.includes(extensionOf(file.name))) problems.push(`${file.name}: type not allowed (${extensions.join(', ')})`)
      else if (file.size > megabytesToBytes(maxSizeMb)) problems.push(`${file.name}: larger than ${maxSizeMb} MB`)
      else good.push(file)
    }
    setProblem(problems.join('\n') || undefined)
    if (problems.length) onReject?.(problems.join('\n'))
    if (good.length) onChange(multiple ? [...value, ...good] : good.slice(0, 1))
  }

  return (
    // No reserved message line: like the text, select and date fields, the drop zone takes the grid's row gap only and grows when a message shows.
    <FieldShell id={id} label={label} required={required} error={error ?? problem} reserveMessage={false}>
      <div
        onDragOver={(e) => { e.preventDefault(); setDragging(true) }}
        onDragLeave={() => { setDragging(false) }}
        onDrop={(e) => { e.preventDefault(); setDragging(false); accept(e.dataTransfer.files) }}
        className={cn('flex items-center gap-3 rounded-lg border-2 border-dashed px-3 py-2 transition-colors', dragging ? 'border-primary-500 bg-primary-50 dark:bg-primary-950' : 'border-field-border bg-field hover:border-primary-500', (error ?? problem) && 'border-danger-500', tall && 'min-h-36')}
      >
        {preview ? <div className="shrink-0">{preview}</div> : <DropBadge file={multiple ? undefined : value[0]} />}
        <div className="min-w-0 flex-1">
          <p className="text-sm font-medium text-fg">Drag {multiple ? 'files' : 'a file'} here</p>
          <p id={`${id}-hint`} className="text-xs text-fg-muted">{hint ?? `${extensions.join(', ').toUpperCase()} up to ${maxSizeMb} MB`}</p>
        </div>
        <Button id={`${id}Browse`} type="button" variant="outline" size="sm" startIcon={<UploadCloud aria-hidden />} onClick={() => input.current?.click()}>Browse</Button>
        <input
          ref={input}
          id={id}
          type="file"
          className="sr-only"
          multiple={multiple}
          accept={extensions.map((e) => `.${e}`).join(',')}
          onChange={(e) => { if (e.target.files) accept(e.target.files); e.target.value = '' }}
        />
      </div>
      {value.length > 0 && (
        <ul className="divide-y divide-line rounded-lg border border-line">
          {value.map((file, index) => (
            <li key={`${file.name}-${index}`} className="flex items-center gap-3 px-3 py-2">
              {multiple ? <FileThumb file={file} /> : <FileText className="size-5 shrink-0 text-fg-subtle" aria-hidden />}
              <span className="min-w-0 flex-1 truncate text-sm text-fg">{file.name}</span>
              <span className="text-xs text-fg-muted">{formatFileSize(file.size)}</span>
              <button id={`${id}Remove${toPascalCase(file.name)}`} type="button" aria-label={`Remove ${file.name}`} onClick={() => { onChange(value.filter((_, i) => i !== index)) }} className="inline-flex size-6 items-center justify-center rounded text-fg-subtle hover:text-danger-700 dark:hover:text-danger-400"><Trash2 className="size-4" aria-hidden /></button>
            </li>
          ))}
        </ul>
      )}
    </FieldShell>
  )
}
