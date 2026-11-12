import { afterEach, describe, expect, it, vi } from 'vitest'
import { saveFile } from './fileDownload'

describe('saveFile', () => {
  const original = { create: URL.createObjectURL.bind(URL), revoke: URL.revokeObjectURL.bind(URL) }

  afterEach(() => {
    URL.createObjectURL = original.create
    URL.revokeObjectURL = original.revoke
    vi.restoreAllMocks()
  })

  it('clicks a link that names the download, then removes the link and releases the URL', () => {
    const revoke = vi.fn()
    URL.createObjectURL = vi.fn(() => 'blob:test')
    URL.revokeObjectURL = revoke
    const clicked: { href: string; download: string }[] = []
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (this: HTMLAnchorElement) {
      clicked.push({ href: this.href, download: this.download })
    })

    saveFile(new Blob(['x']), 'Staff Import Template.xlsx')

    expect(clicked).toEqual([{ href: 'blob:test', download: 'Staff Import Template.xlsx' }])
    expect(revoke).toHaveBeenCalledWith('blob:test')
    expect(document.querySelector('a[download]')).toBeNull()
  })
})
