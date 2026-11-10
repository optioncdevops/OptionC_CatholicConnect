import type { ReactNode } from 'react'
import { Link } from 'react-router-dom'

/** An in-app link in running text or under a field ("Forgot Password?"): brand colour, underlined on hover, with a comfortable hit area. */
export function TextLink({ id, to, children }: { id?: string; to: string; children: ReactNode }) {
  return <Link id={id} to={to} className="inline-flex min-h-8 items-center rounded-sm text-base font-medium text-primary-700 underline-offset-4 hover:underline dark:text-primary-300">{children}</Link>
}
