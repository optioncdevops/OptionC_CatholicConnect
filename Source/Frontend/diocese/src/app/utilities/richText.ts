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

/**
 * True when a stored text is HTML from the editor, false for plain text (a row saved before the editor existed, shown with its line breaks). A text with a tag
 * or a character reference (`&lt;`, `&amp;`, `&nbsp;`, `&#39;`) is HTML: the editor writes `a &lt; b` with no tag when one line was typed, and reading that as
 * plain text showed the codes and encoded them a second time in Edit.
 */
export const isRichText = (text: string | null | undefined): boolean => /<\/?[a-z][a-z0-9]*(\s[^>]*)?>|&(?:[a-z][a-z0-9]*|#\d+|#x[0-9a-f]+);/i.test(text ?? '')

/** True when a plain-text value (a title, a name) carries an HTML tag or comment (`<b>`, `</p>`, `<img src=x>`, `<!--`); a lone `<` or `>` as in `a < b` is not markup. The preview of the server's `ConversionHelper.HasMarkup`. */
export const hasMarkup = (text: string | null | undefined): boolean => /<\s*\/?\s*[a-z][^<>]*>|<!--/i.test(text ?? '')

/**
 * The number of characters of text in rich-text HTML, counted like the editor's counter: the tags are not counted and a character reference counts as one
 * character. Used by the length rule of a rich-text field; `null`, `undefined` and blank input give 0.
 */
export const richTextLength = (html: string | null | undefined): number => {
  if (!html) return 0
  return new DOMParser().parseFromString(html, 'text/html').body.textContent?.length ?? 0
}

/**
 * The text blocks of a stored message, one per paragraph, heading, list item or quote (plain text: one per line), with the white space collapsed and empty blocks
 * dropped. Used to compare two versions of a message paragraph by paragraph.
 */
export const richTextToParagraphs = (text: string | null | undefined): string[] => {
  const source = text ?? ''
  if (!isRichText(source)) return source.split(/\r?\n/).map((line) => line.replace(/\s+/g, ' ').trim()).filter((line) => line !== '')
  const document = new DOMParser().parseFromString(source, 'text/html')
  const blocks = Array.from(document.body.querySelectorAll('p, h1, h2, h3, li, blockquote')).filter((element) => element.querySelector('p, h1, h2, h3, li, blockquote') === null)
  const lines = blocks.map((element) => (element.textContent ?? '').replace(/\s+/g, ' ').trim()).filter((line) => line !== '')
  if (lines.length > 0) return lines
  const plain = richTextToPlain(source)
  return plain === '' ? [] : [plain]
}

/**
 * The HTML the rich-text editor expects for a stored text: HTML is returned as it is, plain text (a row saved before the editor existed) becomes one paragraph per
 * non-blank line with `&`, `<` and `>` escaped, so its line breaks survive in the editor. `null`, `undefined` and blank input give `''`.
 */
export const plainTextToRichText = (text: string | null | undefined): string => {
  const source = text ?? ''
  if (isRichText(source)) return source
  return source
    .split(/\r?\n/)
    .map((line) => line.trim())
    .filter((line) => line !== '')
    .map((line) => `<p>${line.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')}</p>`)
    .join('')
}
