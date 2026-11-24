/** The image media types an API may send as base64 (a parish logo on a certificate). */
const IMAGE_TYPES = new Set(['image/png', 'image/jpeg', 'image/gif', 'image/webp'])

const BASE64 = /^[A-Za-z0-9+/]+={0,2}$/

/**
 * A `data:` URL for an image the API sent as base64 text (a `byte[]` in a JSON answer), or `undefined` when there is no image, the type is not an image type
 * or the text is not base64. The result goes straight into an `img` `src`; nothing is fetched.
 */
export const toImageDataUrl = (base64: string | null | undefined, contentType: string | null | undefined): string | undefined => {
  if (!base64 || !contentType || !IMAGE_TYPES.has(contentType) || base64.length % 4 !== 0 || !BASE64.test(base64)) return undefined
  return `data:${contentType};base64,${base64}`
}
