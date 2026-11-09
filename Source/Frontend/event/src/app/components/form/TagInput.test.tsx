import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { TagInput } from './TagInput'

function Harness({ maxTags }: { maxTags?: number }) {
  const [tags, setTags] = useState<string[]>([])
  return <TagInput label="Tags" value={tags} onChange={setTags} maxTags={maxTags} />
}

describe('TagInput', () => {
  it('adds a tag on Enter or comma, ignores a duplicate and removes with Backspace', async () => {
    render(<Harness />)
    const box = screen.getByLabelText('Tags')
    await userEvent.type(box, 'youth{Enter}historic,youth{Enter}')
    expect(screen.getByRole('button', { name: 'Remove youth' })).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Remove historic' })).toBeInTheDocument()
    expect(screen.getAllByRole('button', { name: /^Remove/ })).toHaveLength(2)
    await userEvent.clear(box)
    await userEvent.type(box, '{Backspace}')
    expect(screen.queryByRole('button', { name: 'Remove historic' })).not.toBeInTheDocument()
  })

  it('stops adding at the maximum', async () => {
    render(<Harness maxTags={1} />)
    await userEvent.type(screen.getByLabelText('Tags'), 'one{Enter}two{Enter}')
    expect(screen.getAllByRole('button', { name: /^Remove/ })).toHaveLength(1)
  })
})
