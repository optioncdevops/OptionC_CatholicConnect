import { afterEach, describe, expect, it, vi } from 'vitest'
import { readJsonBlob, saveFile } from './fileDownload'

describe('readJsonBlob', () => {
  it('reads the JSON of a JSON blob (the envelope of a refused download)', async () => {
    const body = new Blob([JSON.stringify({ statusCode: 422, statusMessage: 'Too Many Rows To Export. Narrow The Filters.' })], { type: 'application/json; charset=utf-8' })
    expect(await readJsonBlob(body)).toEqual({ statusCode: 422, statusMessage: 'Too Many Rows To Export. Narrow The Filters.' })
  })

  it('returns any other value as it came', async () => {
    const file = new Blob(['PK'], { type: 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet' })
    const broken = new Blob(['{not json'], { type: 'application/json' })
    const envelope = { statusCode: 404 }
    expect(await readJsonBlob(file)).toBe(file)
    expect(await readJsonBlob(broken)).toBe(broken)
    expect(await readJsonBlob(envelope)).toBe(envelope)
    expect(await readJsonBlob(undefined)).toBeUndefined()
  })
})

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
