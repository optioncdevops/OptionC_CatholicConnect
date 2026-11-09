import { useState } from 'react'
import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it } from 'vitest'
import { Tabs, type TabItem } from './Tabs'

type Key = 'one' | 'two' | 'three'
const items: TabItem<Key>[] = [
  { key: 'one', label: 'First Tab' },
  { key: 'two', label: 'Second Tab', disabled: true },
  { key: 'three', label: 'Third Tab' },
]

function Harness() {
  const [value, setValue] = useState<Key>('one')
  return <Tabs items={items} value={value} onChange={setValue} />
}

describe('Tabs', () => {
  it('selects a tab on click and marks it selected', async () => {
    render(<Harness />)
    await userEvent.click(screen.getByRole('tab', { name: 'Third Tab' }))
    expect(screen.getByRole('tab', { name: 'Third Tab' })).toHaveAttribute('aria-selected', 'true')
  })

  it('moves with the arrow keys and skips a disabled tab', async () => {
    render(<Harness />)
    screen.getByRole('tab', { name: 'First Tab' }).focus()
    await userEvent.keyboard('{ArrowRight}')
    expect(screen.getByRole('tab', { name: 'Third Tab' })).toHaveAttribute('aria-selected', 'true')
    await userEvent.keyboard('{ArrowLeft}')
    expect(screen.getByRole('tab', { name: 'First Tab' })).toHaveAttribute('aria-selected', 'true')
  })
})
