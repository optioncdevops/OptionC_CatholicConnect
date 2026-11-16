/** The entities the editor writes for common characters, with the character each stands for. */
const ENTITIES: readonly (readonly [RegExp, string])[] = [
  [/&nbsp;/gi, ' '],
  [/&lt;/gi, '<'],
  [/&gt;/gi, '>'],
  [/&quot;/gi, '"'],
  [/&#39;/g, "'"],
  [/&amp;/gi, '&'],
]

/**
 * The text of rich-text HTML (the editor of P67): the line and block ends become spaces, the tags are removed, the common entities are decoded and the white
 * space is collapsed. Used by the required and length rules of a form; `null`, `undefined` and blank input give `''`.
 */
export const richTextToPlain = (html: string | null | undefined): string => {
  let text = (html ?? '').replace(/<br\s*\/?>/gi, ' ').replace(/<\/(p|div|li|h[1-6]|blockquote)>/gi, ' ').replace(/<[^>]*>/g, '')
  for (const [pattern, character] of ENTITIES) text = text.replace(pattern, character)
  return text.replace(/\s+/g, ' ').trim()
}

/** The value an editor hands to its form: `''` when the markup holds no text (an emptied editor leaves `<p><br></p>`), else the trimmed HTML. */
export const normalizeRichText = (html: string | null | undefined): string => (richTextToPlain(html) === '' ? '' : (html ?? '').trim())

/** True when a stored text is HTML from the editor, false for plain text (a row saved before the editor existed, shown with its line breaks). */
export const isRichText = (text: string | null | undefined): boolean => /<\/?[a-z][a-z0-9]*(\s[^>]*)?>/i.test(text ?? '')
