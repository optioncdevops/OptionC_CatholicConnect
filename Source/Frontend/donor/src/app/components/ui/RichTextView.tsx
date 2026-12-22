import { cn } from '@app/utilities/cn'
import { isRichText } from '@app/utilities/richText'

export interface RichTextViewProps {
  id?: string
  /** The stored text: HTML from `RichTextEditor` (sanitised by the API before it was stored) or plain text saved before the editor existed. */
  value: string | null | undefined
  /** Shown when there is no text. */
  emptyText?: string
}

/**
 * Shows a stored rich text (owner decision P67): HTML written with `RichTextEditor` is rendered with the app's typography (the API keeps only its allow-list
 * of tags and attributes, no script, style or event attribute); plain text keeps its line breaks.
 */
export function RichTextView({ id, value, emptyText = '-' }: RichTextViewProps) {
  const text = value ?? ''
  if (text.trim() === '') return <p id={id} className="text-fg-subtle">{emptyText}</p>
  // A long word or link without a space breaks inside the card instead of running past its edge.
  if (!isRichText(text)) return <p id={id} className="whitespace-pre-line text-fg [overflow-wrap:anywhere]">{text}</p>
  return (
    <div
      id={id}
      className={cn(
        'text-fg [overflow-wrap:anywhere] [&_a]:text-primary-600 dark:[&_a]:text-primary-300 [&_a]:underline [&_blockquote]:border-l-4 [&_blockquote]:border-line-strong [&_blockquote]:pl-3 [&_h1]:text-xl',
        '[&_h1]:font-semibold [&_h2]:text-lg [&_h2]:font-semibold [&_h3]:font-semibold [&_li]:ml-5 [&_ol]:list-decimal [&_p]:mb-2 [&_ul]:list-disc',
      )}
      // The HTML was sanitised by the API against its allow-list before it was stored (P67).
      dangerouslySetInnerHTML={{ __html: text }}
    />
  )
}
