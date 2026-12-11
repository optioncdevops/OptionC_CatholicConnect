/**
 * Saves a file the browser holds (a template served by the API, a CSV export) under the given name: a temporary object URL, a click on a link
 * that names the download, then the link and the URL are released. Nothing is kept in the page.
 */
export function saveFile(content: Blob, fileName: string): void {
  const url = URL.createObjectURL(content)
  try {
    const link = document.createElement('a')
    link.href = url
    link.download = fileName
    document.body.appendChild(link)
    link.click()
    link.remove()
  } finally {
    URL.revokeObjectURL(url)
  }
}

/**
 * The JSON held by a Blob, or the value unchanged. A download (`responseType: 'blob'`) that the API refuses receives its JSON envelope as a Blob; reading it
 * back lets the API's message reach the user (rule F-11). A value that is not a JSON Blob, or a Blob whose text is not JSON, is returned as it came.
 */
export async function readJsonBlob(value: unknown): Promise<unknown> {
  if (!(value instanceof Blob) || !value.type.toLowerCase().includes('json')) return value
  try {
    return JSON.parse(await value.text()) as unknown
  } catch {
    return value
  }
}

/** The bytes of a file sent inside JSON as base64 text (a legacy report export); undefined when the text is `null`, `undefined`, blank or not valid base64. */
export function base64ToBytes(text: string | null | undefined): Uint8Array<ArrayBuffer> | undefined {
  const value = text?.trim() ?? ''
  if (value === '') return undefined
  try {
    const binary = atob(value)
    return Uint8Array.from(binary, (character) => character.charCodeAt(0))
  } catch {
    return undefined
  }
}
