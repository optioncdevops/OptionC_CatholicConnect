import { afterEach, describe, expect, it, vi } from 'vitest'
import { downloadBlob } from './downloadFile'

describe('downloadBlob', () => {
  const original = { create: URL.createObjectURL, revoke: URL.revokeObjectURL }

  afterEach(() => {
    URL.createObjectURL = original.create
    URL.revokeObjectURL = original.revoke
    vi.restoreAllMocks()
  })

  it('clicks a link named after the file and releases the address', () => {
    const create = vi.fn(() => 'blob:test')
    const revoke = vi.fn()
    URL.createObjectURL = create
    URL.revokeObjectURL = revoke
    const names: string[] = []
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function click(this: HTMLAnchorElement) { names.push(this.download) })

    downloadBlob(new Blob(['x']), 'template.xlsx')

    expect(create).toHaveBeenCalledOnce()
    expect(names).toEqual(['template.xlsx'])
    expect(revoke).toHaveBeenCalledWith('blob:test')
    expect(document.querySelector('a[download]')).toBeNull()
  })
})
