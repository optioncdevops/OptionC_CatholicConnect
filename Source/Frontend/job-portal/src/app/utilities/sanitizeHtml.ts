/** The tags the rich-text editor may write; anything else is unwrapped (its text stays). */
const ALLOWED_TAGS: ReadonlySet<string> = new Set(['P', 'BR', 'DIV', 'SPAN', 'STRONG', 'B', 'EM', 'I', 'U', 'S', 'STRIKE', 'H1', 'H2', 'H3', 'BLOCKQUOTE', 'UL', 'OL', 'LI', 'A'])
/** The tags dropped with everything inside them. */
const DROPPED_TAGS: ReadonlySet<string> = new Set(['SCRIPT', 'STYLE', 'IFRAME', 'OBJECT', 'EMBED', 'LINK', 'META', 'FORM', 'INPUT', 'BUTTON', 'SVG', 'MATH'])
/** The attributes kept, by tag; `href` only for a safe protocol. */
const ALLOWED_ATTRIBUTES: Readonly<Record<string, readonly string[]>> = { A: ['href', 'target', 'rel'], '*': ['style'] }
const SAFE_HREF = /^(https?:|mailto:|tel:|#|\/)/i
/** The style properties kept (the editor's alignment, colour and indent). */
const SAFE_STYLE = /^(text-align|color|background-color|text-decoration|font-weight|font-style|margin-left)\s*:\s*[#\w\s(),.%-]+$/i

const cleanStyle = (style: string): string => style.split(';').map((rule) => rule.trim()).filter((rule) => SAFE_STYLE.test(rule)).join('; ')

function cleanNode(node: Node): void {
  for (const child of Array.from(node.childNodes)) {
    if (child.nodeType === Node.COMMENT_NODE) {
      node.removeChild(child)
      continue
    }
    if (child.nodeType !== Node.ELEMENT_NODE) continue
    const element = child as Element
    if (DROPPED_TAGS.has(element.tagName.toUpperCase())) {
      node.removeChild(child)
      continue
    }
    cleanNode(element)
    if (!ALLOWED_TAGS.has(element.tagName.toUpperCase())) {
      while (element.firstChild) node.insertBefore(element.firstChild, element)
      node.removeChild(element)
      continue
    }
    const allowed = [...(ALLOWED_ATTRIBUTES[element.tagName.toUpperCase()] ?? []), ...(ALLOWED_ATTRIBUTES['*'] ?? [])]
    for (const attribute of Array.from(element.attributes)) {
      const name = attribute.name.toLowerCase()
      if (!allowed.includes(name)) element.removeAttribute(attribute.name)
      else if (name === 'href' && !SAFE_HREF.test(attribute.value.trim())) element.removeAttribute(attribute.name)
      else if (name === 'style') {
        const style = cleanStyle(attribute.value)
        if (style) element.setAttribute('style', style)
        else element.removeAttribute('style')
      }
    }
    if (element.tagName === 'A') element.setAttribute('rel', 'noopener noreferrer')
  }
}

/** Rich-text HTML cleaned to the tags, attributes and styles the editor writes: scripts, event handlers, unknown tags and unsafe links are removed. */
export function sanitizeHtml(html: string): string {
  if (!html) return ''
  const document = new DOMParser().parseFromString(`<body>${html}</body>`, 'text/html')
  cleanNode(document.body)
  return document.body.innerHTML
}
