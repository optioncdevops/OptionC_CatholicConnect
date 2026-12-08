/** True when rich-text HTML has visible content: text left after the tags, entities and white space are removed, or an image. `<br>` and `<p><br></p>` are empty. */
export function hasRichText(html: string | null | undefined): boolean {
  if (!html) return false
  if (/<img\b/i.test(html)) return true
  const text = html
    .replace(/<[^>]*>/g, '')
    .replace(/&(?:nbsp|ensp|emsp|thinsp|#160|#xa0);/gi, ' ')
    .replace(/&[a-z]+;|&#x?[0-9a-f]+;/gi, 'x')
    .replace(/\s/g, '')
  return text.length > 0
}
