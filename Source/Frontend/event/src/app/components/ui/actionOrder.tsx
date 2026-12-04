import { Children, Fragment, isValidElement, type ReactNode } from 'react'

/** The children with fragments opened, in order. */
function flatten(nodes: ReactNode): ReactNode[] {
  return Children.toArray(nodes).flatMap((node) => (isValidElement(node) && node.type === Fragment ? flatten((node.props as { children?: ReactNode }).children) : [node]))
}

/**
 * Flatten fragments and preserve the order authored by the caller. `FormActions` applies its page-footer-specific Cancel-first order separately.
 */
export function inActionOrder(children: ReactNode): ReactNode[] {
  return flatten(children)
}
