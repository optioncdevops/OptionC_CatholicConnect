import { lazy, Suspense, useId, useMemo } from 'react'
import { useTheme } from '@app/stores/themeStore'
import { cn } from '@app/utilities/cn'
import { normalizeRichText } from '@app/utilities/richText'
import { Skeleton } from '../ui'
import { describedBy, FieldShell } from './FieldShell'
import { useFormReadOnly } from './FormReadOnly'

/** The editor is loaded on first use, so pages without one do not carry it. Jodit (`jodit-react`, MIT), the editor the legacy portal used (P67). */
const JoditEditor = lazy(() => import('jodit-react'))

/**
 * The tools: the formatting the API keeps (its allow-list: paragraphs, headings, bold, italic, underline, lists, quotes and links). No image, file, table,
 * font, colour or source tool: the server would remove that markup anyway.
 */
const TOOLS = ['paragraph', '|', 'bold', 'italic', 'underline', '|', 'ul', 'ol', '|', 'link', '|', 'undo', 'redo', '|', 'fullsize'] as const

/** The editor wears the fields' look: the same border, corner and focus ring as a text box, a quiet toolbar of small buttons and the app's text colour (Jodit's own skin is overridden through its class names). */
const EDITOR_SKIN = [
  '[&_.jodit-container]:rounded-lg! [&_.jodit-container]:border-line-strong! [&_.jodit-container]:shadow-card',
  '[&_.jodit-container:focus-within]:border-primary-500! [&_.jodit-container:focus-within]:ring-2 [&_.jodit-container:focus-within]:ring-primary-500/35',
  '[&_.jodit-toolbar__box]:border-line! [&_.jodit-toolbar__box]:bg-surface-muted! [&_.jodit-toolbar-editor-collection]:bg-transparent!',
  '[&_.jodit-workplace]:bg-field! [&_.jodit-wysiwyg]:text-[15px] [&_.jodit-wysiwyg]:text-fg [&_.jodit-wysiwyg]:p-3!',
  '[&_.jodit-placeholder]:text-fg-subtle! [&_.jodit-placeholder]:p-3!',
].join(' ')

export interface RichTextEditorProps {
  id?: string
  label?: string
  hint?: string
  error?: string
  required?: boolean
  placeholder?: string
  /** The HTML of the field (`''` when empty). */
  value: string
  /** Called with the HTML when the editor loses the focus (`''` when it holds no text). */
  onChange: (html: string) => void
  onBlur?: () => void
  disabled?: boolean
  /** Puts the cursor in the editor when it opens (the first field of a form, F-21). */
  autoFocus?: boolean
  /** The least height of the editing area in pixels. */
  minHeight?: number
}

/**
 * A rich-text field (owner decision P67): the formatting tools above an editing area, with the label, hint and error of the other fields. The value is HTML;
 * it is handed over when the field loses the focus (a Save click blurs it first), so typing never re-renders the form. The API sanitises the HTML before it
 * is stored; show stored HTML with `RichTextView`.
 */
export function RichTextEditor({ id, label, hint, error, required, placeholder, value, onChange, onBlur, disabled = false, autoFocus = false, minHeight = 150 }: RichTextEditorProps) {
  const autoId = useId()
  const fieldId = id ?? autoId
  const readOnly = useFormReadOnly()
  const locked = disabled || readOnly
  const mode = useTheme((state) => state.mode)
  const config = useMemo(() => ({
    readonly: locked,
    toolbar: !locked,
    autofocus: autoFocus,
    placeholder: placeholder ?? '',
    theme: mode === 'dark' ? 'dark' : 'default',
    toolbarAdaptive: false,
    toolbarButtonSize: 'small' as const,
    buttons: [...TOOLS],
    minHeight,
    askBeforePasteHTML: false,
    askBeforePasteFromWord: false,
    defaultActionOnPaste: 'insert_clear_html' as const,
    showCharsCounter: false,
    showWordsCounter: false,
    showXPathInStatusbar: false,
    showPlaceholder: true,
    statusbar: false,
    spellcheck: true,
    tabIndex: 0,
  }), [locked, autoFocus, placeholder, mode, minHeight])

  return (
    <FieldShell id={fieldId} label={label} required={required} hint={hint} error={error}>
      <Suspense fallback={<Skeleton height="lg" />}>
        <div aria-invalid={error ? true : undefined} aria-describedby={describedBy(fieldId, error, hint)} className={cn(EDITOR_SKIN, error && '[&_.jodit-container]:border-danger-500!')}>
          <JoditEditor id={fieldId} value={value} config={config} onBlur={(html) => { onChange(normalizeRichText(html)); onBlur?.() }} />
        </div>
      </Suspense>
    </FieldShell>
  )
}
