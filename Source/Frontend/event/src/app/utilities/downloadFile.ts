/** Saves a file the browser holds in memory (the answer of a download call) under the given name; the temporary link is removed and its address released. */
export const downloadBlob = (file: Blob, fileName: string): void => {
  const url = URL.createObjectURL(file)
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
