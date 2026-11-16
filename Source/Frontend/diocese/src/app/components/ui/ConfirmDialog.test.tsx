import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { describe, expect, it, vi } from 'vitest'
import { ConfirmDialog } from './ConfirmDialog'

describe('ConfirmDialog', () => {
  it('asks and calls confirm or cancel', async () => {
    const onConfirm = vi.fn()
    const onCancel = vi.fn()
    render(<ConfirmDialog open title="Delete Record" message="This cannot be undone." confirmLabel="Delete" onConfirm={onConfirm} onCancel={onCancel} />)
    expect(screen.getByText('This cannot be undone.')).toBeInTheDocument()
    await userEvent.click(screen.getByRole('button', { name: 'Delete' }))
    expect(onConfirm).toHaveBeenCalledOnce()
    await userEvent.click(screen.getByRole('button', { name: 'Cancel' }))
    expect(onCancel).toHaveBeenCalledOnce()
  })

  it('shows an icon on both buttons, the confirm icon by tone or the one given', () => {
    const { rerender } = render(<ConfirmDialog open title="Delete Record" message="Sure?" confirmLabel="Delete" tone="danger" onConfirm={() => undefined} onCancel={() => undefined} />)
    expect(screen.getByRole('button', { name: 'Cancel' }).querySelector('svg')).not.toBeNull()
    expect(screen.getByRole('button', { name: 'Delete' }).querySelector('svg.lucide-trash-2')).not.toBeNull()
    rerender(<ConfirmDialog open title="Undo" message="Sure?" confirmLabel="Undo" tone="danger" confirmIcon={<svg data-testid="given" />} onConfirm={() => undefined} onCancel={() => undefined} />)
    expect(screen.getByTestId('given')).toBeInTheDocument()
    expect(screen.getByRole('button', { name: 'Undo' }).querySelector('svg.lucide-trash-2')).toBeNull()
  })

  it('renders nothing while closed', () => {
    render(<ConfirmDialog open={false} title="Delete Record" message="This cannot be undone." onConfirm={() => undefined} onCancel={() => undefined} />)
    expect(screen.queryByText('This cannot be undone.')).not.toBeInTheDocument()
  })
})
