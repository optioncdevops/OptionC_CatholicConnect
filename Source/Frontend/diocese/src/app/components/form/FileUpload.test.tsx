import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { FileUpload } from './FileUpload'

const file = (name: string, size = 10) => new File([new Uint8Array(size)], name)

describe('FileUpload', () => {
  it('accepts an allowed file and reports a rejected type', async () => {
    const onChange = vi.fn()
    const onReject = vi.fn()
    render(<FileUpload label="Attachments" value={[]} onChange={onChange} onReject={onReject} multiple />)
    const input = screen.getByLabelText('Attachments')
    await userEvent.upload(input, [file('a.pdf'), file('b.exe')], { applyAccept: false })
    expect(onChange).toHaveBeenCalledWith([expect.objectContaining({ name: 'a.pdf' })])
    expect(onReject).toHaveBeenCalledWith(expect.stringContaining('b.exe'))
  })

  it('rejects a file larger than the limit', async () => {
    const onChange = vi.fn()
    const onReject = vi.fn()
    render(<FileUpload label="Attachments" value={[]} onChange={onChange} onReject={onReject} maxSizeMb={1} />)
    await userEvent.upload(screen.getByLabelText('Attachments'), file('big.pdf', 2 * 1_048_576), { applyAccept: false })
    expect(onChange).not.toHaveBeenCalled()
    expect(onReject).toHaveBeenCalledWith(expect.stringContaining('big.pdf'))
  })
})
