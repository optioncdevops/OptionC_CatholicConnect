import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { IconButton } from './IconButton'

describe('IconButton', () => {
  it('shows no corner count when the badge is missing or 0', () => {
    const { rerender } = render(<IconButton id="ibtnBell" label="Notifications" icon={<span>i</span>} />)
    expect(screen.getByRole('button', { name: 'Notifications' }).textContent).toBe('i')
    rerender(<IconButton id="ibtnBell" label="Notifications" icon={<span>i</span>} badge={0} />)
    expect(screen.getByRole('button', { name: 'Notifications' }).textContent).toBe('i')
  })

  it('shows the count on the corner and keeps the label as the accessible name', () => {
    render(<IconButton id="ibtnBell" label="Notifications, 3 Unread" icon={<span>i</span>} badge={3} />)
    expect(screen.getByRole('button', { name: 'Notifications, 3 Unread' }).textContent).toBe('i3')
  })

  it('caps the count text at 99+', () => {
    const { rerender } = render(<IconButton id="ibtnBell" label="Notifications" icon={<span>i</span>} badge={99} />)
    expect(screen.getByRole('button', { name: 'Notifications' }).textContent).toBe('i99')
    rerender(<IconButton id="ibtnBell" label="Notifications" icon={<span>i</span>} badge={100} />)
    expect(screen.getByRole('button', { name: 'Notifications' }).textContent).toBe('i99+')
  })
})
