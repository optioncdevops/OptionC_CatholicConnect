import type { ReactNode } from 'react'

export interface LinkButtonProps {
  /** Id of the button (`lnkDonorName12`). */
  id?: string
  onClick: () => void
  children: ReactNode
}

/** An action that reads as a link inside a table cell or a line of text (a name that opens its record, an amount that opens its history). */
export function LinkButton({ id, onClick, children }: LinkButtonProps) {
  return (
    <button
      id={id}
      type="button"
      onClick={onClick}
      className="rounded-sm text-left font-medium text-primary-700 underline-offset-4 hover:underline focus-visible:ring-2 focus-visible:ring-primary-500/40 focus-visible:outline-none dark:text-primary-300"
    >
      {children}
    </button>
  )
}
