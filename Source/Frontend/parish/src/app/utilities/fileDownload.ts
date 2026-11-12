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
